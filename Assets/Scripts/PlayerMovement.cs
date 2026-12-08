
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
    private SpriteRenderer spriteRenderer;

    // 玩家统一属性组件
    private PlayerStats playerStats;

    // 记录本次冲刺开始时的速度
    private float activeDashSpeed;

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
    public bool CanDash =>
        !IsDashing &&
        !dashRequested &&
        cooldownTimer <= 0f;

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

    private void StartDash()
    {
        dashRequested = false;

        // 激活冲刺状态与无敌状态
        IsDashing = true;

        // 开始冲刺时临时忽略怪物碰撞
        IgnoreEnemyCollisions();

        // 保存本次冲刺开始时的属性
        activeDashSpeed = dashSpeed;

        dashTimer = dashDuration;
        cooldownTimer = dashCooldown;

        // 改变颜色，提供基础视觉反馈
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
        // 在物理更新中正式开始冲刺
        if (dashRequested)
            StartDash();

        if (IsDashing)
        {
            // 上一次物理更新已完成最后一段冲刺
            if (dashTimer <= 0f)
            {
                EndDash();
            }
            else
            {
                // 控制最后一步的距离，避免超出持续时间
                float stepTime = Mathf.Min(
                    dashTimer,
                    Time.fixedDeltaTime
                );

                // 兼容冲刺途中生成的新敌人
                IgnoreEnemyCollisions();

                float stepRatio =
                    stepTime / Time.fixedDeltaTime;

                rb.linearVelocity =
                    dashDirection * activeDashSpeed * stepRatio;

                dashTimer = Mathf.Max(
                    0f,
                    dashTimer - stepTime
                );

                return;
            }
        }

        // 非冲刺状态下正常移动
        // 恢复已经与玩家分离的敌人碰撞
        RestoreEnemyCollisions();

        // 非冲刺状态下正常移动
        rb.linearVelocity =
            movement * moveSpeed;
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
