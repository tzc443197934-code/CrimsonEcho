using System.Collections.Generic;
using UnityEngine;

// 控制敌人之间的间距，减少追击时的相互重叠
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyAI))]
[DefaultExecutionOrder(100)]
public class EnemySeparation : MonoBehaviour
{
    [Header("Separation Settings")]

    // 敌人希望与其他敌人保持的距离
    [SerializeField]
    private float separationRadius = 1.1f;

    // 主动避让强度
    [SerializeField]
    private float separationStrength = 1.2f;

    // 避让方向的最大偏转角度
    [SerializeField]
    private float maxSteeringAngle = 65f;

    // 保存当前所有启用的敌人间距组件
    private static readonly HashSet<EnemySeparation>
        activeEnemies =
            new HashSet<EnemySeparation>();

    private Rigidbody2D rb;
    private EnemyAI enemyAI;
    private Health selfHealth;


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyAI = GetComponent<EnemyAI>();
        selfHealth = GetComponent<Health>();
    }


    private void OnEnable()
    {
        activeEnemies.Add(this);
    }


    private void OnDisable()
    {
        activeEnemies.Remove(this);
    }


    private void FixedUpdate()
    {
        // 攻击前后摇期间不改变敌人位置
        if (!enemyAI.isActiveAndEnabled ||
            (selfHealth != null && selfHealth.IsDead))
        {
            return;
        }

        Vector2 originalVelocity =
            rb.linearVelocity;

        float originalSpeed =
            originalVelocity.magnitude;

        // 不主动推动已经停止移动的敌人
        if (originalSpeed < 0.01f)
            return;

        Vector2 separation = Vector2.zero;

        float radius =
            Mathf.Max(0.01f, separationRadius);

        foreach (EnemySeparation other
            in activeEnemies)
        {
            if (other == null || other == this)
                continue;

            if (other.selfHealth != null &&
                other.selfHealth.IsDead)
            {
                continue;
            }

            // 计算两个敌人之间的方向
            Vector2 difference =
                rb.position - other.rb.position;

            float distance = difference.magnitude;

            if (distance >= radius)
                continue;

            // 完全重叠时提供一个分离方向
            if (distance < 0.001f)
            {
                difference =
                    GetInstanceID() < other.GetInstanceID()
                    ? Vector2.right
                    : Vector2.left;
            }

            // 距离越近，避让意愿越强
            float weight =
                1f - distance / radius;

            separation +=
                difference.normalized * weight;
        }

        if (separation.sqrMagnitude < 0.0001f)
            return;

        Vector2 originalDirection =
            originalVelocity.normalized;

        Vector2 desiredDirection =
            originalDirection +
            separation * separationStrength;

        if (desiredDirection.sqrMagnitude < 0.0001f)
            return;

        // 限制避让角度，避免敌人突然反向跑动
        float steeringAngle = Vector2.SignedAngle(
            originalDirection,
            desiredDirection
        );

        steeringAngle = Mathf.Clamp(
            steeringAngle,
            -maxSteeringAngle,
            maxSteeringAngle
        );

        Vector2 finalDirection =
            (Vector2)(
                Quaternion.Euler(
                    0f,
                    0f,
                    steeringAngle
                ) * (Vector3)originalDirection
            );

        // 仅改变移动方向，不增加原始移动速度
        rb.linearVelocity =
            finalDirection * originalSpeed;
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            separationRadius
        );
    }
}