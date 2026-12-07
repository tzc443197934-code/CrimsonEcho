using System.Collections.Generic;
using UnityEngine;

// 将当前携带的残响转换为角色属性修正
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerProgression))]
public class EchoStatApplier : MonoBehaviour
{
    // 统一标记所有残响属性的来源
    private const string EchoModifierSource =
        "echo:loadout";


    [Header("References")]

    [SerializeField]
    private EchoDatabase database;


    [Header("Debug Settings")]

    [SerializeField]
    private bool showDebugLog = true;


    [Header("Runtime Information")]

    // 当前已经生效的残响
    [SerializeField]
    private List<string> appliedEchoIds =
        new List<string>();

    // 当前残响提供的属性修正数量
    [SerializeField]
    private int appliedModifierCount;

    // 当前残响的属性修正详情
    [SerializeField]
    private List<StatModifier> activeEchoModifiers =
        new List<StatModifier>();


    private PlayerStats playerStats;

    private PlayerProgression progression;

    private bool hasApplied;

    private CharacterClass lastAppliedClass;


    private void Awake()
    {
        // 获取玩家已有的属性与成长组件
        playerStats =
            GetComponent<PlayerStats>();

        progression =
            GetComponent<PlayerProgression>();
    }


    private void Start()
    {
        if (database == null)
        {
            Debug.LogError(
                "EchoStatApplier: Echo Database is missing.",
                this
            );

            enabled = false;
            return;
        }

        // 监听经验、等级和残响存档数据变化
        progression.OnExperienceChanged +=
            HandleProgressionChanged;

        // 游戏启动及读档后应用残响属性
        RefreshEchoStats(true);
    }


    private void OnDestroy()
    {
        // 解除事件监听，防止重复订阅
        if (progression != null)
        {
            progression.OnExperienceChanged -=
                HandleProgressionChanged;
        }
    }


    // 玩家成长数据发生变化时进行检查
    private void HandleProgressionChanged(
        float currentExperience,
        int requiredExperience)
    {
        RefreshEchoStats();
    }


    // 刷新所有已携带残响的属性
    public void RefreshEchoStats(
        bool forceRefresh = false)
    {
        if (database == null
            || playerStats == null
            || progression == null
            || !playerStats.IsInitialized)
        {
            return;
        }

        // 获取当前残响数据的独立副本
        EchoProgressData data =
            progression.EchoData;

        if (data == null
            || data.equippedEchoIds == null)
        {
            return;
        }

        // 如果携带状态没有改变，则不重复计算
        // 普通升级的属性计算已经由 PlayerStats 完成
        if (!forceRefresh
            && hasApplied
            && lastAppliedClass ==
                playerStats.CurrentClass
            && IsSameLoadout(
                data.equippedEchoIds))
        {
            return;
        }

        // 创建新的属性修正列表
        List<StatModifier> newModifiers =
            new List<StatModifier>();

        List<string> validEchoIds =
            new List<string>();

        HashSet<string> processedIds =
            new HashSet<string>();


        // 遍历当前携带的所有残响
        foreach (string echoId
            in data.equippedEchoIds)
        {
            // 防止重复残响产生多次属性加成
            if (string.IsNullOrEmpty(echoId)
                || !processedIds.Add(echoId))
            {
                continue;
            }

            // 未收藏的残响不允许生效
            if (!data.OwnsEcho(echoId))
            {
                Debug.LogWarning(
                    $"Echo is not owned: {echoId}"
                );

                continue;
            }

            // 从数据库获取对应残响
            EchoDefinition echo =
                database.GetEchoById(echoId);

            if (echo == null)
            {
                Debug.LogWarning(
                    $"Echo not found: {echoId}"
                );

                continue;
            }

            // 检查职业限制
            if (!echo.IsAvailableForClass(
                playerStats.CurrentClass))
            {
                Debug.LogWarning(
                    $"Echo class mismatch: {echoId}"
                );

                continue;
            }

            // 未实现完整效果的残响不参与正式结算
            if (!echo.IsEffectReady)
            {
                continue;
            }

            // 将残响定义转换为属性修正
            var echoModifiers =
                echo.CreateStatModifiers();

            if (echoModifiers != null)
            {
                foreach (StatModifier modifier
                    in echoModifiers)
                {
                    if (modifier == null)
                    {
                        continue;
                    }

                    // 使用统一来源，便于整体替换
                    newModifiers.Add(
                        new StatModifier(
                            modifier.statType,
                            modifier.modifierType,
                            modifier.value,
                            EchoModifierSource
                        )
                    );
                }
            }

            validEchoIds.Add(echoId);
        }


        // 更新调试信息与缓存
        appliedEchoIds =
            new List<string>(
                data.equippedEchoIds
            );

        activeEchoModifiers =
            new List<StatModifier>(
                newModifiers
            );

        appliedModifierCount =
            newModifiers.Count;

        lastAppliedClass =
            playerStats.CurrentClass;

        hasApplied = true;


        // 移除全部旧残响属性，
        // 加入新的残响属性，并统一重新计算
        playerStats.ReplaceModifiersBySource(
            EchoModifierSource,
            newModifiers
        );


        if (showDebugLog)
        {
            Debug.Log(
                $"Echo Stats Applied | " +
                $"Echoes: {validEchoIds.Count} | " +
                $"Modifiers: {appliedModifierCount}"
            );
        }
    }


    // 检查当前携带残响是否发生变化
    private bool IsSameLoadout(
        List<string> currentEchoIds)
    {
        if (currentEchoIds.Count
            != appliedEchoIds.Count)
        {
            return false;
        }

        for (int i = 0;
            i < currentEchoIds.Count;
            i++)
        {
            if (currentEchoIds[i]
                != appliedEchoIds[i])
            {
                return false;
            }
        }

        return true;
    }


    // Inspector 调试：强制刷新残响属性
    [ContextMenu("Refresh Echo Stats")]
    private void DebugRefreshEchoStats()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        RefreshEchoStats(true);
    }


    // Inspector 调试：打印残响属性详情
    [ContextMenu("Print Echo Stat Modifiers")]
    private void DebugPrintEchoStatModifiers()
    {
        Debug.Log(
            "===== Echo Stat Modifiers ====="
        );

        Debug.Log(
            $"Applied Modifiers: " +
            $"{appliedModifierCount}"
        );

        foreach (StatModifier modifier
            in activeEchoModifiers)
        {
            Debug.Log(
                $"{modifier.statType} | " +
                $"{modifier.modifierType} | " +
                $"{modifier.value} | " +
                $"{modifier.sourceId}"
            );
        }

        Debug.Log(
            "==============================="
        );
    }
}