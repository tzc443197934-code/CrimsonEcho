
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]

    // 普通移动速度
    [SerializeField] private float moveSpeed = 5f;

    [Header("Dash Settings")]

    // 冲刺速度、持续时间和冷却时间
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 1.2f;

    [Header("Dash Visual")]

    // 冲刺期间的角色颜色
    [SerializeField] private Color dashColor = Color.white;

    private Rigidbody2D rb;

    // 玩家自身的物理碰撞体
    private Collider2D[] playerColliders;

    // 记录冲刺期间临时忽略的碰撞关系
    private readonly List<(
        Collider2D player,
        Collider2D enemy
    )> ignoredDashCollisions =
        new List<(
            Collider2D player,
            Collider2D enemy
        )>();
    private PlayerAim playerAim;
    // 玩家战斗动作控制组件
    private PlayerCombat playerCombat;
    private SpriteRenderer spriteRenderer;

    // 玩家统一属性组件
    private PlayerStats playerStats;

    // 记录本次冲刺开始时的速度
    private float activeDashSpeed;

    // 本次冲刺的起始位置
    private Vector2 dashStartPosition;

    // 本次冲刺预先计算出的合法终点
    private Vector2 dashTargetPosition;

    // 本次冲刺允许的最大移动距离
    private float dashMaxDistance;

    [Header("Dash Collision Settings")]

    // 冲刺终点检测的搜索间隔
    [SerializeField] private float dashSafetyStep = 0.1f;

    // 找不到安全落点时的额外搜索距离
    [SerializeField] private float dashSafetyRadius = 1.5f;

    // 玩家与敌人之间预留的安全距离
    [SerializeField] private float dashSafetyPadding = 0.03f;

    // 记录本次冲刺实际经过的位置
    private readonly List<Vector2> dashPath =
        new List<Vector2>();

    // 缓存碰撞检测结果
    private readonly List<RaycastHit2D> dashSafetyHits =
        new List<RaycastHit2D>();

    // 普通移动方向与冲刺方向
    private Vector2 movement;
    private Vector2 dashDirection;

    // 冲刺剩余时间与冷却剩余时间
    private float dashTimer;
    private float cooldownTimer;

    private bool dashRequested;
    private Color originalColor;

    // 对外提供冲刺状态
    public bool IsDashing { get; private set; }

    // 无敌状态，供后续伤害系统读取
    public bool IsInvincible => IsDashing;

    // 是否可以再次冲刺
    // 是否已经发出冲刺请求
    public bool IsDashRequested =>
        dashRequested;

    // 是否可以发动冲刺
    public bool CanDash =>
        !IsDashing &&
        !dashRequested &&
        cooldownTimer <= 0f &&
        (
            playerCombat == null ||
            playerCombat.CanDashDuringAttack
        );

    // 剩余冷却时间，供后续UI读取
    public float DashCooldownRemaining => cooldownTimer;

    private void Awake()
    {
        // 获取玩家已有的组件
        rb = GetComponent<Rigidbody2D>();
        // 获取玩家自身的全部碰撞体
        playerColliders =
            GetComponentsInChildren<Collider2D>();
        playerAim = GetComponent<PlayerAim>();
        playerCombat = GetComponent<PlayerCombat>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // 保存角色原本的颜色
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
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

        // 保存冲刺冷却的剩余比例
        float remainingFraction =
            dashCooldown > 0f
            ? Mathf.Clamp01(cooldownTimer / dashCooldown)
            : 0f;

        // 更新移动与冲刺属性
        moveSpeed = stats.moveSpeed;

        dashSpeed = stats.dashSpeed;
        dashDuration = stats.dashDuration;

        // 读取已经计算过冷却缩减的实际CD
        dashCooldown = playerStats.FinalDashCooldown;

        // 恢复原有冷却进度
        cooldownTimer =
            dashCooldown * remainingFraction;
    }

    private void OnDestroy()
    {
        if (playerStats != null)
        {
            playerStats.OnStatsChanged -= ApplyPlayerStats;
        }
    }

    private void Update()
    {
        // 战斗暂停期间，不处理玩家移动和冲刺输入
        if (Time.timeScale <= 0f)
            return;

        // 更新冲刺冷却时间
        cooldownTimer = Mathf.Max(
            0f,
            cooldownTimer - Time.deltaTime
        );

        ReadMovementInput();

        Keyboard keyboard = Keyboard.current;

        // 检测空格键是否刚刚按下
        if (keyboard != null &&
            keyboard.spaceKey.wasPressedThisFrame &&
            CanDash &&
            Time.timeScale > 0f)
        {
            RequestDash();
        }
    }

    private void ReadMovementInput()
    {
        movement = Vector2.zero;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // 读取 WASD 方向输入
        if (keyboard.wKey.isPressed)
            movement.y += 1;

        if (keyboard.sKey.isPressed)
            movement.y -= 1;

        if (keyboard.dKey.isPressed)
            movement.x += 1;

        if (keyboard.aKey.isPressed)
            movement.x -= 1;

        // 防止斜向移动速度过快
        movement = movement.normalized;
    }

    private void RequestDash()
    {
        // 移动时优先沿移动方向冲刺
        if (movement.sqrMagnitude > 0.01f)
        {
            dashDirection = movement;
        }
        // 静止时沿鼠标瞄准方向冲刺
        else if (playerAim != null)
        {
            dashDirection = playerAim.AimDirection;
        }
        else
        {
            dashDirection = Vector2.right;
        }

        dashDirection = dashDirection.normalized;

        // 将冲刺请求交给物理更新处理
        dashRequested = true;
    }

    // 冲刺期间忽略玩家与怪物的物理碰撞
    private void IgnoreEnemyCollisions()
    {
        if (playerColliders == null)
            return;

        // 查找当前场景中的有效敌人
        EnemyAI[] enemies =
            FindObjectsByType<EnemyAI>(
                FindObjectsSortMode.None
            );

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null)
                continue;

            Collider2D[] enemyColliders =
                enemy.GetComponentsInChildren
                    <Collider2D>();

            foreach (Collider2D playerCollider
                in playerColliders)
            {
                if (playerCollider == null
                    || !playerCollider.enabled
                    || playerCollider.isTrigger)
                {
                    continue;
                }

                foreach (Collider2D enemyCollider
                    in enemyColliders)
                {
                    if (enemyCollider == null
                        || !enemyCollider.enabled
                        || enemyCollider.isTrigger)
                    {
                        continue;
                    }

                    // 不修改其他系统已忽略的碰撞关系
                    if (Physics2D.GetIgnoreCollision(
                        playerCollider,
                        enemyCollider))
                    {
                        continue;
                    }

                    // 临时关闭这两个碰撞体之间的碰撞
                    Physics2D.IgnoreCollision(
                        playerCollider,
                        enemyCollider,
                        true
                    );

                    // 记录需要恢复的碰撞关系
                    ignoredDashCollisions.Add(
                        (playerCollider, enemyCollider)
                    );
                }
            }
        }
    }


    // 恢复冲刺期间忽略的碰撞关系
    private void RestoreEnemyCollisions(
        bool forceRestore = false)
    {
        for (int i =
            ignoredDashCollisions.Count - 1;
            i >= 0;
            i--)
        {
            var pair =
                ignoredDashCollisions[i];

            // 敌人可能已经死亡并被销毁
            if (pair.player == null
                || pair.enemy == null
                || !pair.player.enabled
                || !pair.enemy.enabled
                || !pair.player.gameObject.activeInHierarchy
                || !pair.enemy.gameObject.activeInHierarchy)
            {
                ignoredDashCollisions.RemoveAt(i);
                continue;
            }

            // 如果冲刺结束时仍与怪物重叠，
            // 则等待双方分离后再恢复碰撞
            if (!forceRestore)
            {
                ColliderDistance2D distance =
                    pair.player.Distance(pair.enemy);

                if (!distance.isValid
                    || distance.isOverlapped)
                {
                    continue;
                }
            }

            Physics2D.IgnoreCollision(
                pair.player,
                pair.enemy,
                false
            );

            ignoredDashCollisions.RemoveAt(i);
        }
    }

    // 检查玩家当前是否与冲刺期间忽略的敌人重叠
    private bool IsDashPositionSafe()
    {
        foreach (var pair in ignoredDashCollisions)
        {
            if (pair.player == null ||
                pair.enemy == null ||
                !pair.player.enabled ||
                !pair.enemy.enabled ||
                !pair.player.gameObject.activeInHierarchy ||
                !pair.enemy.gameObject.activeInHierarchy)
            {
                continue;
            }

            // 使用真实碰撞体计算距离
            ColliderDistance2D distance =
                pair.player.Distance(pair.enemy);

            if (!distance.isValid ||
                distance.isOverlapped ||
                distance.distance < dashSafetyPadding)
            {
                return false;
            }
        }

        return true;
    }


    // 检查位置修正是否会穿过墙壁或其他实体障碍物
    private bool IsDashCorrectionPathClear(
        Vector2 targetPosition)
    {
        Vector2 offset =
            targetPosition - rb.position;

        float distance = offset.magnitude;

        if (distance <= 0.001f)
            return true;

        foreach (Collider2D playerCollider
            in playerColliders)
        {
            if (playerCollider == null ||
                !playerCollider.enabled ||
                playerCollider.isTrigger)
            {
                continue;
            }

            ContactFilter2D filter =
                new ContactFilter2D();

            filter.useTriggers = false;

            filter.SetLayerMask(
                Physics2D.GetLayerCollisionMask(
                    playerCollider.gameObject.layer
                )
            );

            dashSafetyHits.Clear();

            playerCollider.Cast(
                offset.normalized,
                filter,
                dashSafetyHits,
                distance
            );

            foreach (RaycastHit2D hit in dashSafetyHits)
            {
                Collider2D other = hit.collider;

                if (other == null ||
                    other.attachedRigidbody == rb)
                {
                    continue;
                }

                // 敌人允许在冲刺位置修正期间被穿过
                if (Physics2D.GetIgnoreCollision(
                    playerCollider,
                    other))
                {
                    continue;
                }

                // 不允许位置修正穿过墙壁
                // 或其他正常参与碰撞的物体
                if (hit.distance < distance - 0.001f)
                    return false;
            }
        }

        return true;
    }


    // 尝试移动到指定的安全位置
    private bool TryDashSafetyPosition(
        Vector2 targetPosition)
    {
        Vector2 originalPosition = rb.position;

        // 防止位置修正穿墙
        if (!IsDashCorrectionPathClear(targetPosition))
            return false;

        // 只修正玩家位置，不移动敌人
        rb.position = targetPosition;

        Physics2D.SyncTransforms();

        if (IsDashPositionSafe())
            return true;

        // 如果候选位置不合法，则恢复原位
        rb.position = originalPosition;

        Physics2D.SyncTransforms();

        return false;
    }


    // 冲刺结束时寻找合法落点
    private bool ResolveDashOverlap()
    {
        // 没有重叠时，无需进行位置修正
        if (IsDashPositionSafe())
            return true;

        Vector2 endPosition = rb.position;

        Vector2 segmentStart = endPosition;

        float step = Mathf.Max(
            0.05f,
            dashSafetyStep
        );

        // 优先沿着本次冲刺实际经过的路线
        // 向后寻找最近的安全位置
        for (int i = dashPath.Count - 1;
            i >= 0;
            i--)
        {
            Vector2 segmentEnd = dashPath[i];

            float distance = Vector2.Distance(
                segmentStart,
                segmentEnd
            );

            int samples = Mathf.Max(
                1,
                Mathf.CeilToInt(distance / step)
            );

            for (int j = 1; j <= samples; j++)
            {
                Vector2 candidate = Vector2.Lerp(
                    segmentStart,
                    segmentEnd,
                    (float)j / samples
                );

                if (TryDashSafetyPosition(candidate))
                    return true;
            }

            segmentStart = segmentEnd;
        }

        // 原冲刺路径全部被占用时
        // 尝试寻找附近的其他合法位置
        const int directionCount = 16;

        for (float radius = step;
            radius <= dashSafetyRadius + 0.001f;
            radius += step)
        {
            for (int i = 0;
                i < directionCount;
                i++)
            {
                float angle =
                    i * Mathf.PI * 2f /
                    directionCount;

                Vector2 direction = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                );

                Vector2 candidate =
                    endPosition + direction * radius;

                if (TryDashSafetyPosition(candidate))
                    return true;
            }
        }

        // 极端情况下没有合法位置
        // 保留临时碰撞保护，避免产生物理弹飞
        return false;
    }

    // 检查候选冲刺终点是否合法
    // 只进行检测，不实际改变玩家最终位置
    private bool CanUseDashTarget(
        Vector2 targetPosition)
    {
        Vector2 originalPosition = rb.position;

        // 检查当前位置到目标位置之间是否存在墙壁
        if (!IsDashCorrectionPathClear(targetPosition))
            return false;

        // 临时移动碰撞体，检测真实占用情况
        rb.position = targetPosition;

        Physics2D.SyncTransforms();

        bool isSafe = IsDashPositionSafe();

        // 在物理模拟前恢复原位置
        rb.position = originalPosition;

        Physics2D.SyncTransforms();

        return isSafe;
    }


    // 提前计算冲刺允许到达的最远合法位置
    private Vector2 CalculateDashTarget(
        Vector2 startPosition,
        float maxDistance)
    {
        float step = Mathf.Max(
            0.05f,
            dashSafetyStep
        );

        maxDistance = Mathf.Max(
            0f,
            maxDistance
        );

        int samples = Mathf.CeilToInt(
            maxDistance / step
        );

        // 从理论终点开始向后检测
        for (int i = 0; i <= samples; i++)
        {
            float distance = Mathf.Max(
                0f,
                maxDistance - i * step
            );

            Vector2 candidate =
                startPosition +
                dashDirection * distance;

            // 找到最远的合法位置后立即返回
            if (CanUseDashTarget(candidate))
                return candidate;
        }

        // 没有合法的前进位置时，不继续向前冲刺
        return startPosition;
    }

    private void StartDash()
    {
        dashRequested = false;

        // 冲刺优先于普通攻击
        // 取消攻击前摇时不会产生伤害
        if (playerCombat != null)
        {
            playerCombat.CancelAttack();
        }

        // 激活冲刺及无敌状态
        IsDashing = true;

        // 临时忽略玩家与敌人的碰撞
        IgnoreEnemyCollisions();

        // 保存本次冲刺属性
        activeDashSpeed = dashSpeed;
        dashTimer = dashDuration;
        cooldownTimer = dashCooldown;

        // 记录冲刺起始位置
        dashStartPosition = rb.position;

        // 计算理论最大冲刺距离
        dashMaxDistance =
            activeDashSpeed * dashDuration;

        // 提前确定本次冲刺的合法终点
        dashTargetPosition = CalculateDashTarget(
            dashStartPosition,
            dashMaxDistance
        );

        // 记录实际冲刺路径
        // 仅用于特殊情况下的安全保护
        dashPath.Clear();
        dashPath.Add(rb.position);

        // 改变颜色，提供冲刺视觉反馈
        if (spriteRenderer != null)
            spriteRenderer.color = dashColor;
    }

    private void EndDash()
    {
        // 结束冲刺并恢复原本的颜色
        IsDashing = false;
        dashTimer = 0f;

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void FixedUpdate()
    {
        // 在物理更新中处理冲刺请求
        if (dashRequested)
            StartDash();

        if (IsDashing)
        {
            // 记录玩家实际经过的位置
            dashPath.Add(rb.position);

            // 兼容冲刺过程中生成的新敌人
            IgnoreEnemyCollisions();

            // 冲刺时间结束
            if (dashTimer <= 0f)
            {
                rb.linearVelocity = Vector2.zero;

                // 只有特殊情况下发生重叠，
                // 才执行最终安全修正
                if (!IsDashPositionSafe())
                {
                    ResolveDashOverlap();
                }

                // 结束冲刺及无敌状态
                EndDash();

                // 恢复正常敌人碰撞
                RestoreEnemyCollisions();

                return;
            }

            // 检测本次冲刺目标是否仍然有效
            // 防止移动中的敌人突然占据终点
            if (!CanUseDashTarget(dashTargetPosition))
            {
                float remainingDistance =
                    Mathf.Max(
                        0f,
                        Vector2.Dot(
                            dashTargetPosition - rb.position,
                            dashDirection
                        )
                    );

                // 只允许缩短剩余冲刺距离
                dashTargetPosition =
                    CalculateDashTarget(
                        rb.position,
                        remainingDistance
                    );
            }

            // 计算距离合法终点的剩余距离
            float distanceToTarget =
                Mathf.Max(
                    0f,
                    Vector2.Dot(
                        dashTargetPosition - rb.position,
                        dashDirection
                    )
                );

            // 控制最后一个物理更新的持续时间
            float stepTime = Mathf.Min(
                dashTimer,
                Time.fixedDeltaTime
            );

            // 计算本次物理更新允许移动的距离
            float moveDistance = Mathf.Min(
                activeDashSpeed * stepTime,
                distanceToTarget
            );

            // 已经到达合法终点时停止移动
            if (moveDistance <= 0.001f)
            {
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                // 沿原冲刺方向移动
                rb.linearVelocity =
                    dashDirection *
                    (
                        moveDistance /
                        Time.fixedDeltaTime
                    );
            }

            // 正常消耗冲刺时间
            dashTimer = Mathf.Max(
                0f,
                dashTimer - stepTime
            );

            return;
        }

        // 恢复已经分离的敌人碰撞
        RestoreEnemyCollisions();

        // 默认保持正常移动速度
        float actionMoveMultiplier = 1f;

        // 根据战斗动作调整移动速度
        if (playerCombat != null &&
            playerCombat.isActiveAndEnabled)
        {
            actionMoveMultiplier =
                playerCombat.AttackMoveMultiplier;
        }

        // 应用普通移动速度及动作限制
        rb.linearVelocity =
            movement *
            moveSpeed *
            actionMoveMultiplier;
    }

    private void OnDisable()
    {
        // 对象被禁用时清除冲刺状态
        dashRequested = false;
        EndDash();

        // 组件被禁用时清除临时碰撞关系
        RestoreEnemyCollisions(true);

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }
}
