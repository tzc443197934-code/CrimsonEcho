using UnityEngine;

// 独立备战页面控制器
[DisallowMultipleComponent]
public class PreparationUI : MonoBehaviour
{
    // 当前选择的关卡
    private StageDefinition selectedStage;

    // 当前角色存档
    private PlayerSaveData saveData;

    // 当前关卡解锁进度
    private CampaignProgressData campaignProgress;

    private bool isReady;

    private bool isTransitioning;

    private string statusMessage = "";

    private void Start()
    {
        InitializePreparation();
    }

    // 初始化备战页面
    private void InitializePreparation()
    {
        // 获取关卡选择页面传递过来的目标
        selectedStage = AdventureSession.SelectedStage;

        if (selectedStage == null)
        {
            statusMessage =
                "No stage selected. Return to Stage Selection.";

            Debug.LogWarning(statusMessage);
            return;
        }

        // 读取玩家数据，而不是寻找战斗场景中的Player
        saveData = SaveSystem.Load();

        if (saveData == null)
        {
            statusMessage = "No valid player save found.";

            Debug.LogError(statusMessage);
            return;
        }

        campaignProgress =
            saveData.campaignProgressData != null
                ? saveData.campaignProgressData.Clone()
                : new CampaignProgressData();

        // 再次确认目标关卡允许进入
        if (!StageUnlockCalculator.IsUnlocked(
            selectedStage,
            campaignProgress))
        {
            statusMessage = "Selected stage is locked.";
            return;
        }

        isReady = true;

        Debug.Log(
            $"Preparation Opened | " +
            $"Stage: {selectedStage.stageId} | " +
            $"Player Level: {saveData.level}"
        );
    }

    // 返回关卡选择页面
    public void ReturnToStageSelection()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;

        if (!AdventureSession.OpenStageSelection())
        {
            isTransitioning = false;
            statusMessage = "Failed to open Stage Selection.";
        }
    }

    // 确认备战并进入战斗
    public void StartBattle()
    {
        if (!isReady || isTransitioning)
            return;

        isTransitioning = true;

        // 后续将在这里加入：
        // 1. 确认残响配置
        // 2. 检测转职条件
        // 3. 保存最新角色构筑
        // 4. 初始化战斗属性

        if (!AdventureSession.StartBattle(
            campaignProgress))
        {
            isTransitioning = false;
            statusMessage = "Failed to start battle.";
        }
    }

    // 临时备战UI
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

        GUIStyle titleStyle =
            new GUIStyle(GUI.skin.label);

        titleStyle.fontSize = 28;
        titleStyle.fontStyle = FontStyle.Bold;

        GUIStyle textStyle =
            new GUIStyle(GUI.skin.label);

        textStyle.fontSize = 18;
        textStyle.wordWrap = true;

        GUI.Box(
            new Rect(30, 25, 1220, 670),
            ""
        );

        GUI.Label(
            new Rect(60, 45, 1150, 50),
            "CRIMSON ECHO - PREPARATION",
            titleStyle
        );

        if (isReady)
        {
            DrawCharacterPanel(titleStyle, textStyle);
            DrawEchoPanel(titleStyle, textStyle);
            DrawStagePanel(titleStyle, textStyle);
        }

        GUI.Label(
            new Rect(340, 625, 550, 50),
            statusMessage,
            textStyle
        );

        GUI.enabled = !isTransitioning;

        if (GUI.Button(
            new Rect(60, 625, 260, 45),
            "RETURN TO STAGE SELECTION"))
        {
            ReturnToStageSelection();
        }

        GUI.enabled = isReady && !isTransitioning;

        if (GUI.Button(
            new Rect(940, 625, 270, 45),
            "START BATTLE"))
        {
            StartBattle();
        }

        GUI.enabled = true;

        GUI.matrix = oldMatrix;
    }

    // 左侧角色信息区域
    private void DrawCharacterPanel(
        GUIStyle titleStyle,
        GUIStyle textStyle)
    {
        GUI.Box(
            new Rect(60, 115, 340, 480),
            ""
        );

        GUI.Label(
            new Rect(80, 135, 300, 45),
            "CHARACTER",
            titleStyle
        );

        GUI.Label(
            new Rect(80, 200, 300, 35),
            $"Class: {saveData.characterClass}",
            textStyle
        );

        GUI.Label(
            new Rect(80, 245, 300, 35),
            $"Level: {saveData.level}",
            textStyle
        );

        GUI.Label(
            new Rect(80, 290, 300, 35),
            $"EXP: {saveData.currentExperience:F0}",
            textStyle
        );

        GUI.Label(
            new Rect(80, 360, 300, 100),
            "Detailed attributes will be connected " +
            "to the stat system.",
            textStyle
        );
    }

    // 中间残响配置区域
    private void DrawEchoPanel(
        GUIStyle titleStyle,
        GUIStyle textStyle)
    {
        GUI.Box(
            new Rect(420, 115, 410, 480),
            ""
        );

        GUI.Label(
            new Rect(440, 135, 370, 45),
            "ECHO LOADOUT",
            titleStyle
        );

        int capacity =
            EchoLoadoutCalculator.GetSlotCapacity(
                saveData.level
            );

        GUI.Label(
            new Rect(440, 200, 370, 35),
            $"Unlocked Slots: {capacity}/5",
            textStyle
        );

        // 显示五个槽位，未解锁槽位保持灰色
        for (int i = 0; i < 5; i++)
        {
            Rect slotRect = new Rect(
                440 + i * 72,
                260,
                65,
                65
            );

            string slotText =
                i < capacity
                    ? $"Slot {i + 1}"
                    : "LOCKED";

            GUI.Box(slotRect, slotText);
        }

        GUI.Label(
            new Rect(440, 360, 370, 110),
            "Echo equipment and selection will be " +
            "connected in the next development step.",
            textStyle
        );
    }

    // 右侧关卡情报区域
    private void DrawStagePanel(
        GUIStyle titleStyle,
        GUIStyle textStyle)
    {
        GUI.Box(
            new Rect(850, 115, 360, 480),
            ""
        );

        GUI.Label(
            new Rect(870, 135, 320, 45),
            "STAGE BRIEFING",
            titleStyle
        );

        GUI.Label(
            new Rect(870, 200, 320, 55),
            selectedStage.stageName,
            textStyle
        );

        GUI.Label(
            new Rect(870, 265, 320, 35),
            $"Recommended Lv. " +
            $"{selectedStage.recommendedLevel}",
            textStyle
        );

        GUI.Label(
            new Rect(870, 315, 320, 150),
            selectedStage.description ?? "",
            textStyle
        );

        string clearStatus =
            campaignProgress.IsCleared(selectedStage.stageId)
                ? "Previously Cleared"
                : "Not Cleared";

        GUI.Label(
            new Rect(870, 510, 320, 35),
            clearStatus,
            textStyle
        );
    }
}