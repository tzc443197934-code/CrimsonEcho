using UnityEngine;

// 通用战斗投射物
// 可供敌人、玩家远程攻击及未来技能复用
public class CombatProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]

    // 投射物的碰撞检测半径
    [SerializeField, Min(0.01f)]
    private float hitRadius = 0.08f;

    // 可以阻挡投射物的地图障碍物
    [SerializeField]
    private LayerMask obstacleLayer;

    private Transform owner;

    // 投射物飞行方向
    private Vector2 direction;

    private float damage;
    private float speed;
    private float remainingDistance;

    // 当前投射物的有效攻击目标
    private LayerMask targetLayer;

    private bool initialized;


    // 初始化投射物
    public void Initialize(
        Transform projectileOwner,
        Vector2 projectileDirection,
        float projectileDamage,
        float projectileSpeed,
        float maxDistance,
        LayerMask validTargetLayer
    )
    {
        owner = projectileOwner;

        direction =
            projectileDirection.normalized;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        damage = Mathf.Max(0f, projectileDamage);

        speed = Mathf.Max(
            0.01f,
            projectileSpeed
        );

        remainingDistance = Mathf.Max(
            0.01f,
            maxDistance
        );

        targetLayer = validTargetLayer;

        // 让投射物外观朝向飞行方向
        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            angle
        );

        initialized = true;
    }


    private void FixedUpdate()
    {
        if (!initialized ||
            Time.timeScale <= 0f)
        {
            return;
        }

        // 计算本次物理更新的移动距离
        float stepDistance = Mathf.Min(
            speed * Time.fixedDeltaTime,
            remainingDistance
        );

        Vector2 origin = transform.position;

        // 同时检测地图障碍物和有效攻击目标
        int collisionMask =
            obstacleLayer.value |
            targetLayer.value;

        // 沿飞行路径连续检测碰撞
        // 避免高速箭矢直接穿过角色或墙壁
        RaycastHit2D[] hits =
            Physics2D.CircleCastAll(
                origin,
                hitRadius,
                direction,
                stepDistance,
                collisionMask
            );

        Collider2D closestCollider = null;

        float closestDistance =
            float.PositiveInfinity;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null ||
                hit.collider.isTrigger)
            {
                continue;
            }

            // 忽略发射者自身的所有碰撞体
            if (owner != null &&
                hit.collider.transform.IsChildOf(owner))
            {
                continue;
            }

            GameObject hitObject =
                hit.collider.gameObject;

            bool isObstacle =
                (obstacleLayer.value &
                (1 << hitObject.layer)) != 0;

            Health targetHealth =
                hit.collider.GetComponentInParent<Health>();

            // 忽略不是障碍物且没有生命值的对象
            if (!isObstacle &&
                (targetHealth == null ||
                targetHealth.IsDead))
            {
                continue;
            }

            // 找到飞行路径上最近的有效碰撞
            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestCollider = hit.collider;
            }
        }

        // 命中障碍物或角色
        if (closestCollider != null)
        {
            transform.position =
                origin +
                direction * closestDistance;

            HandleHit(closestCollider);

            Destroy(gameObject);
            initialized = false;

            return;
        }

        // 没有发生碰撞，继续移动
        transform.position =
            origin + direction * stepDistance;

        remainingDistance -= stepDistance;

        // 超出最大飞行距离后销毁
        if (remainingDistance <= 0f)
        {
            initialized = false;
            Destroy(gameObject);
        }
    }


    private void HandleHit(Collider2D hit)
    {
        // 墙壁优先阻挡投射物
        bool isObstacle =
            (obstacleLayer.value &
            (1 << hit.gameObject.layer)) != 0;

        if (isObstacle)
            return;

        Health targetHealth =
            hit.GetComponentInParent<Health>();

        // 使用已有的通用伤害计算系统
        if (targetHealth != null &&
            !targetHealth.IsDead)
        {
            targetHealth.TakeDamage(damage);
        }
    }
}