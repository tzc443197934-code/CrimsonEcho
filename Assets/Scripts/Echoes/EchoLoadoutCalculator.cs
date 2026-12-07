using System.Collections.Generic;

public static class EchoLoadoutCalculator
{
    // 初始残响槽位数量
    public const int InitialSlots = 3;

    // 第四个槽位的解锁等级
    public const int FourthSlotLevel = 20;

    // 第五个槽位的解锁等级
    public const int FifthSlotLevel = 36;

    // 最大残响槽位数量
    public const int MaxSlots = 5;


    // 根据角色等级获取残响槽位上限
    public static int GetSlotCapacity(int level)
    {
        if (level >= FifthSlotLevel)
        {
            return MaxSlots;
        }

        if (level >= FourthSlotLevel)
        {
            return 4;
        }

        return InitialSlots;
    }


    // 获得新残响时尝试自动携带
    public static EchoEquipResult TryAutoEquip(
        EchoDefinition newEcho,
        EchoProgressData data,
        EchoDatabase database,
        CharacterClass characterClass,
        int playerLevel)
    {
        // 检查数据是否有效
        if (newEcho == null
            || data == null
            || database == null
            || data.equippedEchoIds == null
            || data.ownedEchoIds == null
            || !data.OwnsEcho(newEcho.echoId)
            || !newEcho.IsEffectReady
            || !newEcho.IsAvailableForClass(
                characterClass))
        {
            return EchoEquipResult.Invalid;
        }

        // 防止同一个残响被重复装备
        if (data.equippedEchoIds.Contains(
            newEcho.echoId))
        {
            return EchoEquipResult.AlreadyEquipped;
        }

        // 检查是否存在同系列的已装备残响
        for (int i = 0;
            i < data.equippedEchoIds.Count;
            i++)
        {
            EchoDefinition equippedEcho =
                database.GetEchoById(
                    data.equippedEchoIds[i]
                );

            if (equippedEcho == null)
            {
                return EchoEquipResult.Invalid;
            }

            // 不属于同一个系列则继续检查
            if (!IsSameSeries(
                newEcho,
                equippedEcho))
            {
                continue;
            }

            // 不能用低阶残响替换高阶残响
            // 也不能替换非同一进阶链的残响
            if (newEcho.tier <= equippedEcho.tier
                || !IsUpgradeOf(
                    newEcho,
                    equippedEcho))
            {
                return EchoEquipResult.StoredSameSeries;
            }

            // 检查替换后是否与其他残响冲突
            if (HasLoadoutConflict(
                newEcho,
                data,
                database,
                i))
            {
                return EchoEquipResult.StoredConflict;
            }

            // 即使存在空槽，也优先原位替换
            data.equippedEchoIds[i] =
                newEcho.echoId;

            return EchoEquipResult.Replaced;
        }


        // 检查与当前携带残响是否存在冲突
        if (HasLoadoutConflict(
            newEcho,
            data,
            database))
        {
            return EchoEquipResult.StoredConflict;
        }

        // 获取当前等级对应的槽位数量
        int capacity =
            GetSlotCapacity(playerLevel);

        // 槽位已满，仅保留在残响收藏中
        if (data.equippedEchoIds.Count
            >= capacity)
        {
            return EchoEquipResult.StoredNoSlot;
        }

        // 将新残响加入空余槽位
        data.equippedEchoIds.Add(
            newEcho.echoId
        );

        return EchoEquipResult.Equipped;
    }


    // 判断两个残响是否属于同一个系列
    public static bool IsSameSeries(
        EchoDefinition first,
        EchoDefinition second)
    {
        if (first == null || second == null)
        {
            return false;
        }

        return !string.IsNullOrEmpty(
                first.seriesId)
            && first.seriesId ==
                second.seriesId;
    }


    // 判断新残响是否由旧残响进阶而来
    public static bool IsUpgradeOf(
        EchoDefinition newEcho,
        EchoDefinition oldEcho)
    {
        if (newEcho == null
            || oldEcho == null)
        {
            return false;
        }

        return ContainsPrerequisite(
            newEcho,
            oldEcho.echoId,
            new HashSet<string>()
        );
    }


    // 递归检查残响的前置进阶关系
    private static bool ContainsPrerequisite(
        EchoDefinition currentEcho,
        string targetEchoId,
        HashSet<string> visited)
    {
        if (currentEcho == null)
        {
            return false;
        }

        // 防止错误配置造成无限循环
        if (!visited.Add(currentEcho.echoId))
        {
            return false;
        }

        if (currentEcho.prerequisites == null)
        {
            return false;
        }

        foreach (EchoDefinition prerequisite
            in currentEcho.prerequisites)
        {
            if (prerequisite == null)
            {
                continue;
            }

            // 找到对应的前置残响
            if (prerequisite.echoId ==
                targetEchoId)
            {
                return true;
            }

            // 继续向更早的进阶关系查找
            if (ContainsPrerequisite(
                prerequisite,
                targetEchoId,
                visited))
            {
                return true;
            }
        }

        return false;
    }


    // 检查新残响与当前携带残响是否存在冲突
    private static bool HasLoadoutConflict(
        EchoDefinition newEcho,
        EchoProgressData data,
        EchoDatabase database,
        int ignoredIndex = -1)
    {
        for (int i = 0;
            i < data.equippedEchoIds.Count;
            i++)
        {
            // 进阶替换时忽略即将被替换的槽位
            if (i == ignoredIndex)
            {
                continue;
            }

            EchoDefinition equippedEcho =
                database.GetEchoById(
                    data.equippedEchoIds[i]
                );

            if (equippedEcho == null)
            {
                return true;
            }

            if (AreConflicting(
                newEcho,
                equippedEcho))
            {
                return true;
            }
        }

        return false;
    }


    // 判断两个残响是否存在携带冲突
    public static bool AreConflicting(
        EchoDefinition first,
        EchoDefinition second)
    {
        if (first == null || second == null)
        {
            return true;
        }

        // 同一个残响不能重复携带
        if (first.echoId == second.echoId)
        {
            return true;
        }

        // 同一个进阶系列只能携带一个
        if (IsSameSeries(first, second))
        {
            return true;
        }

        // 检查第一方配置的冲突系列
        if (first.conflictingSeriesIds != null
            && !string.IsNullOrEmpty(
                second.seriesId)
            && first.conflictingSeriesIds.Contains(
                second.seriesId))
        {
            return true;
        }

        // 检查第二方配置的冲突系列
        if (second.conflictingSeriesIds != null
            && !string.IsNullOrEmpty(
                first.seriesId)
            && second.conflictingSeriesIds.Contains(
                first.seriesId))
        {
            return true;
        }

        // 检查互斥分组
        if (!string.IsNullOrEmpty(
                first.exclusiveGroupId)
            && first.exclusiveGroupId ==
                second.exclusiveGroupId)
        {
            return true;
        }

        // 相同原始主动技能不能同时被替换
        // 目前预留一个主动技能替换槽
        if (first.replacesActiveSkill
            && second.replacesActiveSkill)
        {
            return true;
        }

        return false;
    }
}