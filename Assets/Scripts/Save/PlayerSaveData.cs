using System;
using System.Collections.Generic;

[Serializable]
public class PlayerSaveData
{
    // 存档版本，用于未来版本兼容
    public int saveVersion = 1;

    // 玩家基础职业
    public CharacterClass characterClass =
        CharacterClass.Warrior;

    // 玩家当前等级
    public int level = 1;

    // 当前等级已经获得的经验值
    public float currentExperience = 0f;

    // 尚未使用的残响抽取资格
    public List<int> pendingEchoRewardLevels =
        new List<int>();

    // 最后一次保存时间
    public string lastSaveTime;
}