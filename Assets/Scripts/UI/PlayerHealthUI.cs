
using UnityEngine;
using TMPro;

public class PlayerHealthUI : MonoBehaviour
{
    [Header("UI References")]

    // 玩家生命值组件
    [SerializeField] private Health playerHealth;

    // 血条填充区域
    [SerializeField] private RectTransform healthFill;

    // 显示生命值的文字
    [SerializeField] private TMP_Text healthText;

    private void OnEnable()
    {
        // 订阅生命值变化事件
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += UpdateHealthUI;
        }
    }

    private void Start()
    {
        // 游戏开始时初始化血条
        if (playerHealth != null)
        {
            UpdateHealthUI(
                playerHealth.CurrentHealth,
                playerHealth.MaxHealth
            );
        }
    }

    private void OnDisable()
    {
        // 取消事件订阅
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= UpdateHealthUI;
        }
    }

    private void UpdateHealthUI(
        float currentHealth,
        float maxHealth
    )
    {
        // 计算剩余生命值比例
        float percentage = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        // 根据生命值比例调整血条宽度
        if (healthFill != null)
        {
            healthFill.anchorMin = Vector2.zero;
            healthFill.anchorMax =
                new Vector2(percentage, 1f);

            healthFill.offsetMin = Vector2.zero;
            healthFill.offsetMax = Vector2.zero;
        }

        // 更新生命值数字
        if (healthText != null)
        {
            healthText.text =
                $"{currentHealth:0.#} / {maxHealth:0.#}";
        }
    }
}
