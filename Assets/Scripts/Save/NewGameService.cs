// 负责创建新的独立游戏存档
public static class NewGameService
{
    public static bool CreateNewGame(
        int slot,
        CharacterClass characterClass,
        out string message)
    {
        // 检查存档槽位是否合法
        if (slot < 1
            || slot > SaveSystem.MaxSaveSlots)
        {
            message = "Invalid save slot.";
            return false;
        }

        // 防止覆盖已有存档
        if (SaveSystem.HasSave(slot))
        {
            message = "This save slot is occupied.";
            return false;
        }

        // 检查职业是否合法
        if (!System.Enum.IsDefined(
            typeof(CharacterClass),
            characterClass))
        {
            message = "Invalid character class.";
            return false;
        }

        // 记录原本正在使用的存档槽位
        int previousSlot =
            SaveSystem.ActiveSlot;

        // 创建全新的角色存档
        PlayerSaveData newData =
            new PlayerSaveData
            {
                saveVersion =
                    SaveSystem.CurrentSaveVersion,

                characterClass = characterClass,

                level = 1,

                currentExperience = 0f,

                pendingEchoRewardLevels =
                    new System.Collections.Generic.List<int>(),

                echoProgressData =
                    new EchoProgressData(),

                campaignProgressData =
                    new CampaignProgressData()
            };

        // 切换至新的存档槽位
        if (!SaveSystem.SelectSlot(slot))
        {
            message = "Failed to select save slot.";
            return false;
        }

        // 保存全新的角色数据
        if (!SaveSystem.Save(newData))
        {
            // 保存失败时恢复原来的存档槽位
            SaveSystem.SelectSlot(previousSlot);

            message = "Failed to create new game.";
            return false;
        }

        message =
            $"New game created in Slot {slot}.";

        return true;
    }
}