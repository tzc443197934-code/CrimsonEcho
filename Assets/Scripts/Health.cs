
using UnityEngine;
using System;
using System.Collections;

public class Health : MonoBehaviour
{
    [Header("Health Settings")]

    // 最大生命值与基础防御力
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float defense = 0f;

    [Header("Death Settings")]

    // 死亡时是否移除游戏对象
    [SerializeField] private bool destroyOnDeath = true;

    [Header("Hit Visual")]

    // 受击闪白颜色与持续时间
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private float flashDuration = 0.2f;

    // 实际负责角色外观及受击反馈的渲染器
    [SerializeField]
    private SpriteRenderer spriteRenderer;
    private PlayerMovement playerMovement;
    // 玩家属性组件，普通敌人不需要此组件
    private PlayerStats playerStats;

    // 通用直接伤害减免
    private float damageReduction;

    // 每秒恢复最大生命值的比例
    private float healthRegeneration;

    private Color originalColor;
    private Coroutine flashCoroutine;

    // 对外提供当前生命值及相关属性
    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public float Defense => defense;
    public bool IsDead { get; private set; }

    // 生命值比例，用于后续血条UI
    public float HealthPercentage =>
        maxHealth > 0f ? CurrentHealth / maxHealth : 0f;

    // 生命值变化事件
    public event Action<float, float> OnHealthChanged;

    // 受到伤害事件
    public event Action<float> OnDamaged;

    // 死亡事件，为经验值系统预留接口
    public event Action OnDeath;

    private void Awake()
    {
        // 初始化生命值
        CurrentHealth = maxHealth;

        // 获取角色组件
        // 优先使用Inspector绑定的外观组件
        // 未绑定时兼容之前的角色及敌人
        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }
        playerMovement = GetComponent<PlayerMovement>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }
    private void Start()
    {
        playerStats = GetComponent<PlayerStats>();

        // 敌人没有PlayerStats，继续使用原有生命设置
        if (playerStats == null ||
            !playerStats.IsInitialized)
        {
            return;
        }

        // 初次进入战斗时同步玩家属性
        ApplyPlayerStats(true);

        // 监听未来的升级、残响和转职变化
        playerStats.OnStatsChanged += HandleStatsChanged;
    }

    private void Update()
    {
        // 死亡角色不能自然恢复生命
        if (IsDead || healthRegeneration <= 0f)
            return;

        if (CurrentHealth >= maxHealth)
            return;

        // 自然回血按时间计算
        float healAmount =
            maxHealth * healthRegeneration * Time.deltaTime;

        Heal(healAmount);
    }

    private void HandleStatsChanged()
    {
        ApplyPlayerStats(false);
    }

    // 将PlayerStats中的属性同步到生命系统
    private void ApplyPlayerStats(bool initialize)
    {
        if (playerStats == null ||
            !playerStats.IsInitialized)
        {
            return;
        }

        StatValues stats = playerStats.FinalStats;

        float oldMaxHealth = maxHealth;

        maxHealth = stats.maxHealth;
        defense = stats.defense;
        damageReduction = stats.damageReduction;
        healthRegeneration = stats.healthRegeneration;

        if (IsDead)
        {
            CurrentHealth = 0f;
        }
        else if (initialize)
        {
            // 初次进入战斗时拥有完整生命值
            CurrentHealth = maxHealth;
        }
        else if (maxHealth > oldMaxHealth)
        {
            // 上限提升时增加对应的生命值差额
            CurrentHealth = Mathf.Min(
                maxHealth,
                CurrentHealth + maxHealth - oldMaxHealth
            );
        }
        else
        {
            // 上限下降时不直接扣除相同的生命值差额
            // 仅保证当前生命值不会超过新的上限
            CurrentHealth = Mathf.Min(
                CurrentHealth,
                maxHealth
            );
        }

        // 更新血条，但不触发受伤事件
        OnHealthChanged?.Invoke(
            CurrentHealth,
            maxHealth
        );
    }

    private void OnDestroy()
    {
        // 移除事件监听
        if (playerStats != null)
        {
            playerStats.OnStatsChanged -=
                HandleStatsChanged;
        }
    }
    public void TakeDamage(float damage)
    {
        // 已死亡或无效伤害不再处理
        if (IsDead || damage <= 0f)
            return;

        // 玩家冲刺期间免疫伤害
        if (playerMovement != null &&
            playerMovement.IsInvincible)
        {
            return;
        }

        // 首先计算防御力减伤
        float defenseMultiplier =
            100f / (100f + Mathf.Max(0f, defense));

        // 通用直接减伤属于独立乘区
        float reductionMultiplier =
            1f - Mathf.Clamp(damageReduction, 0f, 0.25f);

        // 计算最终受到的伤害
        float finalDamage =
            damage
            * defenseMultiplier
            * reductionMultiplier;

        // 扣除生命值，避免生命值低于0
        float previousHealth = CurrentHealth;

        CurrentHealth = Mathf.Max(
            0f,
            CurrentHealth - finalDamage
        );

        float actualDamage = previousHealth - CurrentHealth;

        // 输出伤害及剩余生命值
        Debug.Log(
            $"{gameObject.name} took {actualDamage:F1} damage. " +
            $"HP: {CurrentHealth:F1}/{maxHealth}"
        );

        // 通知其他系统生命值发生变化
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke(actualDamage);

        // 检查是否死亡
        if (CurrentHealth <= 0f)
        {
            Die();
            return;
        }

        // 播放受击闪白反馈
        if (spriteRenderer != null)
        {
            if (flashCoroutine != null)
                StopCoroutine(flashCoroutine);

            flashCoroutine = StartCoroutine(HitFlash());
        }
    }

    public void Heal(float amount)
    {
        // 已死亡角色不能通过普通治疗复活
        if (IsDead || amount <= 0f)
            return;

        // 恢复生命值，但不超过最大生命值
        CurrentHealth = Mathf.Min(
            maxHealth,
            CurrentHealth + amount
        );

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void IncreaseMaxHealth(float amount)
    {
        // 为后续升级和残响强化预留接口
        if (IsDead || amount <= 0f)
            return;

        maxHealth += amount;
        CurrentHealth += amount;

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private IEnumerator HitFlash()
    {
        // 短暂显示受击颜色
        spriteRenderer.color = hitColor;

        yield return new WaitForSeconds(flashDuration);

        // 冲刺时保留冲刺视觉状态
        if (playerMovement == null ||
            !playerMovement.IsDashing)
        {
            spriteRenderer.color = originalColor;
        }

        flashCoroutine = null;
    }

    private void Die()
    {
        // 防止重复触发死亡
        if (IsDead)
            return;

        IsDead = true;

        Debug.Log(gameObject.name + " died.");

        // 通知经验值、关卡等其他系统
        OnDeath?.Invoke();

        // 敌人死亡后移除对象
        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
        else
        {
            // 保留玩家对象，停止移动及攻击
            PlayerMovement movement =
                GetComponent<PlayerMovement>();

            PlayerCombat combat =
                GetComponent<PlayerCombat>();

            PlayerAim aim =
                GetComponent<PlayerAim>();

            if (movement != null)
                movement.enabled = false;

            if (combat != null)
                combat.enabled = false;

            if (aim != null)
                aim.enabled = false;

            // 死亡角色使用灰色显示
            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
                flashCoroutine = null;
            }

            if (spriteRenderer != null)
                spriteRenderer.color = Color.gray;
        }
    }
}
