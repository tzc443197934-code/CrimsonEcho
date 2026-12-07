using System;
using System.Collections.Generic;

[Serializable]
public class PlayerSaveData
{
    // 存档版本
    public int saveVersion = 1;

    // 玩家已经完成的关卡进度
    public CampaignProgressData campaignProgressData =
        new CampaignProgressData();

    // 基础职业
    public CharacterClass characterClass =
        CharacterClass.Warrior;

    // 当前等级
    public int level = 1;

    // 当前经验
    public float currentExperience = 0f;

    // 尚未使用的残响抽取资格
    public List<int> pendingEchoRewardLevels =
        new List<int>();

    // 残响收藏、携带及抽取记录
    public EchoProgressData echoProgressData =
        new EchoProgressData();

    // 最后存档时间
    public string lastSaveTime;
}