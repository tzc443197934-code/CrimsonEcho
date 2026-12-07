using System;
using System.Collections.Generic;

// 可以被JSON存档系统序列化的关卡进度
[Serializable]
public class CampaignProgressData
{
    // 已经通关的关卡ID
    public List<string> clearedStageIds =
        new List<string>();

    // 检查指定关卡是否已经完成
    public bool IsCleared(string stageId)
    {
        return clearedStageIds != null &&
               clearedStageIds.Contains(stageId);
    }

    // 记录关卡通关，避免重复记录
    public bool MarkCleared(string stageId)
    {
        if (string.IsNullOrEmpty(stageId))
            return false;

        if (clearedStageIds == null)
            clearedStageIds = new List<string>();

        if (clearedStageIds.Contains(stageId))
            return false;

        clearedStageIds.Add(stageId);

        return true;
    }

    // 创建独立副本，避免直接修改原始存档
    public CampaignProgressData Clone()
    {
        return new CampaignProgressData
        {
            clearedStageIds = clearedStageIds == null
                ? new List<string>()
                : new List<string>(clearedStageIds)
        };
    }
}