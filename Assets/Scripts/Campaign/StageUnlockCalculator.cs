// 负责判断关卡是否允许玩家进入
public static class StageUnlockCalculator
{
    public static bool IsUnlocked(
        StageDefinition stage,
        CampaignProgressData progress)
    {
        if (stage == null)
            return false;

        // 已经通关的关卡始终允许重新挑战
        if (progress != null &&
            progress.IsCleared(stage.stageId))
        {
            return true;
        }

        // 默认开放的关卡
        if (stage.initiallyUnlocked)
            return true;

        // 没有配置前置条件的非默认关卡保持锁定
        if (stage.prerequisiteStageIds == null ||
            stage.prerequisiteStageIds.Length == 0)
        {
            return false;
        }

        if (progress == null)
            return false;

        // 检查所有前置关卡是否完成
        foreach (string prerequisite in
                 stage.prerequisiteStageIds)
        {
            if (string.IsNullOrEmpty(prerequisite) ||
                !progress.IsCleared(prerequisite))
            {
                return false;
            }
        }

        return true;
    }
}