using System.Collections.Generic;
using UnityEngine;

public static class EchoDrawCalculator
{
    // 每轮最多提供5个选择
    public const int ChoiceCount = 5;

    // 生成一轮残响选择
    public static List<EchoDefinition> GenerateChoices(
        EchoDatabase database,
        EchoDrawContext context,
        System.Random random
    )
    {
        List<EchoDefinition> result =
            new List<EchoDefinition>();

        if (database == null
            || context == null
            || random == null
            || context.drawState == null)
        {
            return result;
        }

        if (!ExperienceCalculator.IsEchoRewardLevel(
            context.rewardLevel))
        {
            Debug.LogWarning(
                "Invalid Echo reward level."
            );

            return result;
        }

        // 第一步：获取全部合法候选
        List<EchoDefinition> candidates =
            BuildCandidatePool(database, context);

        if (candidates.Count == 0)
            return result;

        // 获取符合保障条件的流派
        HashSet<EchoArchetype> preferredArchetypes =
            GetPreferredArchetypes(database, context);

        float[] rarityWeights =
            EchoRarityCalculator.GetAdjustedWeights(
                context.rewardLevel,
                context.drawState.legendaryMissCount
            );

        // 第二步：更新首次进阶及融合保障队列
        UpdateGuaranteeQueue(candidates, context);

        // 第三步：等级稀有度保障
        EchoDefinition rarityGuarantee =
            FindRarityGuarantee(
                candidates,
                context,
                random
            );

        AddChoice(result, candidates, rarityGuarantee);

        // 第四步：职业流派保障
        bool alreadyHasPreferredEcho = false;

        foreach (EchoDefinition echo in result)
        {
            if (MatchesArchetypes(
                echo,
                preferredArchetypes))
            {
                alreadyHasPreferredEcho = true;
                break;
            }
        }

        if (!alreadyHasPreferredEcho)
        {
            List<EchoDefinition> archetypePool =
                new List<EchoDefinition>();

            foreach (EchoDefinition echo in candidates)
            {
                if (preferredArchetypes.Count > 0)
                {
                    if (MatchesArchetypes(
                        echo,
                        preferredArchetypes))
                    {
                        archetypePool.Add(echo);
                    }
                }
                else if (echo.IsClassSpecific)
                {
                    // 尚未形成流派时优先提供职业选择
                    archetypePool.Add(echo);
                }
            }

            EchoDefinition archetypeChoice =
                PickByRarity(
                    archetypePool,
                    rarityWeights,
                    database,
                    context,
                    random
                );

            AddChoice(
                result,
                candidates,
                archetypeChoice
            );
        }

        // 第五步：首次进阶及融合保障
        // 每轮最多一个，队列顺序优先
        EchoDefinition growthGuarantee =
            FindQueuedGuarantee(
                candidates,
                context
            );

        // 最多使用3个保障位
        if (result.Count < 3)
        {
            AddChoice(
                result,
                candidates,
                growthGuarantee
            );
        }

        // 第六步：自由抽取
        while (result.Count < ChoiceCount
            && candidates.Count > 0)
        {
            EchoDefinition selected =
                PickByRarity(
                    candidates,
                    rarityWeights,
                    database,
                    context,
                    random
                );

            // 当正常概率对应的候选耗尽时
            // 回退至其他已经合法开放的候选
            if (selected == null)
            {
                selected = PickWeighted(
                    candidates,
                    database,
                    context,
                    random
                );
            }

            if (selected == null)
                break;

            AddChoice(
                result,
                candidates,
                selected
            );
        }

        // 打乱候选展示顺序
        Shuffle(result, random);

        // 记录结果，用于下一轮保底
        context.drawState.RecordDraw(
            result,
            context.rewardLevel
        );

        return result;
    }

    // 构建合法抽取池
    public static List<EchoDefinition> BuildCandidatePool(
        EchoDatabase database,
        EchoDrawContext context
    )
    {
        List<EchoDefinition> result =
            new List<EchoDefinition>();

        HashSet<string> usedIds =
            new HashSet<string>();

        List<EchoDefinition> available =
            database.GetAvailableEchoes(
                context.characterClass,
                context.rewardLevel
            );

        foreach (EchoDefinition echo in available)
        {
            // 排除已经拥有的同ID残响
            if (context.OwnsEcho(echo.echoId))
                continue;

            // 检查稀有度是否已开放
            if (!EchoRarityCalculator.IsRarityUnlocked(
                echo.rarity,
                context.rewardLevel))
            {
                continue;
            }

            // 自由融合核心暂不进入抽取池
            // 等真正完成融合功能后再开放
            if (echo.acquisitionType ==
                EchoAcquisitionType.FusionCore)
            {
                continue;
            }

            // 检查所有前置条件
            if (!HasRequiredEchoes(echo, context))
                continue;

            // 防止数据库存在重复ID
            if (!usedIds.Add(echo.echoId))
                continue;

            result.Add(echo);
        }

        return result;
    }

    // 检查玩家是否拥有全部前置残响
    private static bool HasRequiredEchoes(
        EchoDefinition echo,
        EchoDrawContext context
    )
    {
        if (echo.acquisitionType ==
            EchoAcquisitionType.Upgrade
            && echo.prerequisites.Count == 0)
        {
            return false;
        }

        if (echo.acquisitionType ==
            EchoAcquisitionType.Fusion
            && echo.prerequisites.Count < 2)
        {
            return false;
        }

        foreach (EchoDefinition prerequisite
            in echo.prerequisites)
        {
            if (prerequisite == null)
                return false;

            if (!context.OwnsEcho(prerequisite.echoId))
                return false;
        }

        return true;
    }

    // 计算已经形成的职业流派
    private static HashSet<EchoArchetype>
        GetPreferredArchetypes(
            EchoDatabase database,
            EchoDrawContext context
        )
    {
        HashSet<EchoArchetype> result =
            new HashSet<EchoArchetype>();

        // 如果已经确认转职，优先对应流派
        foreach (EchoArchetype archetype
            in context.activeArchetypes)
        {
            if (archetype != EchoArchetype.None)
                result.Add(archetype);
        }

        // 统计已拥有的不同残响系列
        Dictionary<EchoArchetype, HashSet<string>> seriesMap =
            new Dictionary<EchoArchetype, HashSet<string>>();

        foreach (string echoId in context.ownedEchoIds)
        {
            EchoDefinition echo =
                database.GetEchoById(echoId);

            if (echo == null
                || !echo.IsClassSpecific
                || !echo.IsAvailableForClass(
                    context.characterClass))
            {
                continue;
            }

            foreach (EchoArchetype archetype
                in echo.archetypes)
            {
                if (archetype == EchoArchetype.None)
                    continue;

                if (!seriesMap.ContainsKey(archetype))
                {
                    seriesMap.Add(
                        archetype,
                        new HashSet<string>()
                    );
                }

                seriesMap[archetype].Add(echo.seriesId);
            }
        }

        // 至少拥有两个不同系列的同流派残响
        foreach (var entry in seriesMap)
        {
            if (entry.Value.Count >= 2)
                result.Add(entry.Key);
        }

        return result;
    }

    // 判断残响是否属于指定流派
    private static bool MatchesArchetypes(
        EchoDefinition echo,
        HashSet<EchoArchetype> archetypes
    )
    {
        foreach (EchoArchetype archetype
            in echo.archetypes)
        {
            if (archetypes.Contains(archetype))
                return true;
        }

        return false;
    }

    // 生成等级稀有度保障候选
    private static EchoDefinition FindRarityGuarantee(
        List<EchoDefinition> candidates,
        EchoDrawContext context,
        System.Random random
    )
    {
        int level = context.rewardLevel;

        EchoRarity targetRarity;
        bool classOnly = false;

        switch (level)
        {
            case 3:
                targetRarity = EchoRarity.Uncommon;
                classOnly = true;
                break;

            case 12:
                targetRarity = EchoRarity.Rare;
                break;

            case 24:
                if (context.drawState.hasSeenEpic)
                    return null;

                targetRarity = EchoRarity.Epic;
                break;

            case 48:
                if (context.drawState.hasSeenLegendary)
                    return null;

                targetRarity = EchoRarity.Legendary;
                break;

            case 60:
                targetRarity = EchoRarity.Legendary;
                break;

            default:
                return null;
        }

        List<EchoDefinition> guaranteedPool =
            new List<EchoDefinition>();

        foreach (EchoDefinition echo in candidates)
        {
            if (echo.rarity != targetRarity)
                continue;

            if (classOnly && !echo.IsClassSpecific)
                continue;

            guaranteedPool.Add(echo);
        }

        // 无合法候选时回退至正常抽取
        if (guaranteedPool.Count == 0)
            return null;

        return guaranteedPool[
            random.Next(guaranteedPool.Count)
        ];
    }

    // 更新首次保障展示队列
    private static void UpdateGuaranteeQueue(
        List<EchoDefinition> candidates,
        EchoDrawContext context
    )
    {
        // 优先登记新满足条件的固定融合
        QueueGuarantees(
            candidates,
            context,
            EchoAcquisitionType.Fusion
        );

        // 再登记职业进阶
        QueueGuarantees(
            candidates,
            context,
            EchoAcquisitionType.Upgrade
        );
    }

    private static void QueueGuarantees(
        List<EchoDefinition> candidates,
        EchoDrawContext context,
        EchoAcquisitionType type
    )
    {
        foreach (EchoDefinition echo in candidates)
        {
            if (!echo.IsClassSpecific)
                continue;

            if (echo.acquisitionType != type)
                continue;

            if (context.drawState.HasBeenPresented(
                echo.echoId))
            {
                continue;
            }

            if (!context.drawState.guaranteedEchoQueue
                .Contains(echo.echoId))
            {
                context.drawState.guaranteedEchoQueue
                    .Add(echo.echoId);
            }
        }
    }

    // 查找本轮可以展示的首次保障残响
    private static EchoDefinition FindQueuedGuarantee(
        List<EchoDefinition> candidates,
        EchoDrawContext context
    )
    {
        foreach (string echoId
            in context.drawState.guaranteedEchoQueue)
        {
            foreach (EchoDefinition echo in candidates)
            {
                if (echo.echoId == echoId)
                    return echo;
            }
        }

        return null;
    }

    // 根据稀有度概率选择候选
    private static EchoDefinition PickByRarity(
        List<EchoDefinition> candidates,
        float[] rarityWeights,
        EchoDatabase database,
        EchoDrawContext context,
        System.Random random
    )
    {
        if (candidates.Count == 0)
            return null;

        float[] availableWeights =
            new float[rarityWeights.Length];

        // 只有存在合法候选的稀有度参与抽取
        foreach (EchoDefinition echo in candidates)
        {
            int index = (int)echo.rarity;

            availableWeights[index] =
                rarityWeights[index];
        }

        float totalWeight = 0f;

        foreach (float value in availableWeights)
        {
            totalWeight += value;
        }

        if (totalWeight <= 0f)
            return null;

        double roll =
            random.NextDouble() * totalWeight;

        int selectedRarity = -1;

        for (int i = 0;
            i < availableWeights.Length;
            i++)
        {
            roll -= availableWeights[i];

            if (roll < 0)
            {
                selectedRarity = i;
                break;
            }
        }

        if (selectedRarity < 0)
            return null;

        List<EchoDefinition> rarityPool =
            new List<EchoDefinition>();

        foreach (EchoDefinition echo in candidates)
        {
            if ((int)echo.rarity == selectedRarity)
            {
                rarityPool.Add(echo);
            }
        }

        // 在对应稀有度内部进行加权选择
        return PickWeighted(
            rarityPool,
            database,
            context,
            random
        );
    }

    // 计算单个残响的抽取权重
    private static float CalculateWeight(
        EchoDefinition echo,
        EchoDatabase database,
        EchoDrawContext context
    )
    {
        float bonus = 1f;

        // 相同流派残响获得更高权重
        foreach (string ownedId in context.ownedEchoIds)
        {
            EchoDefinition owned =
                database.GetEchoById(ownedId);

            if (owned == null)
                continue;

            if (SharesArchetype(echo, owned))
            {
                bonus = Mathf.Max(bonus, 1.3f);
            }
        }

        // 已拥有系列的进阶残响提高出现概率
        if (echo.acquisitionType ==
            EchoAcquisitionType.Upgrade)
        {
            bonus = Mathf.Max(bonus, 1.6f);
        }

        // 已装备流派优先于仅拥有的流派
        foreach (string equippedId
            in context.equippedEchoIds)
        {
            EchoDefinition equipped =
                database.GetEchoById(equippedId);

            if (equipped == null)
                continue;

            if (SharesArchetype(echo, equipped)
                || echo.seriesId == equipped.seriesId)
            {
                bonus = Mathf.Max(bonus, 2f);
            }
        }

        // 当前转职对应流派
        foreach (EchoArchetype archetype
            in context.activeArchetypes)
        {
            if (archetype != EchoArchetype.None
                && echo.archetypes.Contains(archetype))
            {
                bonus = Mathf.Max(bonus, 2.5f);
            }
        }

        // 合法融合以及已拒绝的首次保障仍具有权重
        if (echo.acquisitionType ==
            EchoAcquisitionType.Fusion)
        {
            bonus = Mathf.Max(bonus, 2.5f);
        }

        if (echo.IsClassSpecific
            && context.drawState.HasBeenPresented(
                echo.echoId)
            && echo.acquisitionType ==
                EchoAcquisitionType.Upgrade)
        {
            bonus = Mathf.Max(bonus, 2f);
        }

        // 不将多个倾向倍率相乘
        return Mathf.Max(0.01f, echo.drawWeight)
            * bonus;
    }

    // 判断两个残响是否存在共同流派
    private static bool SharesArchetype(
        EchoDefinition first,
        EchoDefinition second
    )
    {
        foreach (EchoArchetype archetype
            in first.archetypes)
        {
            if (archetype != EchoArchetype.None
                && second.archetypes.Contains(archetype))
            {
                return true;
            }
        }

        return false;
    }

    // 加权随机抽取
    private static EchoDefinition PickWeighted(
        List<EchoDefinition> candidates,
        EchoDatabase database,
        EchoDrawContext context,
        System.Random random
    )
    {
        if (candidates.Count == 0)
            return null;

        float totalWeight = 0f;

        foreach (EchoDefinition echo in candidates)
        {
            totalWeight += CalculateWeight(
                echo,
                database,
                context
            );
        }

        if (totalWeight <= 0f)
            return null;

        double roll =
            random.NextDouble() * totalWeight;

        foreach (EchoDefinition echo in candidates)
        {
            roll -= CalculateWeight(
                echo,
                database,
                context
            );

            if (roll < 0)
                return echo;
        }

        return candidates[candidates.Count - 1];
    }

    // 添加候选并从抽取池移除
    private static void AddChoice(
        List<EchoDefinition> result,
        List<EchoDefinition> candidates,
        EchoDefinition echo
    )
    {
        if (echo == null)
            return;

        if (!candidates.Remove(echo))
            return;

        result.Add(echo);
    }

    // Fisher-Yates随机打乱顺序
    private static void Shuffle(
        List<EchoDefinition> result,
        System.Random random
    )
    {
        for (int i = result.Count - 1;
            i > 0;
            i--)
        {
            int j = random.Next(i + 1);

            EchoDefinition temporary = result[i];

            result[i] = result[j];
            result[j] = temporary;
        }
    }
}