using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public class PlayerProgression : MonoBehaviour
{
    [Header("Experience Settings")]

    // 当前等级已经获得的经验
    [SerializeField]
    private float currentExperience = 0f;

    [Header("Runtime Information")]

    [Header("Campaign Progression")]
    [SerializeField]
    private CampaignProgressData campaignProgressData =
    new CampaignProgressData();

    // 对外提供关卡进度副本
    public CampaignProgressData CampaignData =>
        campaignProgressData.Clone();

    // 当前升级所需经验
    [SerializeField]
    private int requiredExperience;

    // 尚未使用的残响抽取资格
    // 保存具体奖励等级，而非仅保存数量
    [SerializeField]
    private List<int> pendingEchoRewardLevels =
        new List<int>();

    [Header("Echo Progression")]

    [SerializeField]
    private EchoProgressData echoProgressData =
    new EchoProgressData();

    // 返回残响数据的副本，避免外部直接修改
    public EchoProgressData EchoData =>
        echoProgressData.Clone();

    private PlayerStats playerStats;

    // 当前等级直接读取统一属性系统
    public int CurrentLevel => playerStats.Level;

    public float CurrentExperience => currentExperience;

    public int RequiredExperience => requiredExperience;

    public bool IsMaxLevel =>
        CurrentLevel >= ExperienceCalculator.MaxLevel;

    // 当前待处理的残响奖励数量
    public int PendingEchoRewards =>
        pendingEchoRewardLevels.Count;

    // 对外提供只读的残响奖励等级列表
    public IReadOnlyList<int> PendingEchoRewardLevels =>
        pendingEchoRewardLevels.AsReadOnly();

    // 返回0~1之间的经验条进度
    public float ExperienceProgress =>
        IsMaxLevel
        ? 1f
        : requiredExperience > 0
            ? currentExperience / requiredExperience
            : 0f;

    // 经验变化事件，供经验条UI使用
    public event Action<float, int> OnExperienceChanged;

    // 升级事件，供音效、特效和UI使用
    public event Action<int> OnLevelUp;

    // 获得残响抽取资格时触发
    public event Action<int> OnEchoRewardUnlocked;

    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
    }

    private void Start()
    {
        RefreshExperienceRequirement();

        if (IsMaxLevel)
        {
            currentExperience = 0f;
        }

        NotifyExperienceChanged();
    }

    // 向玩家提供经验值
    public void AddExperience(float amount)
    {
        // 拒绝无效经验及满级后的经验
        if (amount <= 0f
            || float.IsNaN(amount)
            || float.IsInfinity(amount)
            || IsMaxLevel)
        {
            return;
        }

        currentExperience += amount;

        RefreshExperienceRequirement();

        // 允许一次获得大量经验后连续升级
        while (!IsMaxLevel
            && currentExperience >= requiredExperience)
        {
            currentExperience -= requiredExperience;

            ProcessLevelUp();
        }

        // 满级之后清除剩余经验
        if (IsMaxLevel)
        {
            currentExperience = 0f;
            requiredExperience = 0;
        }

        NotifyExperienceChanged();

        Debug.Log(
            $"Player Level: {CurrentLevel} | " +
            $"EXP: {currentExperience:F1}/" +
            $"{requiredExperience}"
        );
    }

    // 处理一次升级
    private void ProcessLevelUp()
    {
        // 由PlayerStats负责更新等级和基础属性
        playerStats.LevelUp();

        // 计算下一级经验需求
        RefreshExperienceRequirement();

        int newLevel = CurrentLevel;

        Debug.Log($"Level Up! Current Level: {newLevel}");

        // 检查是否达到残响获取等级
        if (ExperienceCalculator.IsEchoRewardLevel(newLevel))
        {
            pendingEchoRewardLevels.Add(newLevel);

            OnEchoRewardUnlocked?.Invoke(newLevel);

            Debug.Log(
                $"Echo Reward Unlocked at Level {newLevel}!"
            );
        }

        // 通知其他系统玩家已经升级
        OnLevelUp?.Invoke(newLevel);
    }

    // 更新当前等级所需经验
    private void RefreshExperienceRequirement()
    {
        requiredExperience =
            ExperienceCalculator.GetRequiredExperience(
                CurrentLevel
            );
    }

    // 通知经验值变化
    private void NotifyExperienceChanged()
    {
        OnExperienceChanged?.Invoke(
            currentExperience,
            requiredExperience
        );
    }

    // 消耗最早的一次残响抽取资格
    public bool TryConsumeEchoReward(out int rewardLevel)
    {
        rewardLevel = -1;

        if (pendingEchoRewardLevels.Count == 0)
            return false;

        rewardLevel = pendingEchoRewardLevels[0];

        pendingEchoRewardLevels.RemoveAt(0);

        // 更新UI并通知自动存档系统
        NotifyExperienceChanged();

        return true;
    }

    // 生成当前玩家的成长数据快照
    // 创建完整的玩家成长数据快照
    public PlayerSaveData CreateSaveData()
    {
        return new PlayerSaveData
        {
            saveVersion = SaveSystem.CurrentSaveVersion,

            campaignProgressData = campaignProgressData.Clone(),

            characterClass = playerStats.CurrentClass,

            level = CurrentLevel,

            currentExperience = currentExperience,

            pendingEchoRewardLevels =
                new List<int>(pendingEchoRewardLevels),

            echoProgressData =
                echoProgressData.Clone()
        };
    }

    // 在保存成功后更新关卡通关记录
    public bool TryCommitStageClear(string stageId)
    {
        if (string.IsNullOrEmpty(stageId))
            return false;

        // 已经记录过，不重复写入
        if (campaignProgressData.IsCleared(stageId))
            return true;

        // 创建新的关卡进度副本
        CampaignProgressData updatedProgress =
            campaignProgressData.Clone();

        updatedProgress.MarkCleared(stageId);

        // 生成包含等级、经验和残响的完整存档
        PlayerSaveData saveData = CreateSaveData();

        saveData.campaignProgressData =
            updatedProgress.Clone();

        // 只有存档成功才确认新的通关进度
        if (!SaveSystem.Save(saveData))
        {
            Debug.LogError("Failed to save stage progress.");
            return false;
        }

        campaignProgressData = updatedProgress;

        Debug.Log($"Stage Cleared: {stageId}");

        return true;
    }

    // 根据存档恢复玩家成长数据
    public void RestoreProgression(
        PlayerSaveData data
    )
    {
        if (data == null)
            return;

        // 恢复关卡进度，兼容旧版本存档
        campaignProgressData =
            data.campaignProgressData != null
                ? data.campaignProgressData.Clone()
                : new CampaignProgressData();

        if (playerStats == null)
        {
            playerStats =
                GetComponent<PlayerStats>();
        }

        // 直接设置存档等级并重新计算属性
        playerStats.SetLevel(data.level);

        // 恢复当前经验
        RefreshExperienceRequirement();

        if (IsMaxLevel)
        {
            currentExperience = 0f;
        }
        else
        {
            currentExperience = Mathf.Clamp(
                data.currentExperience,
                0f,
                requiredExperience
            );
        }

        // 恢复尚未使用的残响抽取资格
        pendingEchoRewardLevels.Clear();

        if (data.pendingEchoRewardLevels != null)
        {
            pendingEchoRewardLevels.AddRange(
                data.pendingEchoRewardLevels
            );
        }
        // 兼容尚未包含残响数据的旧存档
        echoProgressData =
            data.echoProgressData != null
            ? data.echoProgressData.Clone()
            : new EchoProgressData();
        // 通知经验条UI刷新
        NotifyExperienceChanged();
    }
    // 以下为开发阶段使用的测试功能

    // 应用已经成功写入存档的残响数据
    public void ApplySavedEchoData(
        PlayerSaveData data
    )
    {
        if (data == null
            || data.echoProgressData == null)
        {
            return;
        }

        // 恢复残响收藏与抽取历史
        echoProgressData =
            data.echoProgressData.Clone();

        // 同步剩余残响抽取资格
        pendingEchoRewardLevels.Clear();

        pendingEchoRewardLevels.AddRange(
            data.pendingEchoRewardLevels
        );

        // 通知UI刷新
        NotifyExperienceChanged();
    }

    [ContextMenu("Debug/Add 100 EXP")]
    private void DebugAdd100Experience()
    {
        if (Application.isPlaying)
            AddExperience(100f);
    }

    [ContextMenu("Debug/Add 200 EXP")]
    private void DebugAdd200Experience()
    {
        if (Application.isPlaying)
            AddExperience(200f);
    }

    [ContextMenu("Debug/Add 1000 EXP")]
    private void DebugAdd1000Experience()
    {
        if (Application.isPlaying)
            AddExperience(1000f);
    }

    [ContextMenu("Debug/Add 10000 EXP")]
    private void DebugAdd10000Experience()
    {
        if (Application.isPlaying)
            AddExperience(10000f);
    }

    [ContextMenu("Debug/Test Max Level")]
    private void DebugTestMaxLevel()
    {
        if (Application.isPlaying)
            AddExperience(1000000f);
    }
}