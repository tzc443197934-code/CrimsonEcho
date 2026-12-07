using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class PlayerProgressionUI : MonoBehaviour
{
    [Header("Player Reference")]

    // 玩家经验与等级管理组件
    [SerializeField]
    private PlayerProgression playerProgression;

    [Header("Experience UI")]

    // 玩家当前等级
    [SerializeField]
    private TMP_Text levelText;

    // 经验条填充图片
    [SerializeField]
    private Image experienceFill;

    // 当前经验与升级需求文字
    [SerializeField]
    private TMP_Text experienceText;

    // 下一次残响获取提示
    [SerializeField]
    private TMP_Text nextEchoText;

    [Header("Level Up Announcement")]

    // 升级提示文字
    [SerializeField]
    private TMP_Text levelUpText;

    // 普通升级提示持续时间
    [SerializeField, Min(0.1f)]
    private float levelUpDuration = 1.5f;

    // 残响解锁提示持续时间
    [SerializeField, Min(0.1f)]
    private float echoUnlockDuration = 2.5f;

    // 提示消失所需时间
    [SerializeField, Min(0f)]
    private float fadeDuration = 0.4f;

    // 普通升级提示颜色
    [SerializeField]
    private Color levelUpColor =
        new Color(0.96f, 0.84f, 0.54f, 1f);

    // 残响解锁提示颜色
    [SerializeField]
    private Color echoUnlockColor =
        new Color(0.85f, 0.58f, 1f, 1f);

    private float announcementTimer;
    private Color announcementColor;

    // 记录当前是否正在展示残响提示
    private bool showingEchoAnnouncement;

    private bool initialized;

    private void Start()
    {
        // 如果没有手动绑定，则尝试自动获取
        if (playerProgression == null)
        {
            playerProgression =
                FindFirstObjectByType<PlayerProgression>();
        }

        if (playerProgression == null)
        {
            Debug.LogError(
                "PlayerProgressionUI: PlayerProgression not found."
            );

            enabled = false;
            return;
        }

        initialized = true;

        SubscribeEvents();

        // 初次进入场景时刷新UI
        RefreshUI();

        // 初始状态隐藏升级提示
        HideAnnouncement();
    }

    private void OnEnable()
    {
        // 组件重新启用时恢复事件监听
        if (!initialized)
            return;

        SubscribeEvents();
        RefreshUI();
        HideAnnouncement();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    // 注册经验与升级事件
    private void SubscribeEvents()
    {
        if (playerProgression == null)
            return;

        // 防止重复订阅
        UnsubscribeEvents();

        playerProgression.OnExperienceChanged +=
            HandleExperienceChanged;

        playerProgression.OnLevelUp +=
            HandleLevelUp;

        playerProgression.OnEchoRewardUnlocked +=
            HandleEchoUnlocked;
    }

    // 取消事件监听
    private void UnsubscribeEvents()
    {
        if (playerProgression == null)
            return;

        playerProgression.OnExperienceChanged -=
            HandleExperienceChanged;

        playerProgression.OnLevelUp -=
            HandleLevelUp;

        playerProgression.OnEchoRewardUnlocked -=
            HandleEchoUnlocked;
    }

    private void Update()
    {
        // 没有正在显示的升级提示
        if (announcementTimer <= 0f)
            return;

        // 使用非缩放时间，暂停战斗时提示仍可消失
        announcementTimer -= Time.unscaledDeltaTime;

        if (announcementTimer <= 0f)
        {
            HideAnnouncement();
            return;
        }

        // 提示即将消失时进行淡出处理
        if (fadeDuration > 0f
            && announcementTimer < fadeDuration
            && levelUpText != null)
        {
            Color color = announcementColor;

            color.a *= Mathf.Clamp01(
                announcementTimer / fadeDuration
            );

            levelUpText.color = color;
        }
    }

    // 经验变化时更新UI
    private void HandleExperienceChanged(
        float currentExperience,
        int requiredExperience
    )
    {
        RefreshUI();
    }

    // 玩家升级时进行提示
    private void HandleLevelUp(int newLevel)
    {
        if (showingEchoAnnouncement)
        {
            // 残响提示的优先级高于普通升级提示
            // 连续升级时，同时更新最终等级
            if (!ExperienceCalculator.IsEchoRewardLevel(newLevel)
                && levelUpText != null)
            {
                levelUpText.text =
                    $"ECHO UNLOCKED!\nLv.{newLevel}";
            }

            return;
        }

        ShowAnnouncement(
            $"LEVEL UP!  Lv.{newLevel}",
            levelUpColor,
            levelUpDuration,
            false
        );
    }

    // 玩家获得残响抽取资格时进行提示
    private void HandleEchoUnlocked(int rewardLevel)
    {
        ShowAnnouncement(
            $"ECHO UNLOCKED!\nLv.{rewardLevel}",
            echoUnlockColor,
            echoUnlockDuration,
            true
        );
    }

    // 刷新经验与等级显示
    private void RefreshUI()
    {
        if (playerProgression == null)
            return;

        int currentLevel =
            playerProgression.CurrentLevel;

        float currentExperience =
            playerProgression.CurrentExperience;

        // 直接根据当前等级计算经验需求
        int requiredExperience =
            ExperienceCalculator.GetRequiredExperience(
                currentLevel
            );

        bool isMaxLevel =
            playerProgression.IsMaxLevel;

        // 更新等级文字
        if (levelText != null)
        {
            levelText.text = $"Lv.{currentLevel}";
        }

        // 更新经验条
        if (experienceFill != null)
        {
            float progress = isMaxLevel
                ? 1f
                : requiredExperience > 0
                    ? currentExperience / requiredExperience
                    : 0f;

            experienceFill.fillAmount =
                Mathf.Clamp01(progress);
        }

        // 更新经验数字
        if (experienceText != null)
        {
            experienceText.text = isMaxLevel
                ? "MAX LEVEL"
                : $"EXP: {currentExperience:0.#} / " +
                  $"{requiredExperience}";
        }

        // 更新残响获取提示
        if (nextEchoText != null)
        {
            int pendingRewards =
                playerProgression.PendingEchoRewards;

            int nextRewardLevel =
                ExperienceCalculator
                    .GetNextEchoRewardLevel(currentLevel);

            string nextRewardMessage;

            if (nextRewardLevel < 0)
            {
                nextRewardMessage =
                    "All Echo milestones reached";
            }
            else
            {
                int levelsRemaining =
                    nextRewardLevel - currentLevel;

                nextRewardMessage =
                    $"Next Echo: Lv.{nextRewardLevel}" +
                    $" ({levelsRemaining} LV remaining)";
            }

            // 如果存在待处理奖励，则优先提醒玩家
            if (pendingRewards > 0)
            {
                nextEchoText.text =
                    $"Echo Rewards: {pendingRewards} pending";
            }
            else
            {
                nextEchoText.text =
                    nextRewardMessage;
            }
        }
    }

    // 显示升级或残响提示
    private void ShowAnnouncement(
        string message,
        Color color,
        float duration,
        bool isEcho
    )
    {
        if (levelUpText == null)
            return;

        announcementColor = color;
        announcementTimer = duration;

        showingEchoAnnouncement = isEcho;

        levelUpText.text = message;
        levelUpText.color = color;

        levelUpText.enabled = true;
    }

    // 隐藏当前提示
    private void HideAnnouncement()
    {
        announcementTimer = 0f;
        showingEchoAnnouncement = false;

        if (levelUpText != null)
        {
            levelUpText.enabled = false;
        }
    }
}