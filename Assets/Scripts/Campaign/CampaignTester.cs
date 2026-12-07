using UnityEngine;

public class CampaignTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private StageDatabase database;

    // 独立的测试进度，不写入真实存档
    private CampaignProgressData testProgress =
        new CampaignProgressData();

    [ContextMenu("Debug/Print Stage Status")]
    private void PrintStageStatus()
    {
        if (!Application.isPlaying ||
            database == null)
        {
            return;
        }

        Debug.Log("===== Stage Status =====");

        foreach (StageDefinition stage in
                 database.Stages)
        {
            if (stage == null)
                continue;

            bool unlocked =
                StageUnlockCalculator.IsUnlocked(
                    stage,
                    testProgress
                );

            bool cleared =
                testProgress.IsCleared(stage.stageId);

            Debug.Log(
                $"{stage.stageId} | " +
                $"Unlocked: {unlocked} | " +
                $"Cleared: {cleared}"
            );
        }

        Debug.Log("========================");
    }

    [ContextMenu("Debug/Clear Stage 01")]
    private void ClearStage01()
    {
        if (!Application.isPlaying)
            return;

        testProgress.MarkCleared("stage_01_01");

        PrintStageStatus();
    }

    [ContextMenu("Debug/Clear Stage 02")]
    private void ClearStage02()
    {
        if (!Application.isPlaying)
            return;

        // 未解锁时不允许模拟通关
        StageDefinition stage =
            database?.GetStageById("stage_01_02");

        if (!StageUnlockCalculator.IsUnlocked(
            stage, testProgress))
        {
            Debug.LogWarning("Stage 02 is locked.");
            return;
        }

        testProgress.MarkCleared("stage_01_02");

        PrintStageStatus();
    }

    [ContextMenu("Debug/Reset Test Progress")]
    private void ResetTestProgress()
    {
        if (!Application.isPlaying)
            return;

        testProgress = new CampaignProgressData();

        PrintStageStatus();
    }
}