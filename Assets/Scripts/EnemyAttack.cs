
using UnityEngine;

[RequireComponent(typeof(EnemyAI))]
[RequireComponent(typeof(Health))]
public class EnemyAttack : MonoBehaviour
{
    // 敌人攻击方式
    public enum EnemyAttackType
    {
        Melee,
        Projectile,
        Area
    }

    [Header("Attack Type")]

    [SerializeField]
    private EnemyAttackType attackType =
        EnemyAttackType.Melee;


    [Header("Projectile Settings")]

    [SerializeField]
    private CombatProjectile projectilePrefab;

    // 投射物飞行速度
    [SerializeField, Min(0.01f)]
    private float projectileSpeed = 10f;

    // 投射物最大飞行距离
    [SerializeField, Min(0.01f)]
    private float projectileMaxDistance = 12f;

    // 投射物发射位置偏移
    [SerializeField, Min(0f)]
    private float projectileSpawnOffset = 0.15f;

    // 可以被远程攻击命中的目标图层
    [SerializeField]
    private LayerMask projectileTargetLayer = 1;

    // 远程攻击的方向预警角度
    [SerializeField, Range(1f, 30f)]
    private float projectileWarningAngle = 6f;


    [Header("Area Attack Settings")]

    [SerializeField, Min(0.1f)]
    private float areaRadius = 1.6f;

    // 用于阻挡范围法术的地图障碍物
    [SerializeField]
    private LayerMask areaObstacleLayer;

    // 记录范围攻击锁定的位置
    private Vector2 lockedAreaPosition;

    // 保存预警组件原始位置
    private Vector3 originalWarningPosition;

    [Header("Attack Settings")]

    // 基础攻击伤害与攻击距离
    [SerializeField] private float attackDamage = 8f;
    [SerializeField] private float attackRange = 1.2f;
    // 敌人的扇形攻击角度
    [SerializeField] private float attackAngle = 100f;
    // 记录攻击前摇开始时的攻击方向
    private Vector2 attackDirection = Vector2.right;

    // 攻击前摇与后摇时间
    [SerializeField] private float windupDuration = 0.35f;
    [SerializeField] private float recoveryDuration = 0.85f;

    [Header("Attack Visual")]

    // 扇形攻击预警组件
    [SerializeField] private AttackTelegraph attackWarning;

    // 攻击前摇预警颜色
    [SerializeField]
    private Color warningColor =
        new Color(1f, 0.75f, 0.2f);


    // 怪物攻击动作表现组件
    private EnemyAttackVisual attackVisual;
    private EnemyAI enemyAI;
    private Health selfHealth;
    private Health playerHealth;
    private Transform player;


    // 当前攻击阶段
    private enum AttackState
    {
        Ready,
        Windup,
        Recovery
    }

    private AttackState state = AttackState.Ready;
    private float stateTimer;

    // 对外提供攻击状态
    public bool IsAttacking =>
        state != AttackState.Ready;

    // 对外提供当前敌人的有效攻击距离
    public float EffectiveAttackRange =>
        attackType == EnemyAttackType.Projectile
            ? Mathf.Min(
                attackRange,
                projectileMaxDistance
            )
            : attackRange;

    // 对外提供当前敌人的攻击类型
    public EnemyAttackType CurrentAttackType =>
        attackType;

    private void Awake()
    {
        // 获取敌人的相关组件
        enemyAI = GetComponent<EnemyAI>();
        selfHealth = GetComponent<Health>();

        attackVisual =
            GetComponent<EnemyAttackVisual>();

        // 初始状态隐藏攻击预警
        // 保存攻击预警的原始位置
        if (attackWarning != null)
        {
            originalWarningPosition =
                attackWarning.transform.localPosition;

            attackWarning.Hide();
        }
    }

    private void Start()
    {
        // 通过标签寻找玩家
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHealth = playerObject.GetComponent<Health>();
        }
    }

    private void Update()
    {
        // 游戏暂停时不更新攻击状态
        if (Time.timeScale <= 0f)
            return;

        // 敌人死亡或玩家不存在时停止攻击
        if (selfHealth.IsDead ||
        player == null ||
        playerHealth == null ||
        playerHealth.IsDead)
        {
            enemyAI.enabled = false;

            // 战斗目标死亡后恢复外观
            attackVisual?.ResetVisual();

            // 战斗结束时隐藏攻击预警
            HideAttackWarning();

            return;
        }

        // 根据不同攻击阶段执行对应逻辑
        switch (state)
        {
            case AttackState.Ready:
                CheckAttackRange();
                break;

            case AttackState.Windup:
                UpdateWindup();
                break;

            case AttackState.Recovery:
                UpdateRecovery();
                break;
        }
    }

    private void CheckAttackRange()
    {
        // 检查玩家是否处于有效攻击距离
        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance > EffectiveAttackRange)
            return;

        // 检查敌人与玩家之间是否存在墙壁
        EnemyNavigationGrid grid =
            EnemyNavigationGrid.Instance;

        if (grid == null)
            return;

        if (!grid.HasLineOfSight(
            transform.position,
            player.position))
        {
            return;
        }

        // 有限撤离期间暂缓新攻击，结束后恢复正常判定
        if (enemyAI != null && !enemyAI.CanStartAttack)
            return;

        // 距离和视线均符合要求时发动攻击
        BeginAttack();
    }

    private void BeginAttack()
    {
        // 锁定攻击开始时的目标方向
        Vector2 direction =
            (Vector2)(
                player.position
                - transform.position
            );

        if (direction.sqrMagnitude > 0.0001f)
        {
            attackDirection =
                direction.normalized;
        }

        // 进入攻击前摇
        state = AttackState.Windup;

        stateTimer =
            Mathf.Max(0.01f, windupDuration);

        // 攻击期间停止移动，但保留 AI 状态更新
        enemyAI.StopMovement();

        // 开始蓄力动画
        attackVisual?.BeginWindup(
            attackDirection
        );

        // 显示实际攻击范围
        // 锁定范围攻击的目标位置
        lockedAreaPosition = player.position;

        // 根据攻击类型显示对应预警
        ShowAttackWarning();
    }

    // 根据不同攻击类型显示预警
    private void ShowAttackWarning()
    {
        if (attackWarning == null)
            return;

        // 每次攻击前先恢复预警原始位置
        attackWarning.transform.localPosition =
            originalWarningPosition;

        switch (attackType)
        {
            case EnemyAttackType.Melee:

                // 原有近战扇形预警
                attackWarning.Show(
                    attackDirection,
                    attackRange,
                    attackAngle
                );

                break;

            case EnemyAttackType.Projectile:

                // 显示远程攻击方向
                attackWarning.Show(
                    attackDirection,
                    projectileMaxDistance,
                    projectileWarningAngle
                );

                break;

            case EnemyAttackType.Area:

                // 将预警移动至锁定的目标位置
                Vector3 warningPosition =
                    attackWarning.transform.position;

                warningPosition.x =
                    lockedAreaPosition.x;

                warningPosition.y =
                    lockedAreaPosition.y;

                attackWarning.transform.position =
                    warningPosition;

                // 绘制完整圆形范围
                attackWarning.Show(
                    Vector2.right,
                    areaRadius,
                    360f
                );

                break;
        }
    }


    // 隐藏预警并恢复原始位置
    private void HideAttackWarning()
    {
        if (attackWarning == null)
            return;

        attackWarning.Hide();

        attackWarning.transform.localPosition =
            originalWarningPosition;
    }

    private void UpdateWindup()
    {
        stateTimer -= Time.deltaTime;

        // 计算当前蓄力动作的完成比例
        float progress =
            1f - stateTimer
            / Mathf.Max(
                0.01f, windupDuration
            );

        attackVisual?.UpdateWindup(
            Mathf.Clamp01(progress)
        );

        if (stateTimer <= 0f)
        {
            // 前摇结束，关闭攻击预警
            HideAttackWarning();

            // 开始攻击动作
            // 只有近战敌人使用当前的挥击动画
            if (attackType == EnemyAttackType.Melee)
            {
                attackVisual?.PlayStrike();
            }
            else
            {
                attackVisual?.ResetVisual();
            }

            // 同时进行实际伤害判定
            PerformAttack();

            // 进入攻击后摇
            state = AttackState.Recovery;

            stateTimer =
                Mathf.Max(
                    0.01f,
                    recoveryDuration
                );
        }
    }

    // 根据敌人攻击类型执行对应逻辑
    private void PerformAttack()
    {
        if (selfHealth.IsDead ||
            playerHealth == null ||
            playerHealth.IsDead)
        {
            return;
        }

        switch (attackType)
        {
            case EnemyAttackType.Melee:

                PerformMeleeAttack();
                break;

            case EnemyAttackType.Projectile:

                PerformProjectileAttack();
                break;

            case EnemyAttackType.Area:

                PerformAreaAttack();
                break;
        }
    }


    // 释放远程投射物
    private void PerformProjectileAttack()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning(
                gameObject.name +
                ": Missing Projectile Prefab.",
                this
            );

            return;
        }

        // 使用前摇开始时锁定的攻击方向
        // 不在释放时重新追踪玩家
        Vector2 spawnPosition =
            (Vector2)transform.position +
            attackDirection *
            projectileSpawnOffset;

        // 创建投射物
        CombatProjectile projectile =
            Instantiate(
                projectilePrefab,
                spawnPosition,
                Quaternion.identity
            );

        // 初始化箭矢属性
        projectile.Initialize(
            transform,
            attackDirection,
            attackDamage,
            projectileSpeed,
            projectileMaxDistance,
            projectileTargetLayer
        );
    }


    // 执行延迟范围攻击
    private void PerformAreaAttack()
    {
        // 玩家当前位置与锁定区域之间的距离
        float distance = Vector2.Distance(
            player.position,
            lockedAreaPosition
        );

        // 玩家已经离开预警范围
        if (distance > areaRadius)
            return;

        EnemyNavigationGrid grid =
            EnemyNavigationGrid.Instance;

        // 检查施法者到锁定施法位置的视线
        if (grid == null ||
            !grid.HasLineOfSight(
                transform.position,
                lockedAreaPosition))
        {
            return;
        }

        // 目标与范围攻击中心之间不能隔着墙壁
        if (!grid.HasLineOfSight(
            lockedAreaPosition,
            player.position))
        {
            return;
        }

        // 通过通用生命系统计算伤害
        playerHealth.TakeDamage(attackDamage);
    }

    private void PerformMeleeAttack()
    {
        // 计算敌人到玩家的方向与距离
        Vector2 targetDirection =
            (Vector2)(player.position - transform.position);

        float distance = targetDirection.magnitude;

        // 玩家超出攻击距离，本次攻击落空
        if (distance > attackRange)
            return;

        // 判断玩家是否位于锁定的攻击角度内
        if (targetDirection.sqrMagnitude > 0.0001f)
        {
            float angle = Vector2.Angle(
                attackDirection,
                targetDirection
            );

            if (angle > attackAngle / 2f)
                return;
        }

        // 攻击释放时再次检查是否存在墙壁
        EnemyNavigationGrid grid =
            EnemyNavigationGrid.Instance;

        if (grid == null ||
            !grid.HasLineOfSight(
                transform.position,
                player.position))
        {
            return;
        }

        // 同时满足距离、角度和视线条件
        playerHealth.TakeDamage(attackDamage);
    }

    private void UpdateRecovery()
    {
        stateTimer -= Time.deltaTime;

        // 计算已经经过的后摇时间
        float elapsedTime =
            Mathf.Max(
                0f,
                recoveryDuration - stateTimer
            );

        // 当前挥击恢复动画仅适用于近战
        if (attackType == EnemyAttackType.Melee)
        {
            attackVisual?.UpdateRecovery(
                elapsedTime,
                recoveryDuration
            );
        }

        if (stateTimer <= 0f)
        {
            // 恢复怪物外观
            attackVisual?.ResetVisual();

            // 恢复攻击准备状态
            state = AttackState.Ready;
            enemyAI.enabled = true;

            // 让远程单位在下一次攻击之前优先检查撤离
            _ = enemyAI.CanStartAttack;
        }
    }

    private void OnGUI()
    {
        // 暂时使用下方独立指示器显示攻击预警
        // 不在这里绘制正式游戏界面
    }

    private void OnDisable()
    {
        // 清除攻击状态
        state = AttackState.Ready;
        stateTimer = 0f;

        // 关闭攻击预警
        HideAttackWarning();

        // 恢复外观状态
        attackVisual?.ResetVisual();

        // 单独禁用攻击组件时恢复存活敌人的追击
        if (gameObject.activeInHierarchy
            && selfHealth != null
            && !selfHealth.IsDead
            && enemyAI != null
            && playerHealth != null
            && !playerHealth.IsDead)
        {
            enemyAI.enabled = true;
        }
    }

    private void OnDrawGizmosSelected()
    {
        // 显示敌人的攻击判定范围
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}
