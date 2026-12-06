
using UnityEngine;

[RequireComponent(typeof(EnemyAI))]
[RequireComponent(typeof(Health))]
public class EnemyAttack : MonoBehaviour
{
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

    private void Awake()
    {
        // 获取敌人的相关组件
        enemyAI = GetComponent<EnemyAI>();
        selfHealth = GetComponent<Health>();

        // 初始状态隐藏攻击预警
        if (attackWarning != null)
            attackWarning.Hide();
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

            // 战斗结束时隐藏攻击预警
            if (attackWarning != null)
                attackWarning.Hide();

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
        // 判断玩家是否进入攻击范围
        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance <= attackRange)
            BeginAttack();
    }

    private void BeginAttack()
    {
        // 锁定攻击开始时玩家所在的方向
        Vector2 direction =
            (Vector2)(player.position - transform.position);

        if (direction.sqrMagnitude > 0.0001f)
            attackDirection = direction.normalized;

        // 进入攻击前摇并停止移动
        state = AttackState.Windup;
        stateTimer = windupDuration;

        enemyAI.enabled = false;

        // 显示攻击预警
        if (attackWarning != null)
            attackWarning.Show(
            attackDirection,
            attackRange,
            attackAngle
);
    }

    private void UpdateWindup()
    {
        // 更新攻击前摇计时
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            // 攻击发生时关闭预警
            if (attackWarning != null)
                attackWarning.Hide();

            PerformAttack();

            // 进入攻击后摇
            state = AttackState.Recovery;
            stateTimer = recoveryDuration;
        }
    }
    private void PerformAttack()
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

        // 同时满足攻击距离与角度才造成伤害
        playerHealth.TakeDamage(attackDamage);
    }

    private void UpdateRecovery()
    {
        // 更新攻击后摇计时
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            // 后摇结束，重新允许追踪玩家
            state = AttackState.Ready;
            enemyAI.enabled = true;
        }
    }

    private void OnGUI()
    {
        // 暂时使用下方独立指示器显示攻击预警
        // 不在这里绘制正式游戏界面
    }

    private void OnDisable()
    {
        // 清除攻击状态与预警
        state = AttackState.Ready;
        stateTimer = 0f;

        if (attackWarning != null)
            attackWarning.Hide();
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
