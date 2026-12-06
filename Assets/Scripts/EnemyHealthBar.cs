
using UnityEngine;

public class EnemyHealthBar : MonoBehaviour
{
    [Header("Health Bar References")]

    // 敌人的生命值组件
    [SerializeField] private Health enemyHealth;

    // 血条填充对象
    [SerializeField] private Transform healthFill;

    private Vector3 originalScale;
    private Vector3 originalPosition;

    private void Awake()
    {
        // 保存满血时的血条尺寸与位置
        if (healthFill != null)
        {
            originalScale = healthFill.localScale;
            originalPosition = healthFill.localPosition;
        }
    }

    private void OnEnable()
    {
        // 订阅敌人生命值变化事件
        if (enemyHealth != null)
        {
            enemyHealth.OnHealthChanged += UpdateHealthBar;
        }
    }

    private void Start()
    {
        // 初始化敌人血条
        if (enemyHealth != null)
        {
            UpdateHealthBar(
                enemyHealth.CurrentHealth,
                enemyHealth.MaxHealth
            );
        }
    }

    private void OnDisable()
    {
        // 取消事件订阅
        if (enemyHealth != null)
        {
            enemyHealth.OnHealthChanged -= UpdateHealthBar;
        }
    }

    private void UpdateHealthBar(
        float currentHealth,
        float maxHealth
    )
    {
        if (healthFill == null)
            return;

        // 计算剩余生命值比例
        float percentage = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        // 缩短血条宽度
        healthFill.localScale = new Vector3(
            originalScale.x * percentage,
            originalScale.y,
            originalScale.z
        );

        // 调整中心位置，让血条从右向左减少
        healthFill.localPosition = originalPosition +
            Vector3.left *
            (originalScale.x * (1f - percentage) / 2f);
    }
}
