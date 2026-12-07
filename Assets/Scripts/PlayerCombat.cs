
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// 在瞄准系统更新后执行攻击逻辑
[DefaultExecutionOrder(200)]
[RequireComponent(typeof(PlayerAim))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Attack Settings")]

    // 基础攻击伤害
    [SerializeField] private float attackDamage = 20f;

    // 两次攻击之间的时间间隔
    [SerializeField] private float attackInterval = 0.65f;

    // 攻击距离与扇形角度
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackAngle = 100f;

    // 只检测指定图层的敌人
    [SerializeField] private LayerMask enemyLayer;

    [Header("Attack Visual")]

    // 挥剑圆弧组件
    [SerializeField] private LineRenderer attackVisual;

    // 攻击特效持续时间与线条宽度
    [SerializeField] private float visualDuration = 0.12f;
    [SerializeField] private float visualWidth = 0.12f;

    private PlayerAim playerAim;
    private PlayerMovement playerMovement;

    // 玩家统一属性组件
    private PlayerStats playerStats;

    // 暴击相关属性
    private float criticalChance = 0f;
    private float criticalDamage = 1.6f;

    private float attackTimer;
    private float visualTimer;

    // 防止同一个敌人在一次攻击中被重复命中
    private HashSet<Health> hitTargets =
        new HashSet<Health>();

    private void Awake()
    {
        // 获取已有的瞄准与移动组件
        playerAim = GetComponent<PlayerAim>();
        playerMovement = GetComponent<PlayerMovement>();

        // 初始化挥剑特效
        if (attackVisual != null)
        {
            attackVisual.useWorldSpace = false;
            attackVisual.loop = false;
            attackVisual.startWidth = visualWidth;
            attackVisual.endWidth = visualWidth;
            attackVisual.sortingOrder = 3;
            attackVisual.enabled = false;
        }
    }

    private void Start()
    {
        playerStats = GetComponent<PlayerStats>();

        if (playerStats == null ||
            !playerStats.IsInitialized)
        {
            return;
        }

        ApplyPlayerStats();

        // 监听玩家属性变化
        playerStats.OnStatsChanged += ApplyPlayerStats;
    }

    private void ApplyPlayerStats()
    {
        if (playerStats == null ||
            !playerStats.IsInitialized)
        {
            return;
        }

        StatValues stats = playerStats.FinalStats;

        // 保存原有攻击冷却进度
        float remainingFraction =
            attackInterval > 0f
            ? Mathf.Clamp01(attackTimer / attackInterval)
            : 0f;

        // 同步攻击属性
        attackDamage = stats.attackPower;
        attackInterval = playerStats.FinalAttackInterval;

        attackRange = stats.attackRange;
        attackAngle = stats.attackAngle;

        criticalChance = stats.criticalChance;
        criticalDamage = stats.criticalDamage;

        // 根据新的攻击间隔恢复冷却进度
        attackTimer =
            attackInterval * remainingFraction;
    }

    private void OnDestroy()
    {
        // 移除事件监听
        if (playerStats != null)
        {
            playerStats.OnStatsChanged -= ApplyPlayerStats;
        }
    }

    private void LateUpdate()
    {
        // 暂停游戏时不执行攻击
        if (Time.timeScale <= 0f)
            return;

        // 更新攻击冷却时间
        attackTimer = Mathf.Max(
            0f,
            attackTimer - Time.deltaTime
        );

        UpdateAttackVisual();

        // 冲刺期间暂时禁止攻击
        if (playerMovement.IsDashing)
            return;

        // 按住鼠标左键进行连续攻击
        if (Mouse.current != null &&
            Mouse.current.leftButton.isPressed &&
            attackTimer <= 0f)
        {
            PerformAttack();

            attackTimer = attackInterval;
        }
    }


    private void PerformAttack()
    {
        Vector2 origin = transform.position;
        Vector2 direction = playerAim.AimDirection;

        // 获取攻击范围内的敌人碰撞体
        Collider2D[] targets = Physics2D.OverlapCircleAll(
            origin,
            attackRange,
            enemyLayer
        );

        hitTargets.Clear();

        foreach (Collider2D target in targets)
        {
            // 获取目标的通用生命值组件
            Health targetHealth =
                target.GetComponentInParent<Health>();

            // 忽略没有生命值或已经死亡的目标
            if (targetHealth == null || targetHealth.IsDead)
                continue;

            // 计算玩家与目标之间的方向
            Vector2 targetDirection =
                (Vector2)targetHealth.transform.position - origin;

            // 检查攻击距离
            if (targetDirection.magnitude > attackRange)
                continue;

            // 检查目标是否位于扇形攻击范围内
            float angle = Vector2.Angle(
                direction,
                targetDirection
            );

            if (angle > attackAngle / 2f)
                continue;

            if (hitTargets.Add(targetHealth))
            {
                // 对每一个命中目标独立进行暴击判定
                bool isCritical =
                    Random.value < criticalChance;

                float finalAttackDamage = attackDamage;

                if (isCritical)
                {
                    finalAttackDamage *= criticalDamage;
                }

                // 将计算后的原始伤害传入生命系统
                targetHealth.TakeDamage(finalAttackDamage);

                // 临时暴击测试信息
                if (isCritical)
                {
                    Debug.Log(
                        $"Critical Hit! {finalAttackDamage:F1}"
                    );
                }
            } 
        }

        // 显示挥剑特效
        ShowAttackVisual(direction);
    }


    private void ShowAttackVisual(Vector2 direction)
    {
        if (attackVisual == null)
            return;

        const int segments = 24;

        attackVisual.positionCount = segments + 1;

        // 计算攻击方向的中心角度
        float centerAngle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        float startAngle =
            centerAngle - attackAngle / 2f;

        // 将世界攻击方向转换成圆弧上的各个点
        for (int i = 0; i <= segments; i++)
        {
            float angle =
                startAngle +
                attackAngle * i / segments;

            float radians = angle * Mathf.Deg2Rad;

            Vector3 worldOffset = new Vector3(
                Mathf.Cos(radians),
                Mathf.Sin(radians),
                0f
            ) * attackRange;

            Vector3 worldPoint =
                transform.position + worldOffset;

            // 转换为特效对象的局部坐标
            attackVisual.SetPosition(
                i,
                attackVisual.transform.InverseTransformPoint(
                    worldPoint
                )
            );
        }

        attackVisual.enabled = true;
        visualTimer = visualDuration;
    }

    private void UpdateAttackVisual()
    {
        if (attackVisual == null ||
            !attackVisual.enabled)
            return;

        // 特效持续时间结束后隐藏圆弧
        visualTimer -= Time.deltaTime;

        if (visualTimer <= 0f)
            attackVisual.enabled = false;
    }

    private void OnDisable()
    {
        // 禁用战斗组件时隐藏攻击特效
        if (attackVisual != null)
            attackVisual.enabled = false;
    }
}
