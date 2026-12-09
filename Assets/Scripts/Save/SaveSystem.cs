using System;
using System.IO;
using UnityEngine;

public static class SaveSystem
{
    // 开发阶段使用独立的测试存档
    // 最大存档槽位数量
    public const int MaxSaveSlots = 3;

    // 保留现有存档版本
    public const int CurrentSaveVersion = 1;

    // 用于记录玩家上一次使用的存档槽位
    private const string ActiveSlotKey =
        "CrimsonEcho.ActiveSaveSlot";

    // 获取当前正在使用的存档槽位
    public static int ActiveSlot =>
        Mathf.Clamp(
            PlayerPrefs.GetInt(ActiveSlotKey, 1),
            1,
            MaxSaveSlots
        );


    // 切换当前使用的存档槽位
    public static bool SelectSlot(int slot)
    {
        if (slot < 1 || slot > MaxSaveSlots)
            return false;

        PlayerPrefs.SetInt(
            ActiveSlotKey,
            slot
        );

        PlayerPrefs.Save();

        return true;
    }


    // 获取指定槽位的存档路径
    public static string GetSavePath(int slot)
    {
        if (slot < 1 || slot > MaxSaveSlots)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slot)
            );
        }

        // 第一个存档兼容之前的开发存档
        string fileName = slot == 1
            ? "player_dev_save.json"
            : $"player_save_{slot:D2}.json";

        return Path.Combine(
            Application.persistentDataPath,
            fileName
        );
    }


    // 当前正在使用的存档路径
    public static string SavePath =>
        GetSavePath(ActiveSlot);


    // 当前存档的备份路径
    public static string BackupPath =>
        SavePath + ".bak";

    // 检查指定槽位是否存在存档或备份
    public static bool HasSave(int slot)
    {
        if (slot < 1 || slot > MaxSaveSlots)
            return false;

        string path = GetSavePath(slot);

        return File.Exists(path)
            || File.Exists(path + ".bak");
    }


    // 读取指定槽位的数据
    // 不改变当前正在使用的存档槽位
    public static PlayerSaveData LoadSlot(int slot)
    {
        if (slot < 1 || slot > MaxSaveSlots)
            return null;

        string path = GetSavePath(slot);

        PlayerSaveData data =
            LoadFromFile(path);

        // 正式存档有效时直接返回
        if (data != null)
            return data;

        // 正式存档损坏时尝试读取备份
        return LoadFromFile(path + ".bak");
    }

    // 检查是否存在存档
    public static bool HasSave()
    {
        return File.Exists(SavePath)
            || File.Exists(BackupPath);
    }

    // 将玩家数据保存为JSON文件
    public static bool Save(PlayerSaveData data)
    {
        if (!IsValidSave(data))
            return false;

        string temporaryPath = SavePath + ".tmp";

        try
        {
            // 记录最后保存时间
            data.lastSaveTime =
                DateTime.UtcNow.ToString("O");

            // 将数据转换为JSON
            string json = JsonUtility.ToJson(
                data,
                true
            );

            Directory.CreateDirectory(
                Application.persistentDataPath
            );

            // 先写入临时文件
            File.WriteAllText(
                temporaryPath,
                json
            );

            // 替换旧存档并保留备份
            if (File.Exists(SavePath))
            {
                File.Replace(
                    temporaryPath,
                    SavePath,
                    BackupPath
                );
            }
            else
            {
                File.Move(
                    temporaryPath,
                    SavePath
                );
            }

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Save failed: {exception.Message}"
            );

            return false;
        }
    }

    // 读取玩家存档
    public static PlayerSaveData Load()
    {
        // 优先读取正式存档
        PlayerSaveData data =
            LoadFromFile(SavePath);

        if (data != null)
            return data;

        // 正式存档损坏时尝试读取备份
        data = LoadFromFile(BackupPath);

        if (data != null)
        {
            Debug.LogWarning(
                "Main save unavailable. " +
                "Backup save loaded."
            );
        }

        return data;
    }

    // 从指定文件读取存档
    private static PlayerSaveData LoadFromFile(
        string path
    )
    {
        if (!File.Exists(path))
            return null;

        try
        {
            string json =
                File.ReadAllText(path);

            PlayerSaveData data =
                JsonUtility.FromJson<PlayerSaveData>(
                    json
                );

            return IsValidSave(data)
                ? data
                : null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"Load failed: {exception.Message}"
            );

            return null;
        }
    }

    // 检查存档数据是否合法
    private static bool IsValidSave(
        PlayerSaveData data
    )
    {
        if (data == null)
            return false;

        if (data.saveVersion != CurrentSaveVersion)
            return false;

        if (data.level < 1
            || data.level > ExperienceCalculator.MaxLevel)
        {
            return false;
        }

        if (!Enum.IsDefined(
            typeof(CharacterClass),
            data.characterClass))
        {
            return false;
        }

        if (data.currentExperience < 0f
            || float.IsNaN(data.currentExperience)
            || float.IsInfinity(data.currentExperience))
        {
            return false;
        }

        int requiredExperience =
            ExperienceCalculator.GetRequiredExperience(
                data.level
            );

        // 满级时经验必须为0
        if (data.level == ExperienceCalculator.MaxLevel)
        {
            if (data.currentExperience != 0f)
                return false;
        }
        else if (data.currentExperience >= requiredExperience)
        {
            return false;
        }

        if (data.pendingEchoRewardLevels == null)
            return false;

        // 检查残响奖励等级是否正确且没有重复
        int previousLevel = 0;

        foreach (int rewardLevel
            in data.pendingEchoRewardLevels)
        {
            if (rewardLevel > data.level
                || rewardLevel <= previousLevel
                || !ExperienceCalculator
                    .IsEchoRewardLevel(rewardLevel))
            {
                return false;
            }

            previousLevel = rewardLevel;
        }

        return true;
    }

    // 删除开发测试存档
    // 删除当前使用的存档
    // 保留原有接口，兼容之前的开发测试功能
    public static bool DeleteSave()
    {
        return DeleteSlot(ActiveSlot);
    }


    // 删除指定槽位的存档
    public static bool DeleteSlot(int slot)
    {
        // 检查槽位编号是否合法
        if (slot < 1 || slot > MaxSaveSlots)
            return false;

        try
        {
            string path = GetSavePath(slot);

            // 删除临时文件
            File.Delete(path + ".tmp");

            // 删除备份存档，防止旧数据被恢复
            File.Delete(path + ".bak");

            // 删除正式存档
            File.Delete(path);

            Debug.Log(
                $"Save Slot {slot:D2} deleted."
            );

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Delete save failed: {exception.Message}"
            );

            return false;
        }
    }
}