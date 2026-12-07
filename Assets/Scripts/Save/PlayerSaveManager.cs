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