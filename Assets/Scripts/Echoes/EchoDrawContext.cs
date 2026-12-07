using System;
using System.Collections.Generic;

[Serializable]
public class EchoDrawContext
{
    // 本次奖励对应的等级
    // 不一定等于玩家当前等级
    public int rewardLevel = 3;

    // 玩家基础职业
    public CharacterClass characterClass =
        CharacterClass.Warrior;

    // 当前已确认的进阶职业所对应的流派
    public List<EchoArchetype> activeArchetypes =
        new List<EchoArchetype>();

    // 玩家已经拥有的残响ID
    public List<string> ownedEchoIds =
        new List<string>();

    // 玩家当前携带的残响ID
    public List<string> equippedEchoIds =
        new List<string>();

    // 抽取历史及保底状态
    public EchoDrawState drawState =
        new EchoDrawState();

    // 检查是否拥有指定残响
    public bool OwnsEcho(string echoId)
    {
        return ownedEchoIds.Contains(echoId);
    }
}