using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 管理关卡目标、胜负判定、结算与场景衔接
[DisallowMultipleComponent]
public class StageBattleController : MonoBehaviour
{
    [Header("References")]

    [SerializeField]
    private Health playerHealth;

    [SerializeField]
    private PlayerProgression progression;

    [SerializeField]
    private PlayerSaveManager saveManager;

    [SerializeField]
    private StageDatabase stageDatabase;

    // 需要参与通关判定的敌人父物体
    [SerializeField]
    private Transform enemiesRoot;

    [Header("Stage Region Objectives")]

    // 当前关卡包含的地图区域
    [SerializeField]
    private StageRegionTrigger[] stageRegions;

    [Header("Runtime Information")]

    [SerializeField]
    private StageDefinition currentStage;

    [SerializeField]
    private int totalEnemies;

    [SerializeField]
    private int defeatedEnemies;

    [SerializeField]
    private int startingLevel;

    [SerializeField]
    private float battleDuration;


    private readonly List<Health> trackedEnemies =
        new List<Health>();

    // 当前战斗状态
    private enum BattleState
    {
        Fighting,
        Victory,
        Defeat
    }

    private BattleState state =
        BattleState.Fighting;

    private bool isReady;
    private bool resultSaved;
    private bool isTransitioning;
    private bool ownsPause;

    // 是否由玩家手动暂停战斗
    private bool manuallyPaused;

    // 是否正在查看操作说明
    private bool showingPauseControls;

    private string statusMessage = "";


    private void Start()
    {
        InitializeBattle();
    }


    // 初始化当前关卡
    private void InitializeBattle()
    {
        // 获取备战页面传递的关卡数据
        currentStage =
            AdventureSession.SelectedStage;

        // 直接运行测试场景时不启用关卡结算
        if (currentStage == null)
        {
            Debug.Log(
                "Running in battle test mode."
            );

            return;
        }

        // 检查必要引用
        if (playerHealth == null
            || progression == null
            || saveManager == null
            || stageDatabase == null
            || enemiesRoot == null)
        {
            Debug.LogError(
                "StageBattleController: Missing references."
            );

            return;
        }

        // 记录战斗开始时的角色等级
        startingLevel =
            progression.CurrentLevel;


        // 统计全部配置好的关卡敌人
        // 包含尚未激活的区域与波次
        Health[] enemies =
            enemiesRoot.GetComponentsInChildren<Health>(true);

        totalEnemies = 0;
        defeatedEnemies = 0;

        // 使用统一接口登记初始敌人
        foreach (Health enemy in enemies)
        {
            RegisterEnemy(enemy);
        }

        // 允许初始没有怪物的动态刷新关卡
        // 但必须存在必要区域目标
        if (totalEnemies == 0 &&
            GetRequiredRegionCount() == 0)
        {
            Debug.LogError(
                "No valid stage objectives found."
            );

            return;
        }

        isReady = true;

        Debug.Log(
            $"Stage Started | " +
            $"{currentStage.stageId} | " +
            $"Enemies: {totalEnemies}"
        );
    }

    // 登记需要参与关卡通关判定的敌人
    public bool RegisterEnemy(Health enemy)
    {
        if (state != BattleState.Fighting ||
            enemy == null ||
            enemy == playerHealth ||
            enemy.IsDead ||
            trackedEnemies.Contains(enemy))
        {
            return false;
        }

        trackedEnemies.Add(enemy);

        // 监听新敌人的死亡事件
        enemy.OnDeath += HandleEnemyDeath;

        // 更新当前关卡敌人总数
        totalEnemies++;

        return true;
    }

    // 获取当前区域推进目标
    private string GetRegionObjectiveText()
    {
        if (stageRegions == null)
            return "";

        // 优先显示正在进行的必要区域
        foreach (StageRegionTrigger region
            in stageRegions)
        {
            if (region != null &&
                region.RequiredForVictory &&
                region.IsActive)
            {
                return $"Clear {region.RegionName}";
            }
        }

        // 提示下一个尚未完成的必要区域
        foreach (StageRegionTrigger region
            in stageRegions)
        {
            if (region != null &&
                region.RequiredForVictory &&
                !region.IsCompleted)
            {
                return $"Proceed to {region.RegionName}";
            }
        }

        return "All required regions completed";
    }

    // 获取必须完成的区域数量
    private int GetRequiredRegionCount()
    {
        int count = 0;

        if (stageRegions == null)
            return count;

        foreach (StageRegionTrigger region
            in stageRegions)
        {
            if (region != null &&
                region.RequiredForVictory)
            {
                count++;
            }
        }

        return count;
    }


    // 获取已经完成的必要区域数量
    private int GetCompletedRequiredRegionCount()
    {
        int count = 0;

        if (stageRegions == null)
            return count;

        foreach (StageRegionTrigger region
            in stageRegions)
        {
            if (region != null &&
                region.RequiredForVictory &&
                region.IsCompleted)
            {
                count++;
            }
        }

        return count;
    }


    // 检查必要区域是否全部完成
    private bool AreRequiredRegionsCompleted()
    {
        if (stageRegions == null)
            return true;

        foreach (StageRegionTrigger region
            in stageRegions)
        {
            // 配置中存在空引用时不允许提前通关
            if (region == null)
                return false;

            if (region.RequiredForVictory &&
                !region.IsCompleted)
            {
                return false;
            }
        }

        return true;
    }


    // 目标敌人死亡时更新关卡进度
    private void HandleEnemyDeath()
    {
        if (!isReady
            || state != BattleState.Fighting)
        {
            return;
        }

        defeatedEnemies++;

        Debug.Log(
            $"Stage Progress: " +
            $"{defeatedEnemies}/{totalEnemies}"
        );
    }


    private void Update()
    {
        if (!isReady ||
            state != BattleState.Fighting)
        {
            return;
        }

        // 检测 ESC 暂停输入
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null &&
            keyboard.escapeKey.wasPressedThisFrame)
        {
            if (manuallyPaused)
            {
                // 在操作说明页面时优先返回暂停菜单
                if (showingPauseControls)
                {
                    showingPauseControls = false;
                }
                else
                {
                    ResumeManualPause();
                }
            }
            else
            {
                TryManualPause();
            }
        }

        // 暂停期间不记录战斗时间
        if (manuallyPaused ||
            Time.timeScale <= 0f)
        {
            return;
        }

        battleDuration += Time.deltaTime;
    }


    private void LateUpdate()
    {
        if (!isReady
            || state != BattleState.Fighting)
        {
            return;
        }

        // 等待残响奖励处理完成
        if (progression.PendingEchoRewards > 0
            || Time.timeScale <= 0f)
        {
            return;
        }

        // 玩家死亡优先判定失败
        if (playerHealth == null
            || playerHealth.IsDead)
        {
            FinishBattle(false);
            return;
        }

        // 所有必要区域及已登记的敌人
        // 均完成后才允许判定胜利
        if (AreRequiredRegionsCompleted() &&
            defeatedEnemies >= totalEnemies)
        {
            FinishBattle(true);
        }
    }


    // 结束当前战斗
    private void FinishBattle(bool victory)
    {
        // 防止重复触发结算
        if (state != BattleState.Fighting)
            return;

        state = victory
            ? BattleState.Victory
            : BattleState.Defeat;

        // 暂停战斗
        Time.timeScale = 0f;
        ownsPause = true;

        SaveBattleResult();

        Debug.Log(
            $"Stage Finished | " +
            $"{currentStage.stageId} | {state}"
        );
    }


    // 保存角色成长及关卡结算结果
    private void SaveBattleResult()
    {
        if (resultSaved)
            return;

        // 保留本场战斗获得的经验及残响
        if (!saveManager.SaveGame())
        {
            statusMessage =
                "Save failed. Please retry.";

            return;
        }

        // 只有胜利才写入关卡通关记录
        if (state == BattleState.Victory)
        {
            if (!progression.TryCommitStageClear(
                currentStage.stageId))
            {
                statusMessage =
                    "Failed to save stage progress.";

                return;
            }
        }

        resultSaved = true;

        statusMessage =
            "Progress saved successfully.";
    }


    // 返回关卡选择
    public void ReturnToStageSelection()
    {
        if (isTransitioning || !resultSaved)
            return;

        isTransitioning = true;

        if (!AdventureSession.OpenStageSelection())
        {
            isTransitioning = false;
            statusMessage = "Failed to open stage selection.";
        }
    }


    // 返回当前关卡的备战页面
    public void RetryStage()
    {
        if (isTransitioning || !resultSaved)
            return;

        isTransitioning = true;

        if (!AdventureSession.SelectStage(
            currentStage,
            progression.CampaignData))
        {
            isTransitioning = false;
            statusMessage = "Failed to retry stage.";
        }
    }


    // 获取当前已经解锁的下一关
    private StageDefinition GetAvailableNextStage()
    {
        if (state != BattleState.Victory
            || !resultSaved)
        {
            return null;
        }

        StageDefinition nextStage =
            stageDatabase.GetNextStage(currentStage);

        if (nextStage == null)
            return null;

        if (!StageUnlockCalculator.IsUnlocked(
            nextStage,
            progression.CampaignData))
        {
            return null;
        }

        return nextStage;
    }


    // 进入下一关的备战页面
    public void EnterNextStage()
    {
        if (isTransitioning)
            return;

        StageDefinition nextStage =
            GetAvailableNextStage();

        if (nextStage == null)
            return;

        isTransitioning = true;

        if (!AdventureSession.SelectStage(
            nextStage,
            progression.CampaignData))
        {
            isTransitioning = false;
            statusMessage = "Failed to open next stage.";
        }
    }


    private void OnDestroy()
    {
        // 清理敌人死亡事件监听
        foreach (Health enemy in trackedEnemies)
        {
            if (enemy != null)
            {
                enemy.OnDeath -= HandleEnemyDeath;
            }
        }

        // 离开结算场景后恢复游戏时间
        // 场景销毁时恢复由本控制器产生的暂停
        if (ownsPause || manuallyPaused)
        {
            Time.timeScale = 1f;
        }
    }

    // HUD主题颜色，与备战界面保持统一
    [SerializeField]
    private Font hudFont;

    private static readonly Color hudBackground =
        new Color32(25, 25, 27, 235);

    private static readonly Color hudGold =
        new Color32(164, 138, 105, 255);

    private static readonly Color hudText =
        new Color32(214, 195, 161, 255);

    private static readonly Color hudCrimson =
        new Color32(102, 50, 56, 255);

    private static readonly Color hudGreen =
        new Color32(139, 166, 126, 255);

    private static readonly Color hudMuted =
        new Color32(119, 115, 108, 255);


    // 绘制纯色UI区域
    private void DrawHUDRect(
        Rect rect,
        Color color
    )
    {
        Color oldColor = GUI.color;

        GUI.color = color;

        GUI.DrawTexture(
            rect,
            Texture2D.whiteTexture
        );

        GUI.color = oldColor;
    }


    // 绘制统一的古铜色边框
    private void DrawHUDBorder(
        Rect rect,
        Color color
    )
    {
        DrawHUDRect(
            new Rect(
                rect.x,
                rect.y,
                rect.width,
                1.5f
            ),
            color
        );

        DrawHUDRect(
            new Rect(
                rect.x,
                rect.yMax - 1.5f,
                rect.width,
                1.5f
            ),
            color
        );

        DrawHUDRect(
            new Rect(
                rect.x,
                rect.y,
                1.5f,
                rect.height
            ),
            color
        );

        DrawHUDRect(
            new Rect(
                rect.xMax - 1.5f,
                rect.y,
                1.5f,
                rect.height
            ),
            color
        );
    }


    // 区域进度及关卡情报HUD
    private void DrawBattleHUD()
    {
        Rect panelRect =
            new Rect(425, 20, 430, 112);

        DrawHUDRect(
            panelRect,
            hudBackground
        );

        DrawHUDBorder(
            panelRect,
            hudGold
        );

        GUIStyle title =
            new GUIStyle(GUI.skin.label);

        if (hudFont != null)
            title.font = hudFont;

        title.fontSize = 20;
        title.fontStyle = FontStyle.Bold;

        title.alignment =
            TextAnchor.MiddleCenter;

        title.normal.textColor = hudText;

        GUIStyle text =
            new GUIStyle(title);

        text.fontSize = 15;
        text.fontStyle = FontStyle.Normal;

        GUI.Label(
            new Rect(435, 24, 410, 27),
            currentStage.stageName,
            title
        );

        int requiredCount =
            GetRequiredRegionCount();

        int completedCount =
            GetCompletedRequiredRegionCount();

        // 根据必要区域数量自动调整节点宽度
        float nodeWidth = Mathf.Min(
            30f,
            350f / Mathf.Max(1, requiredCount)
        );

        float spacing = Mathf.Min(
            18f,
            50f / Mathf.Max(1, requiredCount)
        );

        float totalWidth =
            requiredCount * nodeWidth
            + Mathf.Max(
                0,
                requiredCount - 1
            ) * spacing;

        float startX =
            640f - totalWidth / 2f;

        int index = 0;

        if (stageRegions != null)
        {
            foreach (
                StageRegionTrigger region
                in stageRegions
            )
            {
                if (region == null ||
                    !region.RequiredForVictory)
                {
                    continue;
                }

                float x =
                    startX +
                    index * (nodeWidth + spacing);

                Rect nodeRect = new Rect(
                    x,
                    55,
                    nodeWidth,
                    27
                );

                // 绘制区域之间的视觉连接线
                if (index > 0)
                {
                    DrawHUDRect(
                        new Rect(
                            x - spacing,
                            67,
                            spacing,
                            2
                        ),
                        hudGold
                    );
                }

                Color nodeColor =
                    new Color32(39, 36, 38, 255);

                Color borderColor = hudMuted;

                if (region.IsCompleted)
                {
                    nodeColor =
                        new Color32(42, 58, 45, 255);

                    borderColor = hudGreen;
                }
                else if (region.IsActive)
                {
                    nodeColor = hudCrimson;
                    borderColor = hudGold;
                }

                DrawHUDRect(
                    nodeRect,
                    nodeColor
                );

                DrawHUDBorder(
                    nodeRect,
                    borderColor
                );

                // 节点优先显示原有RegionId的后缀
                string regionId =
                    region.RegionId ?? "";

                int separator =
                    regionId.LastIndexOf('_');

                string nodeName =
                    separator >= 0 &&
                    separator < regionId.Length - 1
                        ? regionId.Substring(
                            separator + 1
                        )
                        : (index + 1).ToString();

                text.normal.textColor =
                    region.IsCompleted
                        ? hudGreen
                        : hudText;

                GUI.Label(
                    nodeRect,
                    nodeName,
                    text
                );

                index++;
            }
        }

        text.normal.textColor = hudText;

        GUI.Label(
            new Rect(435, 84, 410, 21),
            $"Enemies: {defeatedEnemies}/{totalEnemies}" +
            $"    Regions: {completedCount}/{requiredCount}",
            text
        );

        text.fontSize = 14;

        string objective = requiredCount > 0
            ? GetRegionObjectiveText()
            : "Eliminate all enemies";

        GUI.Label(
            new Rect(435, 105, 410, 23),
            objective,
            text
        );
    }

    // 绘制临时关卡目标及结算界面
    private void OnGUI()
    {
        if (!isReady)
            return;

        float scale = Mathf.Min(
            Screen.width / 1280f,
            Screen.height / 720f
        );

        Matrix4x4 oldMatrix = GUI.matrix;
        int oldDepth = GUI.depth;

        GUI.matrix = Matrix4x4.TRS(
            new Vector3(
                (Screen.width - 1280f * scale) / 2f,
                (Screen.height - 720f * scale) / 2f,
                0f
            ),
            Quaternion.identity,
            new Vector3(scale, scale, 1f)
        );

        GUI.depth = -100;

        GUIStyle titleStyle =
            new GUIStyle(GUI.skin.label);

        titleStyle.fontSize = 34;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment =
            TextAnchor.MiddleCenter;

        GUIStyle textStyle =
            new GUIStyle(GUI.skin.label);

        textStyle.fontSize = 18;
        textStyle.alignment =
            TextAnchor.MiddleCenter;

        // 战斗进行中显示击杀目标
        // 战斗进行中显示正式关卡进度HUD
        if (state == BattleState.Fighting)
        {
            // 残响选择期间不绘制关卡目标HUD
            // 防止IMGUI遮挡残响选择界面的标题
            if (progression.PendingEchoRewards == 0)
            {
                DrawBattleHUD();
            }

            if (manuallyPaused)
            {
                DrawPauseMenu();
            }
            else if (Time.timeScale > 0f &&
                     progression.PendingEchoRewards == 0)
            {
                DrawPauseButton();
            }

            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;

            return;
        }

        // 绘制正式布局的战斗结算面板
        DrawBattleResultPanel();

        GUI.enabled = true;
        GUI.matrix = oldMatrix;
        GUI.depth = oldDepth;
    }

    // 检查当前是否允许手动暂停
    private bool CanManualPause()
    {
        return isReady &&
            state == BattleState.Fighting &&
            !isTransitioning &&
            !manuallyPaused &&
            playerHealth != null &&
            !playerHealth.IsDead &&
            progression != null &&
            progression.PendingEchoRewards == 0 &&
            Time.timeScale > 0f;
    }


    // 手动暂停战斗
    private void TryManualPause()
    {
        if (!CanManualPause())
            return;

        manuallyPaused = true;

        showingPauseControls = false;

        Time.timeScale = 0f;
    }


    // 恢复手动暂停
    private void ResumeManualPause()
    {
        // 只能恢复由本菜单产生的暂停
        if (!manuallyPaused)
            return;

        manuallyPaused = false;

        showingPauseControls = false;

        // 不解除结算系统或残响系统的暂停
        if (state == BattleState.Fighting &&
            !ownsPause &&
            progression != null &&
            progression.PendingEchoRewards == 0)
        {
            Time.timeScale = 1f;
        }
    }


    // 绘制右下角暂停按钮
    private void DrawPauseButton()
    {
        if (DrawResultButton(
            new Rect(1110, 648, 140, 42),
            "II  PAUSE",
            false,
            CanManualPause()))
        {
            TryManualPause();
        }
    }


    // 绘制暂停菜单
    private void DrawPauseMenu()
    {
        Color panelColor =
            new Color32(25, 25, 27, 255);

        Color borderColor =
            new Color32(152, 125, 93, 255);

        Color textColor =
            new Color32(214, 195, 161, 255);

        Color mutedColor =
            new Color32(170, 154, 128, 255);

        Color crimsonColor =
            new Color32(164, 77, 80, 255);

        // 背景遮罩
        DrawResultRect(
            new Rect(0, 0, 1280, 720),
            new Color(0f, 0f, 0f, 0.72f)
        );

        // 主面板
        DrawResultFrame(
            new Rect(400, 70, 480, 580),
            panelColor,
            borderColor
        );

        DrawResultFrame(
            new Rect(410, 80, 460, 560),
            panelColor,
            new Color32(81, 72, 60, 255)
        );

        // 游戏名称
        DrawResultLabel(
            new Rect(430, 100, 420, 32),
            "C R I M S O N   E C H O",
            18,
            crimsonColor,
            true
        );

        // 暂停标题
        DrawResultLabel(
            new Rect(430, 140, 420, 65),
            showingPauseControls
                ? "C O N T R O L S"
                : "P A U S E D",
            38,
            textColor,
            true
        );

        // 分隔线
        DrawResultRect(
            new Rect(445, 218, 390, 2),
            borderColor
        );

        // 查看操作说明
        if (showingPauseControls)
        {
            DrawPauseControls();

            return;
        }

        // 当前关卡名称
        DrawResultLabel(
            new Rect(430, 235, 420, 42),
            currentStage.stageName,
            24,
            textColor,
            true
        );

        // 当前关卡完成进度
        DrawResultLabel(
            new Rect(430, 280, 420, 34),
            $"Enemies: {defeatedEnemies}/{totalEnemies}" +
            $"    Regions: " +
            $"{GetCompletedRequiredRegionCount()}/" +
            $"{GetRequiredRegionCount()}",
            18,
            mutedColor
        );

        // 继续游戏
        if (DrawResultButton(
            new Rect(445, 335, 390, 60),
            "RESUME GAME",
            true,
            true))
        {
            ResumeManualPause();
        }

        // 查看操作说明
        if (DrawResultButton(
            new Rect(445, 410, 390, 60),
            "CONTROLS",
            false,
            true))
        {
            showingPauseControls = true;
        }

        // 预留设置菜单
        DrawResultButton(
            new Rect(445, 485, 390, 60),
            "SETTINGS - COMING SOON",
            false,
            false
        );

        DrawResultRect(
            new Rect(445, 570, 390, 1),
            borderColor
        );

        DrawResultLabel(
            new Rect(430, 585, 420, 32),
            "Press ESC to resume",
            16,
            mutedColor
        );
    }


    // 绘制游戏操作说明
    private void DrawPauseControls()
    {
        Color textColor =
            new Color32(214, 195, 161, 255);

        Color mutedColor =
            new Color32(170, 154, 128, 255);

        DrawResultLabel(
            new Rect(445, 240, 390, 42),
            "W / A / S / D     -     MOVE",
            20,
            textColor
        );

        DrawResultLabel(
            new Rect(445, 290, 390, 42),
            "MOUSE     -     AIM",
            20,
            textColor
        );

        DrawResultLabel(
            new Rect(445, 340, 390, 42),
            "LMB     -     ATTACK",
            20,
            textColor
        );

        DrawResultLabel(
            new Rect(445, 390, 390, 42),
            "SPACE     -     DASH",
            20,
            textColor
        );

        DrawResultLabel(
            new Rect(445, 440, 390, 42),
            "ESC     -     PAUSE",
            20,
            textColor
        );

        DrawResultLabel(
            new Rect(445, 488, 390, 32),
            "Class skills will be enabled later.",
            15,
            mutedColor
        );

        if (DrawResultButton(
            new Rect(445, 550, 390, 60),
            "BACK",
            false,
            true))
        {
            showingPauseControls = false;
        }
    }

    // 绘制战斗结算界面
    private void DrawBattleResultPanel()
    {
        bool victory =
            state == BattleState.Victory;

        Color panelColor =
            new Color32(25, 25, 27, 255);

        Color cardColor =
            new Color32(36, 34, 35, 255);

        Color borderColor =
            new Color32(152, 125, 93, 255);

        Color textColor =
            new Color32(214, 195, 161, 255);

        Color mutedColor =
            new Color32(170, 154, 128, 255);

        Color titleColor = victory
            ? new Color32(214, 190, 145, 255)
            : new Color32(172, 76, 80, 255);

        // 背景遮罩
        DrawResultRect(
            new Rect(0, 0, 1280, 720),
            new Color(0f, 0f, 0f, 0.72f)
        );

        // 结算主面板
        DrawResultFrame(
            new Rect(270, 48, 740, 624),
            panelColor,
            borderColor
        );

        DrawResultFrame(
            new Rect(280, 58, 720, 604),
            panelColor,
            new Color32(81, 72, 60, 255)
        );

        // 主标题
        DrawResultLabel(
            new Rect(300, 88, 680, 70),
            victory ? "V I C T O R Y" : "D E F E A T",
            46,
            titleColor,
            true
        );

        DrawResultLabel(
            new Rect(300, 158, 680, 30),
            victory
                ? "STAGE COMPLETED"
                : "BATTLE FAILED",
            17,
            mutedColor
        );

        DrawResultRect(
            new Rect(320, 202, 640, 2),
            borderColor
        );

        // 关卡名称
        DrawResultLabel(
            new Rect(310, 218, 660, 44),
            currentStage.stageName.ToUpperInvariant(),
            28,
            textColor,
            true
        );

        DrawResultLabel(
            new Rect(310, 264, 660, 28),
            $"CHAPTER {currentStage.chapterNumber:D2}" +
            $"  -  STAGE {currentStage.stageNumber:D2}",
            16,
            mutedColor
        );

        // 将战斗时间转换为分钟和秒
        int minutes =
            Mathf.FloorToInt(battleDuration / 60f);

        int seconds =
            Mathf.FloorToInt(battleDuration % 60f);

        // 三个战斗统计卡片
        DrawResultStatCard(
            new Rect(320, 310, 200, 104),
            "ENEMIES DEFEATED",
            $"{defeatedEnemies} / {totalEnemies}",
            cardColor,
            borderColor,
            mutedColor,
            textColor
        );

        DrawResultStatCard(
            new Rect(540, 310, 200, 104),
            "BATTLE TIME",
            $"{minutes:D2}:{seconds:D2}",
            cardColor,
            borderColor,
            mutedColor,
            textColor
        );

        DrawResultStatCard(
            new Rect(760, 310, 200, 104),
            "REGIONS CLEARED",
            $"{GetCompletedRequiredRegionCount()} / " +
            $"{GetRequiredRegionCount()}",
            cardColor,
            borderColor,
            mutedColor,
            textColor
        );

        // 角色等级成长
        DrawResultFrame(
            new Rect(320, 430, 640, 58),
            cardColor,
            borderColor
        );

        DrawResultLabel(
            new Rect(335, 438, 270, 42),
            "CHARACTER LEVEL",
            18,
            mutedColor
        );

        DrawResultLabel(
            new Rect(610, 438, 335, 42),
            $"Lv.{startingLevel}  >  " +
            $"Lv.{progression.CurrentLevel}",
            26,
            textColor,
            true
        );

        // 保存结果提示
        Color saveColor = resultSaved
            ? new Color32(151, 167, 120, 255)
            : new Color32(190, 120, 95, 255);

        DrawResultLabel(
            new Rect(320, 502, 640, 40),
            statusMessage,
            18,
            saveColor
        );

        DrawResultRect(
            new Rect(320, 550, 640, 1),
            borderColor
        );

        // 保存失败时允许重新保存
        if (!resultSaved)
        {
            if (DrawResultButton(
                new Rect(490, 574, 300, 54),
                "RETRY SAVE",
                true,
                !isTransitioning))
            {
                SaveBattleResult();
            }

            return;
        }

        // 返回世界地图
        if (DrawResultButton(
            new Rect(320, 574, 200, 54),
            "WORLD MAP",
            false,
            !isTransitioning))
        {
            ReturnToStageSelection();
        }

        // 重新挑战当前关卡
        if (DrawResultButton(
            new Rect(540, 574, 200, 54),
            "RETRY STAGE",
            false,
            !isTransitioning))
        {
            RetryStage();
        }

        // 胜利且存在已解锁下一关时才允许进入
        bool canEnterNext =
            !isTransitioning &&
            GetAvailableNextStage() != null;

        if (DrawResultButton(
            new Rect(760, 574, 200, 54),
            "NEXT STAGE",
            true,
            canEnterNext))
        {
            EnterNextStage();
        }
    }


    // 绘制纯色矩形
    private void DrawResultRect(
        Rect rect,
        Color color)
    {
        Color oldColor = GUI.color;

        GUI.color = color;

        GUI.DrawTexture(
            rect,
            Texture2D.whiteTexture
        );

        GUI.color = oldColor;
    }


    // 绘制带古铜色边框的面板
    private void DrawResultFrame(
        Rect rect,
        Color background,
        Color border)
    {
        DrawResultRect(rect, border);

        DrawResultRect(
            new Rect(
                rect.x + 2,
                rect.y + 2,
                rect.width - 4,
                rect.height - 4
            ),
            background
        );
    }


    // 绘制统一风格的结算文字
    private void DrawResultLabel(
        Rect rect,
        string content,
        int fontSize,
        Color color,
        bool bold = false)
    {
        GUIStyle style =
            new GUIStyle(GUI.skin.label);

        style.fontSize = fontSize;

        style.alignment =
            TextAnchor.MiddleCenter;

        style.fontStyle = bold
            ? FontStyle.Bold
            : FontStyle.Normal;

        style.normal.textColor = color;

        GUI.Label(rect, content, style);
    }


    // 绘制战斗统计卡片
    private void DrawResultStatCard(
        Rect rect,
        string title,
        string value,
        Color background,
        Color border,
        Color muted,
        Color text)
    {
        DrawResultFrame(
            rect,
            background,
            border
        );

        DrawResultLabel(
            new Rect(
                rect.x + 5,
                rect.y + 10,
                rect.width - 10,
                26
            ),
            title,
            14,
            muted
        );

        DrawResultLabel(
            new Rect(
                rect.x + 5,
                rect.y + 40,
                rect.width - 10,
                48
            ),
            value,
            30,
            text,
            true
        );
    }


    // 绘制结算按钮及交互状态
    private bool DrawResultButton(
        Rect rect,
        string content,
        bool primary,
        bool interactable)
    {
        Color border =
            new Color32(152, 125, 93, 255);

        Color background = primary
            ? new Color32(97, 47, 52, 255)
            : new Color32(36, 34, 35, 255);

        Color textColor =
            new Color32(214, 195, 161, 255);

        bool hovered =
            rect.Contains(Event.current.mousePosition);

        // 禁用状态
        if (!interactable)
        {
            background =
                new Color32(34, 34, 35, 255);

            border =
                new Color32(70, 67, 63, 255);

            textColor =
                new Color32(112, 108, 102, 255);
        }
        // 鼠标悬停反馈
        else if (hovered)
        {
            background = primary
                ? new Color32(125, 58, 63, 255)
                : new Color32(57, 49, 42, 255);
        }

        DrawResultFrame(
            rect,
            background,
            border
        );

        DrawResultLabel(
            rect,
            content,
            18,
            textColor,
            true
        );

        bool oldEnabled = GUI.enabled;

        GUI.enabled =
            oldEnabled && interactable;

        bool clicked = GUI.Button(
            rect,
            "",
            GUIStyle.none
        );

        GUI.enabled = oldEnabled;

        return clicked;
    }

    // 开发阶段快速测试失败结算
    [ContextMenu("Debug/Defeat Player")]
    private void DebugDefeatPlayer()
    {
        if (!Application.isPlaying
            || !isReady
            || state != BattleState.Fighting
            || Time.timeScale <= 0f)
        {
            return;
        }

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(1000000f);
        }
    }
}