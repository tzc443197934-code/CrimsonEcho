using System;
using System.Collections.Generic;

[Serializable]
public class EchoDrawState
{
    // 是否曾经看到过史诗残响
    public bool hasSeenEpic;

    // 是否曾经看到过传说残响
    public bool hasSeenLegendary;

    // 33级之后连续未出现传说的轮数
    public int legendaryMissCount;

    // 已经获得过展示机会的残响ID
    public List<string> presentedEchoIds =
        new List<string>();

    // 等待首次保障展示的职业进阶或融合
    public List<string> guaranteedEchoQueue =
        new List<string>();

    // 检查残响此前是否已经展示过
    public bool HasBeenPresented(string echoId)
    {
        return presentedEchoIds.Contains(echoId);
    }

    // 记录本轮展示结果
    public void RecordDraw(
        List<EchoDefinition> choices,
        int rewardLevel
    )
    {
        if (choices == null || choices.Count == 0)
            return;

        bool legendaryAppeared = false;

        foreach (EchoDefinition echo in choices)
        {
            if (echo == null)
                continue;

            if (!presentedEchoIds.Contains(echo.echoId))
            {
                presentedEchoIds.Add(echo.echoId);
            }

            // 展示过之后取消首次固定保障
            guaranteedEchoQueue.Remove(echo.echoId);

            if (echo.rarity == EchoRarity.Epic)
            {
                hasSeenEpic = true;
            }

            if (echo.rarity == EchoRarity.Legendary)
            {
                hasSeenLegendary = true;
                legendaryAppeared = true;
            }
        }

        // 处理传说动态补偿
        if (legendaryAppeared)
        {
            legendaryMissCount = 0;
        }
        else if (rewardLevel >= 33)
        {
            legendaryMissCount++;
        }
    }
}