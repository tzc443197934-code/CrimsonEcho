
using System.Collections.Generic;

// 管理备战阶段的手动残响装备与卸下
// 不直接修改磁盘存档
public static class EchoManualLoadout
{
    // 尝试手动装备指定残响
    public static bool TryEquip(
        string echoId,
        EchoProgressData data,
        EchoDatabase database,
        CharacterClass characterClass,
        int playerLevel,
        out string message)
    {
        // 检查数据是否有效
        if (string.IsNullOrEmpty(echoId)
            || data == null
            || database == null
            || data.ownedEchoIds == null
            || data.equippedEchoIds == null)
        {
            message = "Invalid Echo data.";
            return false;
        }

        // 从数据库获取残响定义
        EchoDefinition echo =
            database.GetEchoById(echoId);

        if (echo == null)
        {
            message = "Echo not found.";
            return false;
        }

        // 玩家必须已经拥有该残响
        if (!data.OwnsEcho(echoId))
        {
            message = "Echo not owned.";
            return false;
        }

        // 检查残响效果是否已经实现
        if (!echo.IsEffectReady)
        {
            message = "Echo effect is not ready.";
            return false;
        }

        // 检查职业限制
        if (!echo.IsAvailableForClass(characterClass))
        {
            message = "Echo is unavailable for this class.";
            return false;
        }

        // 检查最低等级限制
        if (playerLevel < echo.minimumLevel)
        {
            message = "Player level is too low.";
            return false;
        }

        // 不允许重复装备同一个残响
        if (data.equippedEchoIds.Contains(echoId))
        {
            message = "Echo already equipped.";
            return false;
        }

        // 获取当前等级对应的装备槽位上限
        int capacity =
            EchoLoadoutCalculator.GetSlotCapacity(
                playerLevel
            );

        // 槽位已满时不允许继续装备
        if (data.equippedEchoIds.Count >= capacity)
        {
            message = "No available Echo slots.";
            return false;
        }

        // 检查与其他已装备残响的冲突
        foreach (string equippedId
            in data.equippedEchoIds)
        {
            EchoDefinition equippedEcho =
                database.GetEchoById(equippedId);

            if (equippedEcho == null)
            {
                message = "Invalid equipped Echo.";
                return false;
            }

            // 复用已有的残响冲突判定
            if (EchoLoadoutCalculator.AreConflicting(
                echo,
                equippedEcho))
            {
                message =
                    $"Conflicts with {equippedEcho.englishName}.";

                return false;
            }
        }

        // 所有检查通过后加入装备列表
        data.equippedEchoIds.Add(echoId);

        message =
            $"{echo.englishName} equipped.";

        return true;
    }


    // 尝试卸下指定残响
    public static bool TryUnequip(
        string echoId,
        EchoProgressData data,
        out string message)
    {
        // 检查数据有效性
        if (string.IsNullOrEmpty(echoId)
            || data == null
            || data.equippedEchoIds == null)
        {
            message = "Invalid Echo data.";
            return false;
        }

        // 只移除装备记录
        // 不修改玩家的残响收藏
        if (!data.equippedEchoIds.Remove(echoId))
        {
            message = "Echo is not equipped.";
            return false;
        }

        message = "Echo unequipped.";

        return true;
    }
}
