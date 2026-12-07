using System.Collections.Generic;
using UnityEngine;

// 管理所有章节与关卡数据
[CreateAssetMenu(
    fileName = "StageDatabase",
    menuName = "Crimson Echo/Campaign/Stage Database"
)]
public class StageDatabase : ScriptableObject
{
    [SerializeField]
    private List<StageDefinition> stages =
        new List<StageDefinition>();

    // 获取全部关卡
    public IReadOnlyList<StageDefinition> Stages =>
        stages;

    // 根据唯一ID查找关卡
    public StageDefinition GetStageById(string stageId)
    {
        if (string.IsNullOrEmpty(stageId))
            return null;

        foreach (StageDefinition stage in stages)
        {
            if (stage != null &&
                stage.stageId == stageId)
            {
                return stage;
            }
        }

        return null;
    }

    // 获取当前关卡配置的下一关
    public StageDefinition GetNextStage(
        StageDefinition currentStage)
    {
        if (currentStage == null)
            return null;

        return GetStageById(currentStage.nextStageId);
    }
}