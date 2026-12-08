using UnityEngine;

// 关卡选择页面的功能测试UI
[DisallowMultipleComponent]
public class StageSelectionUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private StageDatabase database;

    // 当前角色存档
    private PlayerSaveData saveData;

    // 当前角色的关卡进度
    private CampaignProgressData campaignProgress;

    // 当前选中的关卡
    private StageDefinition selectedStage;

    private Vector2 scrollPosition;

    private string statusMessage = "";

    private bool isTransitioning;

    private void Start()
    {
        LoadPlayerData();
    }

    // 从现有存档读取角色数据
    private void LoadPlayerData()
    {
        saveData = SaveSystem.Load();

        if (saveData == null)
        {
            statusMessage = "No valid player save found.";
            return;
        }

        // 兼容旧版本存档
        campaignProgress =
            saveData.campaignProgressData != null
                ? saveData.campaignProgressData.Clone()
                : new CampaignProgressData();

        // 默认选中数据库中的首个可挑战关卡
        if (database != null)
        {
            foreach (StageDefinition stage in database.Stages)
            {
                if (StageUnlockCalculator.IsUnlocked(
                    stage, campaignProgress))
                {
                    selectedStage = stage;
                    break;
                }
            }
        }

        Debug.Log(
            $"Stage Selection Loaded | " +
            $"Lv.{saveData.level} | " +
            $"Class: {saveData.characterClass}"
        );
    }

    // 选择目标关卡
    public void SelectStage(StageDefinition stage)
    {
        if (saveData == null || isTransitioning)
            return;

        if (!StageUnlockCalculator.IsUnlocked(
            stage, campaignProgress))
        {
            statusMessage = "This stage is locked.";
            return;
        }

        selectedStage = stage;

        statusMessage =
            $"Selected: {stage.stageName}";
    }

    // 确认关卡并进入独立备战页面
    public void OpenPreparation()
    {
        if (selectedStage == null ||
            saveData == null ||
            isTransitioning)
        {
            return;
        }

        isTransitioning = true;

        if (!AdventureSession.SelectStage(
            selectedStage,
            campaignProgress))
        {
            isTransitioning = false;
            statusMessage = "Failed to open preparation.";
        }
    }

    // 从关卡选择返回游戏主菜单
    public void ReturnToMainMenu()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;

        if (!AdventureSession.ReturnToMainMenu())
        {
            isTransitioning = false;

            statusMessage =
                "Failed to return to main menu.";
        }
    }

    // 临时测试界面，后续替换为正式Canvas UI
    private void OnGUI()
    {
        float scale = Mathf.Min(
            Screen.width / 1280f,
            Screen.height / 720f
        );

        Matrix4x4 oldMatrix = GUI.matrix;

        GUI.matrix = Matrix4x4.TRS(
            new Vector3(
                (Screen.width - 1280f * scale) / 2f,
                (Screen.height - 720f * scale) / 2f,
                0f
            ),
            Quaternion.identity,
            new Vector3(scale, scale, 1f)
        );

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 28;
        titleStyle.fontStyle = FontStyle.Bold;

        GUIStyle textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 18;
        textStyle.wordWrap = true;

        GUI.Box(
            new Rect(30, 25, 1220, 670),
            ""
        );

        GUI.Label(
            new Rect(60, 45, 1000, 45),
            "CRIMSON ECHO - STAGE SELECTION",
            titleStyle
        );

        // 返回主菜单按钮
        GUI.enabled = !isTransitioning;

        if (GUI.Button(
            new Rect(950, 95, 260, 40),
            "RETURN TO MAIN MENU"))
        {
            ReturnToMainMenu();
        }

        GUI.enabled = true;

        if (saveData == null)
        {
            GUI.Label(
                new Rect(60, 110, 1100, 50),
                statusMessage,
                textStyle
            );

            GUI.matrix = oldMatrix;
            return;
        }

        GUI.Label(
            new Rect(60, 100, 1000, 35),
            $"Class: {saveData.characterClass} | " +
            $"Level: {saveData.level}",
            textStyle
        );

        // 左侧关卡列表
        GUILayout.BeginArea(
            new Rect(60, 150, 520, 460)
        );

        scrollPosition =
            GUILayout.BeginScrollView(scrollPosition);

        if (database != null)
        {
            foreach (StageDefinition stage in database.Stages)
            {
                if (stage == null)
                    continue;

                DrawStageButton(stage);
            }
        }
        else
        {
            GUILayout.Label("Stage Database Missing.");
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // 右侧目标关卡情报
        GUI.Box(
            new Rect(610, 150, 600, 460),
            ""
        );

        if (selectedStage != null)
        {
            GUI.Label(
                new Rect(640, 175, 530, 45),
                selectedStage.stageName,
                titleStyle
            );

            GUI.Label(
                new Rect(640, 235, 530, 35),
                $"Chapter {selectedStage.chapterNumber} - " +
                $"Stage {selectedStage.stageNumber}",
                textStyle
            );

            GUI.Label(
                new Rect(640, 280, 530, 35),
                $"Recommended Level: " +
                $"{selectedStage.recommendedLevel}",
                textStyle
            );

            GUI.Label(
                new Rect(640, 330, 530, 150),
                selectedStage.description ?? "",
                textStyle
            );

            GUI.enabled = !isTransitioning;

            if (GUI.Button(
                new Rect(830, 535, 340, 50),
                "ENTER PREPARATION"))
            {
                OpenPreparation();
            }

            GUI.enabled = true;
        }

        GUI.Label(
            new Rect(60, 630, 1150, 40),
            statusMessage,
            textStyle
        );

        GUI.matrix = oldMatrix;
    }

    // 绘制单个关卡按钮及解锁状态
    private void DrawStageButton(StageDefinition stage)
    {
        bool unlocked =
            StageUnlockCalculator.IsUnlocked(
                stage, campaignProgress
            );

        bool cleared =
            campaignProgress.IsCleared(stage.stageId);

        string stageStatus = cleared
            ? "CLEARED"
            : unlocked
                ? "AVAILABLE"
                : "LOCKED";

        string marker =
            stage == selectedStage ? "> " : "";

        string buttonText =
            $"{marker}{stage.chapterNumber:D2}-" +
            $"{stage.stageNumber:D2}  " +
            $"{stage.stageName}\n" +
            $"Lv.{stage.recommendedLevel} | {stageStatus}";

        GUI.enabled = unlocked && !isTransitioning;

        if (GUILayout.Button(
            buttonText,
            GUILayout.Height(75)))
        {
            SelectStage(stage);
        }

        GUI.enabled = true;

        GUILayout.Space(8);
    }
}