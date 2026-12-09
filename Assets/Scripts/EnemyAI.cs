using System.Collections.Generic;
using UnityEngine;

// 敌人的寻路、攻击站位及移动决策
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    public enum EnemyBehaviorType { Melee, Flanker, Heavy, Ranged, Caster }

    [Header("Tactical Settings")]
    [SerializeField] private EnemyBehaviorType behaviorType = EnemyBehaviorType.Melee;
    [SerializeField, Range(0.1f, 0.95f)] private float preferredRangeFraction = 0.8f;
    [SerializeField, Min(0f)] private float retreatTriggerDistance = 1.5f;
    [SerializeField, Min(0.1f)] private float retreatDuration = 0.55f;
    [SerializeField, Min(0f)] private float retreatCooldown = 3f;
    [SerializeField, Range(0.1f, 1f)] private float retreatSpeedMultiplier = 0.85f;
    private float retreatUntil;
    private static readonly float[] retreatAngles =
        { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 90f, -90f };
    private float nextRetreatTime;
    private bool retreating;

    [Header("Tactical Debug")]

    [SerializeField]
    private bool showTacticalDebug = true;

    // 在 Inspector 中显示当前是否正在撤离
    [SerializeField]
    private bool debugIsRetreating;

    // 显示下一次允许撤离的剩余时间
    [SerializeField]
    private float debugRetreatCooldown;

    // 显示当前敌人与玩家的距离
    [SerializeField]
    private float debugPlayerDistance;

    // 根据战术类型及实际攻击类型识别远程敌人
    private bool IsRanged =>
        behaviorType == EnemyBehaviorType.Ranged ||
        behaviorType == EnemyBehaviorType.Caster ||
        (
            enemyAttack != null &&
            (
                enemyAttack.CurrentAttackType ==
                    EnemyAttack.EnemyAttackType.Projectile ||
                enemyAttack.CurrentAttackType ==
                    EnemyAttack.EnemyAttackType.Area
            )
        );

    // 仅在有限撤离期间阻止启动新攻击，绝不取消正在进行的攻击
    public bool CanStartAttack
    {
        get
        {
            if (retreating && Time.time < retreatUntil && pathIndex < currentPath.Count)
                return false;
            if (!IsRanged || player == null || !isActiveAndEnabled ||
                Time.time < nextRetreatTime)
                return true;

            // 攻击在 Update 中判定，确保它不会抢先打断撤离决策
            EnemyNavigationGrid grid = EnemyNavigationGrid.Instance;
            float desired = GetDesiredDistance();
            Vector2 target = player.position;
            if (grid != null &&
                Vector2.Distance(rb.position, target) <
                    retreatTriggerDistance)
            {
                nextRetreatTime = Time.time + retreatDuration + retreatCooldown;
                if (TryBeginRetreat(grid, target, desired))
                {
                    retreating = true;
                    retreatUntil = Time.time + retreatDuration;
                    return false;
                }
            }
            return true;
        }
    }

    [Header("Movement Settings")]

    [SerializeField]
    private float moveSpeed = 2.8f;

    [SerializeField]
    private float detectionRange = 12f;

    [SerializeField]
    private float stoppingDistance = 0.95f;


    [Header("Navigation Settings")]

    // 敌人身体的寻路半径
    [SerializeField, Min(0.1f)]
    private float agentRadius = 0.4f;

    // 路径重新计算间隔
    [SerializeField, Min(0.1f)]
    private float repathInterval = 0.4f;

    // 到达路径节点的判定距离
    [SerializeField]
    private float waypointTolerance = 0.08f;


    [Header("Positioning Settings")]

    // 攻击站位之间的额外间距
    [SerializeField]
    private float positionSpacing = 0.2f;

    // 围绕玩家采样的候选攻击位置数量
    [SerializeField, Min(4)]
    private int positionSamples = 16;

    [Header("Crowd Navigation Settings")]
    [SerializeField, Min(0f)] private float crowdInfluenceRadius = 0.6f;
    [SerializeField, Min(0f)] private float crowdAvoidanceWeight = 4f;
    [SerializeField, Min(0f)] private float reservationAvoidanceWeight = 2f;
    [SerializeField, Min(0f)] private float positionRetentionBonus = 0.6f;
    [SerializeField, Min(0.1f)] private float blockedRepathTime = 0.4f;
    [SerializeField, Min(0.01f)] private float minimumProgress = 0.05f;
    private bool forceRepath;
    private float blockedTimer;
    private float bestWaypointDistance = float.PositiveInfinity;
    private int trackedWaypointIndex = -1;
    private static readonly float[] avoidanceAngles = { 30f, -30f, 60f, -60f, 85f, -85f };


    [Header("Collision Settings")]

    // 提前预留的身体安全距离
    [SerializeField]
    private float collisionSkin = 0.12f;

    // 前方阻挡检测距离
    [SerializeField]
    private float avoidanceLookAhead = 0.3f;


    [Header("Debug Settings")]

    [SerializeField]
    private bool showPath = true;


    private Rigidbody2D rb;
    private Transform player;

    private Health selfHealth;
    private Health playerHealth;
    private EnemyAttack enemyAttack;

    private RigidbodyConstraints2D originalConstraints;

    private bool positionLocked;

    // 记录当前选择的绕行方向
    private float preferredAvoidanceSide;

    // 保持绕行方向的时间
    private float avoidanceSideUntil;

    [SerializeField, Min(0f)]
    private float avoidanceSideHoldTime = 0.6f;

    private float nextRepathTime;

    private List<Vector2> currentPath =
        new List<Vector2>();

    private int pathIndex;

    private Vector2 reservedPosition;
    private bool hasReservedPosition;

    private Vector2 lastPlayerPosition;

    // 保存当前场景中的敌人
    private static readonly HashSet<EnemyAI>
        activeAgents = new HashSet<EnemyAI>();

    private readonly RaycastHit2D[] movementHits =
        new RaycastHit2D[32];

    private ContactFilter2D movementFilter;

    public bool IsChasing { get; private set; }


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        selfHealth = GetComponent<Health>();

        enemyAttack = GetComponent<EnemyAttack>();

        originalConstraints = rb.constraints;

        // 检测实体碰撞体，忽略区域触发器
        movementFilter = new ContactFilter2D();

        movementFilter.useTriggers = false;

        activeAgents.Add(this);
    }


    private void Start()
    {
        FindPlayer();

        // 错开不同敌人的首次寻路时间
        nextRepathTime =
            Time.time + Random.Range(0f, 0.15f);
    }


    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
            return;

        player = playerObject.transform;

        playerHealth =
            playerObject.GetComponent<Health>();
    }


    private void FixedUpdate()
    {
        if (player == null) FindPlayer();
        if (player == null || (selfHealth != null && selfHealth.IsDead) ||
            (playerHealth != null && playerHealth.IsDead))
        {
            retreating = false; ClearPath(); StopMovement(); return;
        }
        EnemyNavigationGrid grid = EnemyNavigationGrid.Instance;
        if (grid == null) { retreating = false; StopMovement(); return; }
        Vector2 playerPosition = player.position;
        float distance = Vector2.Distance(rb.position, playerPosition);

        debugIsRetreating = retreating;

        debugRetreatCooldown = Mathf.Max(
            0f,
            nextRetreatTime - Time.time
        );

        debugPlayerDistance = distance;

        if (distance > detectionRange)
        {
            retreating = false; ClearPath(); StopMovement(); return;
        }
        // 攻击前摇和后摇期间锁定敌人位置
        if (enemyAttack != null &&
            enemyAttack.IsAttacking)
        {
            if (!positionLocked)
            {
                rb.constraints =
                    originalConstraints |
                    RigidbodyConstraints2D.FreezePositionX |
                    RigidbodyConstraints2D.FreezePositionY;

                positionLocked = true;
            }

            StopMovement();
            return;
        }

        // 攻击结束后恢复原有刚体约束
        if (positionLocked)
        {
            rb.constraints = originalConstraints;

            positionLocked = false;

            // 如果已经进入撤离状态，
            // 保留刚刚计算出的撤离路径
            if (!retreating)
            {
                ClearPath();

                nextRepathTime = Time.time;
            }
        }

        bool hasSight = grid.HasLineOfSight(rb.position, playerPosition);
        float desired = GetDesiredDistance();
        float trigger = retreatTriggerDistance;

        // 远程敌人仅在短暂窗口内撤离，结束后必须重新允许攻击
        if (retreating && (Time.time >= retreatUntil || distance >= desired ||
                           pathIndex >= currentPath.Count))
        {
            retreating = false;
            ClearPath();
            nextRepathTime = Time.time;
        }
        if (IsRanged && !retreating && Time.time >= nextRetreatTime && distance < trigger)
        {
            nextRetreatTime = Time.time + retreatDuration + retreatCooldown;
            if (TryBeginRetreat(grid, playerPosition, desired))
            {
                retreating = true;
                retreatUntil = Time.time + retreatDuration;
            }
        }
        if (retreating)
        {
            FollowPath();
            return;
        }

        if (distance <= desired && hasSight)
        {
            ClearPath(); StopMovement(); return;
        }
        if (Time.time >= nextRepathTime)
        {
            nextRepathTime = Time.time + repathInterval + Random.Range(0f, 0.08f);
            RecalculatePath(grid, playerPosition);
        }
        FollowPath();
    }

    private float GetDesiredDistance()
    {
        float range = enemyAttack != null ? enemyAttack.EffectiveAttackRange : stoppingDistance;
        if (IsRanged)
            return Mathf.Max(0.01f, range * preferredRangeFraction);
        return Mathf.Min(range * 0.9f, Mathf.Max(agentRadius + 0.15f, stoppingDistance));
    }

    // 优先向远离玩家的合法位置短距离撤离；无路则直接战斗
    // 寻找远离玩家的合法撤离位置
    private bool TryBeginRetreat(
        EnemyNavigationGrid grid,
        Vector2 playerPosition,
        float desired)
    {
        if (showTacticalDebug)
        {
            Debug.Log(
                gameObject.name +
                ": Attempting retreat.",
                this
            );
        }

        Vector2 away =
            rb.position - playerPosition;

        if (away.sqrMagnitude < 0.001f)
            away = Vector2.right;

        away.Normalize();

        float currentDistance =
            Vector2.Distance(
                rb.position,
                playerPosition
            );

        float travel =
            moveSpeed *
            retreatSpeedMultiplier *
            retreatDuration;

        Vector2 bestPosition =
            rb.position;

        float bestScore =
            float.NegativeInfinity;

        bool foundPosition = false;

        // 包含正后方、斜后方和侧面
        foreach (float angle in retreatAngles)
        {
            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle) *
                away;

            // 使用真实碰撞体检测可用空间
            float clearance = GetClearDistance(
                direction,
                travel
            );

            // 从较远的位置逐渐向近处搜索
            for (float length = clearance;
                 length >= 0.05f;
                 length -= 0.1f)
            {
                Vector2 candidate =
                    rb.position +
                    direction * length;

                // 不允许撤离进入墙壁
                if (!grid.IsPositionWalkable(
                    candidate,
                    agentRadius))
                {
                    continue;
                }

                // 撤离终点不能占用其他敌人的身体
                if (!IsPositionAvailable(candidate))
                    continue;

                float newDistance =
                    Vector2.Distance(
                        candidate,
                        playerPosition
                    );

                float distanceGain =
                    newDistance - currentDistance;

                // 撤离必须能够拉开距离
                if (distanceGain <= 0.01f)
                    continue;

                // 优先拉开距离，其次考虑路线拥堵
                float score =
                    distanceGain * 3f +
                    length * 0.5f -
                    CalculateCrowdCost(candidate)
                    * 0.1f;

                if (score > bestScore)
                {
                    bestScore = score;

                    bestPosition = candidate;

                    foundPosition = true;
                }
            }
        }

        // 无法找到合法位置时正常攻击
        if (!foundPosition)
        {
            if (showTacticalDebug)
            {
                Debug.Log(
                    gameObject.name +
                    ": Retreat failed - no safe position.",
                    this
                );
            }

            return false;
        }

        // 设置独立撤离路径
        currentPath = new List<Vector2>
    {
        bestPosition
    };

        pathIndex = 0;

        reservedPosition = bestPosition;

        hasReservedPosition = true;

        ResetProgress();

        if (showTacticalDebug)
        {
            Debug.Log(
                gameObject.name +
                ": Retreat started. Distance: " +
                Vector2.Distance(
                    rb.position,
                    bestPosition
                ).ToString("F2"),
                this
            );
        }

        return true;
    }


    // 根据玩家位置寻找可到达的攻击站位
    private void RecalculatePath(
        EnemyNavigationGrid grid,
        Vector2 playerPosition)
    {
        float desiredDistance = GetDesiredDistance();

        // 优先保持已有站位，减少敌人来回晃动
        bool playerMoved =
            Vector2.Distance(
                playerPosition,
                lastPlayerPosition
            ) > 0.35f;

        if (!forceRepath && !playerMoved &&
            hasReservedPosition &&
            pathIndex < currentPath.Count &&
            IsPositionAvailable(reservedPosition) &&
            grid.IsPositionWalkable(
                reservedPosition, agentRadius) &&
            grid.HasLineOfSight(
                reservedPosition, playerPosition))
        {
            return;
        }

        bool hadPreviousPosition = hasReservedPosition && !forceRepath;
        Vector2 previousPosition = reservedPosition;
        forceRepath = false;
        lastPlayerPosition = playerPosition;
        hasReservedPosition = false;

        Vector2 preferredDirection =
            rb.position - playerPosition;

        if (preferredDirection.sqrMagnitude < 0.001f)
            preferredDirection = Vector2.right;

        preferredDirection.Normalize();

        List<Vector2> candidates =
            new List<Vector2>();

        int samples = Mathf.Max(4, positionSamples);

        // 在玩家的周围寻找不同攻击位置
        for (int i = 0; i < samples; i++)
        {
            float angle = i * 360f / samples;

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle) *
                preferredDirection;

            Vector2 candidate =
                playerPosition +
                direction * desiredDistance;

            if (!grid.IsPositionWalkable(
                candidate, agentRadius))
            {
                continue;
            }

            if (!grid.HasLineOfSight(
                candidate, playerPosition))
            {
                continue;
            }

            if (!IsPositionAvailable(candidate))
                continue;

            candidates.Add(candidate);
        }

        // 优先寻找距离自身较近的位置
        candidates.Sort(
            (a, b) =>
                (a - rb.position).sqrMagnitude.CompareTo(
                    (b - rb.position).sqrMagnitude
                )
        );

        // 比较多个可到达站位的实际路径长度
        List<Vector2> bestPath = null;

        Vector2 bestPosition = Vector2.zero;

        float bestCost = float.PositiveInfinity;

        foreach (Vector2 candidate in candidates)
        {
            if (!grid.TryFindPath(
                rb.position,
                candidate,
                agentRadius,
                out List<Vector2> path, CalculateCrowdCost))
            {
                continue;
            }

            float cost = CalculatePathLength(path);
            if (hadPreviousPosition && Vector2.Distance(candidate, previousPosition) < 0.35f)
                cost -= positionRetentionBonus;

            // 强化近战适度偏好侧翼，重型敌人优先正面接近
            Vector2 candidateDirection = (candidate - playerPosition).normalized;
            float angle = Vector2.Angle(preferredDirection, candidateDirection);
            if (behaviorType == EnemyBehaviorType.Flanker)
                cost += Mathf.Abs(angle - 65f) * 0.015f;
            else if (behaviorType == EnemyBehaviorType.Heavy)
                cost += angle * 0.012f;

            if (cost < bestCost)
            {
                bestCost = cost;
                bestPath = path;
                bestPosition = candidate;
            }
        }

        if (bestPath != null)
        {
            currentPath = bestPath;
            pathIndex = 0;

            reservedPosition = bestPosition;
            hasReservedPosition = true;
            ResetProgress();
            return;
        }

        // 没有空闲攻击位置时等待
        // 不强行挤进其他敌人的身体
        ClearPath();
        StopMovement();
    }


    // 判断候选位置是否被其他敌人占用
    private bool IsPositionAvailable(Vector2 position)
    {
        foreach (EnemyAI other in activeAgents)
        {
            if (other == null ||
                other == this ||
                !other.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (other.selfHealth != null &&
                other.selfHealth.IsDead)
            {
                continue;
            }

            float minimumDistance =
                agentRadius +
                other.agentRadius +
                positionSpacing;

            // 检查其他敌人的实际身体位置
            if (Vector2.Distance(
                position,
                other.rb.position
            ) < minimumDistance)
            {
                return false;
            }

            // 检查其他敌人已经预约的站位
            if (other.hasReservedPosition &&
                Vector2.Distance(
                    position,
                    other.reservedPosition
                ) < minimumDistance)
            {
                return false;
            }
        }

        return true;
    }


    private float CalculateCrowdCost(Vector2 position)
    {
        float totalCost = 0f;
        foreach (EnemyAI other in activeAgents)
        {
            if (other == null || other == this || !other.gameObject.activeInHierarchy ||
                other.rb == null || (other.selfHealth != null && other.selfHealth.IsDead))
                continue;
            float bodyDistance = agentRadius + other.agentRadius;
            float influenceDistance = bodyDistance + Mathf.Max(0.001f, crowdInfluenceRadius);
            float influence = 1f - Mathf.InverseLerp(bodyDistance, influenceDistance,
                Vector2.Distance(position, other.rb.position));
            totalCost += influence * crowdAvoidanceWeight;
            if (other.hasReservedPosition)
                totalCost += (1f - Mathf.InverseLerp(bodyDistance, influenceDistance,
                    Vector2.Distance(position, other.reservedPosition))) * reservationAvoidanceWeight;
        }
        return totalCost;
    }

    private float CalculatePathLength(List<Vector2> path)
    {
        float cost = 0f;
        Vector2 previous = rb.position;
        foreach (Vector2 point in path)
        {
            float distance = Vector2.Distance(previous, point);
            int samples = Mathf.Max(1, Mathf.CeilToInt(distance / 0.25f));
            float crowdCost = 0f;
            for (int i = 1; i <= samples; i++)
                crowdCost += CalculateCrowdCost(Vector2.Lerp(previous, point, (float)i / samples));
            cost += distance * (1f + crowdCost / samples);
            previous = point;
        }
        return cost;
    }

    private void ResetProgress()
    {
        blockedTimer = 0f;
        trackedWaypointIndex = -1;
        bestWaypointDistance = float.PositiveInfinity;
    }

    private bool CheckPathProgress(float distance)
    {
        if (trackedWaypointIndex != pathIndex || bestWaypointDistance - distance >= minimumProgress)
        {
            trackedWaypointIndex = pathIndex;
            bestWaypointDistance = distance;
            blockedTimer = 0f;
            return true;
        }
        blockedTimer += Time.fixedDeltaTime;
        if (blockedTimer < blockedRepathTime) return true;
        forceRepath = true;
        retreating = false;
        ClearPath();
        StopMovement();
        nextRepathTime = Time.time + Random.Range(0.03f, 0.1f);
        return false;
    }


    private void FollowPath()
    {
        // 跳过已经到达的节点
        while (pathIndex < currentPath.Count &&
               Vector2.Distance(
                   rb.position,
                   currentPath[pathIndex]
               ) <= waypointTolerance)
        {
            pathIndex++;
        }

        if (pathIndex >= currentPath.Count)
        {
            StopMovement();
            return;
        }

        Vector2 target = currentPath[pathIndex];

        Vector2 difference = target - rb.position;

        float distance = difference.magnitude;

        if (distance < 0.001f)
        {
            StopMovement();
            return;
        }

        if (!CheckPathProgress(distance)) return;
        Vector2 direction = difference.normalized;

        float speed = Mathf.Min(
            moveSpeed * (retreating ? retreatSpeedMultiplier : 1f),
            distance / Time.fixedDeltaTime
        );

        if (retreating)
        {
            Vector2 away = (rb.position - (Vector2)player.position).normalized;
            float safe = GetClearDistance(direction, speed * Time.fixedDeltaTime);
            float safeSpeed = Mathf.Min(speed, safe / Time.fixedDeltaTime);
            if (Vector2.Dot(direction, away) < -0.05f || safeSpeed < 0.01f)
            {
                retreating = false; ClearPath(); StopMovement();
                nextRepathTime = Time.time; return;
            }
            rb.linearVelocity = direction * safeSpeed;
            IsChasing = true;
            return;
        }
        MoveWithAvoidance(direction, speed);
    }


    // 局部避让及前方阻挡检测
    private void MoveWithAvoidance(Vector2 desiredDirection, float speed)
    {
        float stepDistance = speed * Time.fixedDeltaTime;
        float checkDistance = stepDistance + avoidanceLookAhead;
        float forwardClearance = GetClearDistance(desiredDirection, checkDistance);
        if (forwardClearance >= checkDistance)
        {
            rb.linearVelocity = desiredDirection * speed;
            IsChasing = true; return;
        }
        Vector2 bestDirection = Vector2.zero;
        float bestSpeed = 0f;
        float bestScore = 0f;
        float forwardSpeed = Mathf.Min(speed, forwardClearance / Time.fixedDeltaTime);
        if (forwardSpeed > 0.01f)
        {
            bestDirection = desiredDirection;
            bestSpeed = forwardSpeed;
            bestScore = forwardSpeed / Mathf.Max(0.01f, speed) + 0.3f;
        }
        foreach (float angle in avoidanceAngles)
        {
            // 重型敌人仍能在受阻时绕行，但更偏好原方向
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * desiredDirection;
            float clearance = GetClearDistance(direction, checkDistance);
            float candidateSpeed = Mathf.Min(speed, clearance / Time.fixedDeltaTime);
            if (candidateSpeed < 0.01f) continue;
            float alignment = Vector2.Dot(direction, desiredDirection);
            Vector2 predictedPosition = rb.position + direction * Mathf.Min(clearance, checkDistance);
            float score = alignment * 0.8f + candidateSpeed / Mathf.Max(0.01f, speed) * 0.5f +
                clearance / Mathf.Max(0.01f, checkDistance) * 0.4f - CalculateCrowdCost(predictedPosition) * 0.2f;
            if (behaviorType == EnemyBehaviorType.Heavy) score -= Mathf.Abs(angle) * 0.003f;
            if (Time.time < avoidanceSideUntil && Mathf.Sign(angle) == preferredAvoidanceSide)
                score += 0.2f;
            if (score > bestScore)
            { bestScore = score; bestDirection = direction; bestSpeed = candidateSpeed; }
        }
        if (bestDirection.sqrMagnitude < 0.001f || bestSpeed < 0.01f)
        { StopMovement(); return; }
        float chosenAngle = Vector2.SignedAngle(desiredDirection, bestDirection);
        if (Mathf.Abs(chosenAngle) > 5f)
        {
            float chosenSide = Mathf.Sign(chosenAngle);
            if (chosenSide != preferredAvoidanceSide || Time.time >= avoidanceSideUntil)
            { preferredAvoidanceSide = chosenSide; avoidanceSideUntil = Time.time + avoidanceSideHoldTime; }
        }
        rb.linearVelocity = bestDirection * bestSpeed;
        IsChasing = true;
    }


    // 使用敌人实际碰撞体检测前方空间
    private float GetClearDistance(
        Vector2 direction,
        float distance)
    {
        float castDistance =
            distance + collisionSkin;

        int hitCount = rb.Cast(
            direction,
            movementFilter,
            movementHits,
            castDistance
        );

        float clearDistance = distance;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = movementHits[i];

            if (hit.collider == null)
                continue;

            if (hit.collider.attachedRigidbody == rb)
                continue;

            // 贴身时，形状投射可能把起点接触报告为零距离。
            // 仅在明确远离玩家时忽略该起点命中；墙壁和其他敌人仍阻挡。
            if (hit.distance <= 0.001f && player != null &&
                hit.collider.transform.IsChildOf(player) &&
                Vector2.Dot(direction, rb.position - (Vector2)player.position) > 0.01f)
            {
                continue;
            }

            clearDistance = Mathf.Min(
                clearDistance,
                Mathf.Max(
                    0f,
                    hit.distance - collisionSkin
                )
            );
        }

        return clearDistance;
    }


    public void StopMovement()
    {
        IsChasing = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }


    private void ClearPath()
    {
        currentPath.Clear();

        pathIndex = 0;

        hasReservedPosition = false;
        ResetProgress();
    }


    private void OnEnable()
    {
        // 攻击结束后恢复原有刚体约束
        if (rb != null && positionLocked)
        {
            rb.constraints = originalConstraints;

            positionLocked = false;
        }

        nextRepathTime = Time.time;
    }


    private void OnDisable()
    {
        retreating = false;
        StopMovement();

        ClearPath();

        // 攻击期间锁定位置
        // 避免后方敌人推动正在蓄力的敌人
        if (rb != null &&
            gameObject.activeInHierarchy &&
            enemyAttack != null &&
            enemyAttack.IsAttacking &&
            (selfHealth == null || !selfHealth.IsDead))
        {
            rb.constraints = originalConstraints |
                RigidbodyConstraints2D.FreezePositionX |
                RigidbodyConstraints2D.FreezePositionY;

            positionLocked = true;
        }
    }


    private void OnDestroy()
    {
        activeAgents.Remove(this);
    }


    private void OnDrawGizmosSelected()
    {
        // 黄色：索敌距离
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        // 红色：理想攻击距离
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            stoppingDistance
        );

        // 青色：寻路身体半径
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            agentRadius
        );

        if (!showPath || currentPath == null)
            return;

        // 绿色：当前的移动路线
        Gizmos.color = Color.green;

        Vector3 previous = transform.position;

        for (int i = pathIndex;
             i < currentPath.Count;
             i++)
        {
            Vector3 point = currentPath[i];

            Gizmos.DrawLine(previous, point);

            Gizmos.DrawSphere(point, 0.08f);

            previous = point;
        }

        // 蓝色：已经预约的攻击位置
        if (hasReservedPosition)
        {
            Gizmos.color = Color.blue;

            Gizmos.DrawWireSphere(
                reservedPosition,
                agentRadius
            );
        }
    }
}