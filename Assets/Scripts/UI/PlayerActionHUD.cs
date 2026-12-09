using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 管理战斗中的角色操作状态显示
// 只读取玩家状态，不修改实际战斗逻辑
[DisallowMultipleComponent]
public class PlayerActionHUD : MonoBehaviour
{
    [Header("Player References")]

    [SerializeField]
    private PlayerMovement playerMovement;

    [SerializeField]
    private Health playerHealth;

    [Header("Dash UI")]

    [SerializeField]
    private Image dashCooldownFill;

    [SerializeField]
    private TMP_Text dashStateText;

    [Header("UI Colors")]

    [SerializeField]
    private Color readyColor =
        new Color32(214, 195, 161, 255);

    [SerializeField]
    private Color cooldownColor =
        new Color32(164, 138, 105, 255);

    [SerializeField]
    private Color unavailableColor =
        new Color32(115, 110, 105, 255);

    private float observedCooldown;

    private void LateUpdate()
    {
        RefreshDashUI();
    }

    private void RefreshDashUI()
    {
        if (playerMovement == null ||
            dashStateText == null)
        {
            return;
        }

        // 玩家死亡后不再显示冲刺可用
        if ((playerHealth != null &&
            playerHealth.IsDead) ||
            !playerMovement.isActiveAndEnabled)
        {
            SetDashState(
                "UNAVAILABLE",
                unavailableColor,
                0f
            );

            return;
        }

        // 读取真实冷却时间
        float remaining = Mathf.Max(
            0f,
            playerMovement.DashCooldownRemaining
        );

        // 记录本次观察到的冷却长度
        observedCooldown = Mathf.Max(
            observedCooldown,
            remaining
        );

        float progress = observedCooldown > 0f
            ? 1f - remaining / observedCooldown
            : 1f;

        // 正在冲刺
        if (playerMovement.IsDashing)
        {
            SetDashState(
                "DASHING",
                readyColor,
                progress
            );

            return;
        }

        // 冲刺正在等待物理更新
        if (playerMovement.IsDashRequested)
        {
            SetDashState(
                "DASHING",
                readyColor,
                progress
            );

            return;
        }

        // 冲刺尚未冷却完成
        if (remaining > 0f)
        {
            SetDashState(
                $"{remaining:0.0}s",
                cooldownColor,
                progress
            );

            return;
        }

        observedCooldown = 0f;

        // 冷却结束，但可能受到攻击动作限制
        if (!playerMovement.CanDash)
        {
            SetDashState(
                "WAIT",
                unavailableColor,
                1f
            );

            return;
        }

        // 冲刺已经可以使用
        SetDashState(
            "READY",
            readyColor,
            1f
        );
    }

    private void SetDashState(
        string message,
        Color color,
        float fill
    )
    {
        dashStateText.text = message;
        dashStateText.color = color;

        if (dashCooldownFill != null)
        {
            dashCooldownFill.fillAmount =
                Mathf.Clamp01(fill);

            dashCooldownFill.color = color;
        }
    }
}