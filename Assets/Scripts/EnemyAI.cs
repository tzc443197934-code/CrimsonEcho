
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    [Header("Movement Settings")]

    // 敌人移动速度
    [SerializeField] private float moveSpeed = 2.8f;

    // 敌人的索敌距离
    [SerializeField] private float detectionRange = 12f;

    // 敌人与玩家之间的停止距离
    [SerializeField] private float stoppingDistance = 0.95f;

    private Rigidbody2D rb;
    private Transform player;

    // 对外提供敌人的追踪状态
    public bool IsChasing { get; private set; }

    private void Awake()
    {
        // 获取敌人的二维刚体组件
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        FindPlayer();
    }

    private void FindPlayer()
    {
        // 通过 Player 标签寻找玩家对象
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    private void FixedUpdate()
    {
        // 玩家不存在时停止移动
        if (player == null)
        {
            IsChasing = false;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 计算敌人指向玩家的方向
        Vector2 direction =
            (Vector2)player.position - rb.position;

        // 计算敌人与玩家之间的距离
        float distance = direction.magnitude;

        // 玩家不在索敌范围内
        if (distance > detectionRange)
        {
            IsChasing = false;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 已经进入停止距离，不再继续靠近
        if (distance <= stoppingDistance)
        {
            IsChasing = false;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 沿玩家方向进行追踪
        IsChasing = true;

        // 接近玩家时减少最后一步的移动速度
        float speed = Mathf.Min(
            moveSpeed,
            (distance - stoppingDistance)
            / Time.fixedDeltaTime
        );

        rb.linearVelocity =
            direction.normalized * speed;
    }

    private void OnDisable()
    {
        // 敌人被禁用时停止移动
        IsChasing = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void OnDrawGizmosSelected()
    {
        // 黄色圆圈表示索敌范围
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        // 红色圆圈表示停止追踪距离
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            stoppingDistance
        );
    }
}
