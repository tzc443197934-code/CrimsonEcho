using UnityEngine;
using UnityEngine.SceneManagement;

// 管理关卡选择、备战与战斗之间的会话
public static class AdventureSession
{
    public const string MainMenuScene = "MainMenu";

    public const string StageSelectionScene =
        "StageSelection";

    public const string PreparationScene =
        "Preparation";

    // 当前准备挑战的关卡
    public static StageDefinition SelectedStage
    {
        get;
        private set;
    }

    // 进入Play Mode时清除上一次测试状态
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration
    )]
    private static void ResetSession()
    {
        SelectedStage = null;
    }

    // 进入关卡选择页面
    public static bool OpenStageSelection()
    {
        if (!TryLoadScene(StageSelectionScene))
            return false;

        SelectedStage = null;

        return true;
    }

    // 选择关卡并进入对应的备战页面
    public static bool SelectStage(
        StageDefinition stage,
        CampaignProgressData progress)
    {
        if (!StageUnlockCalculator.IsUnlocked(
            stage, progress))
        {
            Debug.LogWarning("Stage is locked.");
            return false;
        }

        StageDefinition previousStage =
            SelectedStage;

        SelectedStage = stage;

        if (!TryLoadScene(PreparationScene))
        {
            SelectedStage = previousStage;
            return false;
        }

        return true;
    }

    // 点击开始战斗时才加载战斗场景
    public static bool StartBattle(
        CampaignProgressData progress)
    {
        if (SelectedStage == null)
            return false;

        if (!StageUnlockCalculator.IsUnlocked(
            SelectedStage, progress))
        {
            return false;
        }

        return TryLoadScene(
            SelectedStage.battleSceneName
        );
    }

    // 返回主菜单
    public static bool ReturnToMainMenu()
    {
        if (!TryLoadScene(MainMenuScene))
            return false;

        SelectedStage = null;

        return true;
    }

    // 统一处理场景切换
    private static bool TryLoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(
                sceneName))
        {
            Debug.LogError(
                $"Scene is unavailable: {sceneName}"
            );

            return false;
        }

        // 防止残响选择暂停导致新场景仍处于暂停状态
        Time.timeScale = 1f;

        // Single模式意味着旧场景会被卸载
        SceneManager.LoadScene(
            sceneName,
            LoadSceneMode.Single
        );

        return true;
    }
}