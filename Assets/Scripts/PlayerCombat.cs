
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

    [Header("Attack Action Settings")]

    // 基础攻击前摇时间
    [SerializeField, Min(0f)]
    private float attackWindup = 0.15f;

    // 基础攻击后摇时间
    [SerializeField, Min(0f)]
    private float attackRecovery = 0.20f;

    // 前摇期间的移动速度倍率
    [SerializeField, Range(0f, 1f)]
    private float windupMoveMultiplier = 0.2f;

    // 后摇期间的移动速度倍率
    [SerializeField, Range(0f, 1f)]
    private float recoveryMoveMultiplier = 0.5f;

    // 是否允许冲刺取消攻击动作
    [SerializeField]
    private bool allowDashCancel = true;

    // 普通攻击状态
    public enum AttackState
    {
        Idle,
        Windup,
        Recovery
    }

    [Header("Attack Runtime State")]

    [SerializeField]
    private AttackState currentAttackState =
        AttackState.Idle;

    // 当前动作阶段的剩余时间
    [SerializeField]
    private float actionTimer;

    // 本次攻击计算出的实际后摇时间
    private float activeRecoveryDuration;

    // 暂时解除攻击动作约束
    private bool ignoreAttackRestrictions;

    private PlayerMovement playerMovement;

    // 玩家统一属性组件
    private PlayerStats playerStats;

    // 暴击相关属性
    private float criticalChance = 0f;
    private float criticalDamage = 1.6f;

    private float attackTimer;
    private float visualTimer;

    // 当前攻击状态
    public AttackState CurrentAttackState =>
        currentAttackState;

    // 是否正在执行攻击动作
    public bool IsAttacking =>
        currentAttackState != AttackState.Idle;

    // 当前状态是否允许发动冲刺
    public bool CanDashDuringAttack =>
        !isActiveAndEnabled ||
        !IsAttacking ||
        allowDashCancel;

    // 根据攻击阶段返回移动速度倍率
    public float AttackMoveMultiplier
    {
        get
        {
            switch (currentAttackState)
            {
                case AttackState.Windup:
                    return windupMoveMultiplier;

                case AttackState.Recovery:
                    return recoveryMoveMultiplier;

                default:
                    return 1f;
            }
        }
    }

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
        // 暂停游戏时不更新战斗状态
        if (Time.timeScale <= 0f)
            return;

        // 更新攻击冷却
        attackTimer = Mathf.Max(
            0f,
            attackTimer - Time.deltaTime
        );

        // 更新攻击视觉特效
        UpdateAttackVisual();

        // 冲刺期间禁止普通攻击
        if (playerMovement.IsDashing)
        {
            CancelAttack();
            return;
        }

        // 已请求冲刺，等待物理更新正式执行
        if (playerMovement.IsDashRequested)
            return;

        // 更新当前攻击动作
        if (IsAttacking)
        {
            UpdateAttackAction();
            return;
        }

        // 按住鼠标左键进行连续普通攻击
        if (Mouse.current != null &&
            Mouse.current.leftButton.isPressed &&
            attackTimer <= 0f)
        {
            BeginAttack();
        }
    }

    // 开始一次普通攻击
    private void BeginAttack()
    {
        // 防止攻击动作重复开始
        if (IsAttacking ||
            attackTimer > 0f ||
            playerMovement.IsDashing)
        {
            return;
        }

        // 攻击开始时立即进入冷却
        // 防止通过取消动作刷新攻击间隔
        attackTimer = Mathf.Max(
            0.01f,
            attackInterval
        );

        // 解除动作约束时直接执行攻击
        // 仍然保留正常攻击间隔
        if (ignoreAttackRestrictions)
        {
            PerformAttack();
            return;
        }

        float attackSpeed = 1f;

        // 获取经过残响和攻速上限计算的属性
        if (playerStats != null &&
            playerStats.IsInitialized)
        {
            StatValues stats =
                playerStats.FinalStats;

            attackSpeed = Mathf.Max(
                0.01f,
                Mathf.Min(
                    stats.attackSpeed,
                    stats.attackSpeedCap
                )
            );
        }

        // 攻速越快，前摇和后摇越短
        float windupDuration =
            attackWindup / attackSpeed;

        float recoveryDuration =
            attackRecovery / attackSpeed;

        // 避免动作总时长超过实际攻击周期
        float totalDuration =
            windupDuration + recoveryDuration;

        if (totalDuration > attackTimer)
        {
            float scale =
                attackTimer / totalDuration;

            windupDuration *= scale;
            recoveryDuration *= scale;
        }

        // 保存本次攻击使用的后摇时间
        activeRecoveryDuration =
            recoveryDuration;

        // 进入攻击前摇
        currentAttackState =
            AttackState.Windup;

        actionTimer = windupDuration;

        // 前摇为0时直接释放攻击
        if (actionTimer <= 0f)
            ReleaseAttack();
    }


    // 更新当前攻击动作
    private void UpdateAttackAction()
    {
        actionTimer = Mathf.Max(
            0f,
            actionTimer - Time.deltaTime
        );

        // 动作阶段尚未完成
        if (actionTimer > 0f)
            return;

        switch (currentAttackState)
        {
            case AttackState.Windup:

                // 前摇结束，释放攻击
                ReleaseAttack();
                break;

            case AttackState.Recovery:

                // 后摇结束，恢复自由行动
                FinishAttack();
                break;
        }
    }


    // 正式释放攻击
    private void ReleaseAttack()
    {
        // 防止同一次攻击重复执行伤害
        if (currentAttackState !=
            AttackState.Windup)
        {
            return;
        }

        // 先进入后摇状态
        // 防止击杀升级或残响弹窗造成状态异常
        currentAttackState =
            AttackState.Recovery;

        actionTimer =
            activeRecoveryDuration;

        // 执行已有的攻击与伤害计算
        PerformAttack();

        // 后摇为0时立即恢复自由行动
        if (actionTimer <= 0f)
            FinishAttack();
    }


    // 完成当前攻击动作
    private void FinishAttack()
    {
        currentAttackState =
            AttackState.Idle;

        actionTimer = 0f;
        activeRecoveryDuration = 0f;
    }


    // 取消当前攻击动作
    public void CancelAttack()
    {
        FinishAttack();

        // 清除仍在显示的攻击特效
        visualTimer = 0f;

        if (attackVisual != null)
            attackVisual.enabled = false;

        // 不清除攻击冷却
        // 防止利用冲刺进行无限攻击
    }


    // 控制是否解除攻击动作约束
    // 为未来主动技能与特殊残响预留接口
    public void SetIgnoreAttackRestrictions(
        bool ignore
    )
    {
        ignoreAttackRestrictions = ignore;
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
        // 死亡或禁用战斗组件时清除攻击状态
        CancelAttack();

        // 清除剩余攻击冷却
        attackTimer = 0f;

        // 清除临时动作强化状态
        ignoreAttackRestrictions = false;
    }
}
