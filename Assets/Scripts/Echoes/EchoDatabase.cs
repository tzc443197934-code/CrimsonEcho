using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "EchoDatabase",
    menuName = "Crimson Echo/Echo Database"
)]
public class EchoDatabase : ScriptableObject
{
    [Header("All Echo Definitions")]

    // 保存项目中所有已经注册的残响
    [SerializeField]
    private List<EchoDefinition> echoes =
        new List<EchoDefinition>();

    public IReadOnlyList<EchoDefinition> AllEchoes =>
        echoes.AsReadOnly();

    public int Count => echoes.Count;

    // 根据唯一ID获取残响
    public EchoDefinition GetEchoById(string echoId)
    {
        if (string.IsNullOrWhiteSpace(echoId))
            return null;

        foreach (EchoDefinition echo in echoes)
        {
            if (echo != null && echo.echoId == echoId)
                return echo;
        }

        return null;
    }

    // 初步筛选指定职业能够获取的残响
    // 前置条件、稀有度和保底规则在抽取系统中处理
    public List<EchoDefinition> GetAvailableEchoes(
        CharacterClass characterClass,
        int playerLevel
    )
    {
        List<EchoDefinition> result =
            new List<EchoDefinition>();

        foreach (EchoDefinition echo in echoes)
        {
            if (echo == null)
                continue;

            if (!echo.canBeDrawn)
                continue;

            if (!echo.IsEffectReady)
                continue;

            if (string.IsNullOrWhiteSpace(echo.echoId))
                continue;

            if (playerLevel < echo.minimumLevel)
                continue;

            if (!echo.IsAvailableForClass(
                characterClass))
            {
                continue;
            }

            result.Add(echo);
        }

        return result;
    }

    // 获取指定稀有度的所有残响
    public List<EchoDefinition> GetEchoesByRarity(
        EchoRarity rarity
    )
    {
        List<EchoDefinition> result =
            new List<EchoDefinition>();

        foreach (EchoDefinition echo in echoes)
        {
            if (echo != null && echo.rarity == rarity)
            {
                result.Add(echo);
            }
        }

        return result;
    }

    // 获取指定系列中的所有残响
    public List<EchoDefinition> GetEchoesBySeries(
        string seriesId
    )
    {
        List<EchoDefinition> result =
            new List<EchoDefinition>();

        if (string.IsNullOrWhiteSpace(seriesId))
            return result;

        foreach (EchoDefinition echo in echoes)
        {
            if (echo != null && echo.seriesId == seriesId)
            {
                result.Add(echo);
            }
        }

        return result;
    }

    // 检查数据库配置是否正确
    [ContextMenu("Debug/Validate Database")]
    public void ValidateDatabase()
    {
        HashSet<string> usedIds =
            new HashSet<string>();

        HashSet<EchoDefinition> registeredEchoes =
            new HashSet<EchoDefinition>(echoes);

        int errorCount = 0;

        for (int i = 0; i < echoes.Count; i++)
        {
            EchoDefinition echo = echoes[i];

            if (echo == null)
            {
                Debug.LogError(
                    $"Echo Database: Element {i} is empty."
                );

                errorCount++;
                continue;
            }

            // 检查ID
            if (string.IsNullOrWhiteSpace(echo.echoId))
            {
                Debug.LogError(
                    $"{echo.name}: Missing Echo ID."
                );

                errorCount++;
            }
            else if (!usedIds.Add(echo.echoId))
            {
                Debug.LogError(
                    $"Duplicate Echo ID: {echo.echoId}"
                );

                errorCount++;
            }

            // 检查系列ID
            if (string.IsNullOrWhiteSpace(echo.seriesId))
            {
                Debug.LogError(
                    $"{echo.name}: Missing Series ID."
                );

                errorCount++;
            }

            // 检查开放等级
            if (echo.minimumLevel < 3
                || echo.minimumLevel >
                    ExperienceCalculator.MaxLevel)
            {
                Debug.LogError(
                    $"{echo.name}: Invalid minimum level."
                );

                errorCount++;
            }

            // 通用残响必须有类别
            // 自由融合核心除外
            if (echo.echoType == EchoType.Universal
                && echo.category == EchoCategory.None
                && echo.acquisitionType !=
                    EchoAcquisitionType.FusionCore)
            {
                Debug.LogError(
                    $"{echo.name}: Missing category."
                );

                errorCount++;
            }

            // 职业残响必须具有至少一个有效流派
            if (echo.IsClassSpecific)
            {
                bool hasArchetype = false;

                foreach (EchoArchetype archetype
                    in echo.archetypes)
                {
                    if (archetype != EchoArchetype.None)
                    {
                        hasArchetype = true;
                        break;
                    }
                }

                if (!hasArchetype)
                {
                    Debug.LogError(
                        $"{echo.name}: Missing archetype."
                    );

                    errorCount++;
                }
            }

            // 进阶残响必须具有前置条件
            if (echo.acquisitionType ==
                EchoAcquisitionType.Upgrade
                && echo.prerequisites.Count < 1)
            {
                Debug.LogError(
                    $"{echo.name}: Missing prerequisite."
                );

                errorCount++;
            }

            // 固定融合至少需要两个前置残响
            if (echo.acquisitionType ==
                EchoAcquisitionType.Fusion
                && echo.prerequisites.Count < 2)
            {
                Debug.LogError(
                    $"{echo.name}: Fusion requires " +
                    "at least two prerequisites."
                );

                errorCount++;
            }

            // 检查前置残响是否存在于数据库
            HashSet<EchoDefinition> seenPrerequisites =
                new HashSet<EchoDefinition>();

            foreach (EchoDefinition prerequisite
                in echo.prerequisites)
            {
                if (prerequisite == null
                    || prerequisite == echo
                    || !registeredEchoes.Contains(prerequisite)
                    || !seenPrerequisites.Add(prerequisite))
                {
                    Debug.LogError(
                        $"{echo.name}: Invalid prerequisite."
                    );

                    errorCount++;
                }
            }
        }

        if (errorCount == 0)
        {
            Debug.Log(
                $"Echo Database validated successfully! " +
                $"Total Echoes: {echoes.Count}"
            );
        }
        else
        {
            Debug.LogError(
                $"Echo Database validation failed. " +
                $"Errors: {errorCount}"
            );
        }
    }
}