using UnityEngine;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerProgression))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerSaveManager : MonoBehaviour
{
    [Header("Save Settings")]

    // 进入游戏时自动读取存档
    [SerializeField]
    private bool autoLoad = true;

    // 成长数据变化时自动保存
    [SerializeField]
    private bool autoSave = true;

    // 是否显示存档调试信息
    [SerializeField]
    private bool showDebugLog = true;

    [Header("Class Definitions")]

    // 用于恢复存档中记录的基础职业
    [SerializeField]
    private ClassDefinition[] classDefinitions;

    private PlayerProgression playerProgression;
    private PlayerStats playerStats;

    private bool initialized;
    private bool isLoading;

    // 删除测试存档后暂停自动保存
    private bool saveSuspended;

    private void Awake()
    {
        playerProgression =
            GetComponent<PlayerProgression>();

        playerStats =
            GetComponent<PlayerStats>();
    }

    private void Start()
    {
        // 先读取存档，再开始自动保存
        // 避免初始一级数据覆盖已有存档
        if (autoLoad && SaveSystem.HasSave())
        {
            if (!LoadGame())
            {
                // 读取失败时保护原有存档
                saveSuspended = true;
            }
        }
        else if (!autoLoad && SaveSystem.HasSave())
        {
            // 调试模式不读取旧存档时
            // 也不自动覆盖旧存档
            saveSuspended = true;
        }

        initialized = true;

        playerProgression.OnExperienceChanged +=
            HandleProgressionChanged;
    }

    private void OnDestroy()
    {
        if (playerProgression != null)
        {
            playerProgression.OnExperienceChanged -=
                HandleProgressionChanged;
        }
    }

    // 经验或成长数据发生变化时保存
    private void HandleProgressionChanged(
        float currentExperience,
        int requiredExperience
    )
    {
        if (!initialized
            || !autoSave
            || isLoading
            || saveSuspended)
        {
            return;
        }

        SaveGame();
    }

    // 保存当前玩家数据
    public bool SaveGame()
    {
        if (isLoading || saveSuspended)
            return false;

        if (playerProgression == null
            || playerStats == null
            || !playerStats.IsInitialized)
        {
            return false;
        }

        PlayerSaveData data =
            playerProgression.CreateSaveData();

        bool success = SaveSystem.Save(data);

        if (success && showDebugLog)
        {
            Debug.Log(
                $"Game Saved! | " +
                $"Lv.{data.level} | " +
                $"EXP: {data.currentExperience:F1} | " +
                $"Pending Echoes: " +
                $"{data.pendingEchoRewardLevels.Count}"
            );
        }

        return success;
    }

    // 提交备战阶段的残响携带配置
    public bool CommitEchoLoadout(
        EchoProgressData newEchoData)
    {
        // 不允许在初始化前或读档期间修改存档
        if (!initialized
            || isLoading
            || saveSuspended
            || newEchoData == null
            || playerProgression == null
            || playerStats == null
            || !playerStats.IsInitialized)
        {
            return false;
        }

        // 存在未处理的残响奖励时，
        // 不允许进入备战配置提交
        if (playerProgression.PendingEchoRewards > 0)
        {
            return false;
        }

        EchoProgressData currentData =
            playerProgression.EchoData;

        // 创建当前玩家数据快照
        PlayerSaveData snapshot =
            playerProgression.CreateSaveData();

        // 只修改携带列表
        // 不修改收藏、抽取记录和其他成长数据
        currentData.equippedEchoIds =
            new System.Collections.Generic.List<string>(
                newEchoData.equippedEchoIds
            );

        snapshot.echoProgressData =
            currentData.Clone();

        // 先保存到磁盘
        // 如果保存失败，则不改变运行时数据
        if (!SaveSystem.Save(snapshot))
        {
            Debug.LogError(
                "Failed to save Echo loadout."
            );

            return false;
        }

        // 应用新配置时暂停重复自动保存
        isLoading = true;

        try
        {
            playerProgression.ApplySavedEchoData(
                snapshot
            );
        }
        finally
        {
            isLoading = false;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"Echo Loadout Saved | " +
                $"Equipped: " +
                $"{currentData.equippedEchoIds.Count}"
            );
        }

        return true;
    }

    // 读取并恢复玩家数据
    private bool LoadGame()
    {
        PlayerSaveData data =
            SaveSystem.Load();

        if (data == null)
        {
            Debug.LogWarning(
                "No valid save data found."
            );

            return false;
        }

        // 查找存档中对应的职业数据
        ClassDefinition targetClass =
            FindClassDefinition(data.characterClass);

        if (targetClass == null)
        {
            Debug.LogError(
                "Saved class definition not found."
            );

            return false;
        }

        isLoading = true;

        try
        {
            // 职业不同时才切换基础职业
            if (playerStats.Definition != targetClass)
            {
                playerStats.SetClass(targetClass);
            }

            // 恢复等级、经验和残响抽取资格
            playerProgression.RestoreProgression(data);

            if (showDebugLog)
            {
                Debug.Log(
                    $"Game Loaded! | " +
                    $"Lv.{data.level} | " +
                    $"EXP: " +
                    $"{data.currentExperience:F1}"
                );
            }

            return true;
        }
        finally
        {
            isLoading = false;
        }
    }

    // 根据职业类型找到对应的职业数据
    private ClassDefinition FindClassDefinition(
        CharacterClass characterClass
    )
    {
        if (playerStats.Definition != null
            && playerStats.CurrentClass == characterClass)
        {
            return playerStats.Definition;
        }

        if (classDefinitions != null)
        {
            foreach (ClassDefinition definition
                in classDefinitions)
            {
                if (definition != null
                    && definition.characterClass
                        == characterClass)
                {
                    return definition;
                }
            }
        }

        return null;
    }

    // 提交一次完整的残响数据变更
    // 先保存，成功后再更新运行时数据
    public bool CommitEchoTransaction(
        EchoProgressData newEchoData,
        int rewardLevel,
        bool consumeReward
    )
    {
        if (!initialized
            || isLoading
            || saveSuspended
            || newEchoData == null)
        {
            return false;
        }

        // 获取独立的玩家数据快照
        PlayerSaveData snapshot =
            playerProgression.CreateSaveData();

        // 必须存在本次奖励
        // 并且按照最早奖励等级依次处理
        if (snapshot.pendingEchoRewardLevels.Count == 0
            || snapshot.pendingEchoRewardLevels[0]
                != rewardLevel)
        {
            return false;
        }

        snapshot.echoProgressData =
            newEchoData.Clone();

        // 完成领取时消耗对应资格
        if (consumeReward)
        {
            snapshot.pendingEchoRewardLevels.RemoveAt(0);
        }

        // 写入失败时不改变运行中的玩家数据
        if (!SaveSystem.Save(snapshot))
        {
            Debug.LogError(
                "Echo transaction save failed."
            );

            return false;
        }

        // 避免刷新UI时再次触发自动存档
        isLoading = true;

        try
        {
            playerProgression.ApplySavedEchoData(
                snapshot
            );
        }
        finally
        {
            isLoading = false;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"Echo transaction saved | " +
                $"Reward Lv.{rewardLevel} | " +
                $"Consumed: {consumeReward}"
            );
        }

        return true;
    }

    // 游戏退出时进行最后一次保存
    private void OnApplicationQuit()
    {
        if (initialized && autoSave)
        {
            SaveGame();
        }
    }

    // 以下为开发阶段测试功能

    [ContextMenu("Debug/Save Game")]
    private void DebugSaveGame()
    {
        if (Application.isPlaying)
            SaveGame();
    }

    [ContextMenu("Debug/Print Save Path")]
    private void DebugPrintSavePath()
    {
        Debug.Log(
            $"Save Path: {SaveSystem.SavePath}"
        );
    }

    [ContextMenu("Debug/Delete Development Save")]
    private void DebugDeleteSave()
    {
        // 防止退出Play Mode时重新生成旧存档
        saveSuspended = true;

        SaveSystem.DeleteSave();
    }
}