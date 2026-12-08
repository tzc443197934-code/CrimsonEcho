using System.Collections.Generic;
using UnityEngine;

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

        // 只统计Enemies父物体下的有效敌人
        Health[] enemies =
            enemiesRoot.GetComponentsInChildren<Health>();

        foreach (Health enemy in enemies)
        {
            if (enemy == null
                || enemy == playerHealth
                || enemy.IsDead
                || trackedEnemies.Contains(enemy))
            {
                continue;
            }

            trackedEnemies.Add(enemy);

            // 监听现有的敌人死亡事件
            enemy.OnDeath += HandleEnemyDeath;
        }

        totalEnemies =
            trackedEnemies.Count;

        // 防止空关卡自动判定胜利
        if (totalEnemies == 0)
        {
            Debug.LogError(
                "No valid stage enemies found."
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
        if (!isReady
            || state != BattleState.Fighting)
        {
            return;
        }

        // 记录实际战斗时间，不包含暂停时间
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

        // 全部目标敌人死亡后判定胜利
        if (defeatedEnemies >= totalEnemies)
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
        if (ownsPause)
            Time.timeScale = 1f;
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
        if (state == BattleState.Fighting)
        {
            GUI.Box(
                new Rect(440, 20, 400, 75),
                ""
            );

            GUI.Label(
                new Rect(450, 24, 380, 30),
                currentStage.stageName,
                textStyle
            );

            GUI.Label(
                new Rect(450, 54, 380, 30),
                $"Enemies Defeated: " +
                $"{defeatedEnemies}/{totalEnemies}",
                textStyle
            );

            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;

            return;
        }

        // 战斗结算面板
        GUI.Box(
            new Rect(290, 125, 700, 470),
            ""
        );

        // 胜利使用金色，失败使用红色
        titleStyle.normal.textColor =
            state == BattleState.Victory
                ? new Color(0.9f, 0.75f, 0.4f)
                : new Color(0.9f, 0.35f, 0.35f);

        GUI.Label(
            new Rect(310, 145, 660, 65),
            state == BattleState.Victory
                ? "VICTORY"
                : "DEFEAT",
            titleStyle
        );

        GUI.Label(
            new Rect(320, 215, 640, 35),
            currentStage.stageName,
            textStyle
        );

        GUI.Label(
            new Rect(320, 265, 640, 35),
            $"Enemies Defeated: " +
            $"{defeatedEnemies}/{totalEnemies}",
            textStyle
        );

        GUI.Label(
            new Rect(320, 305, 640, 35),
            $"Battle Time: {battleDuration:F1}s",
            textStyle
        );

        GUI.Label(
            new Rect(320, 345, 640, 35),
            $"Level: {startingLevel} -> " +
            $"{progression.CurrentLevel}",
            textStyle
        );

        GUI.Label(
            new Rect(320, 395, 640, 35),
            statusMessage,
            textStyle
        );

        // 保存失败时允许重试
        if (!resultSaved)
        {
            if (GUI.Button(
                new Rect(500, 465, 280, 50),
                "RETRY SAVE"))
            {
                SaveBattleResult();
            }

            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;

            return;
        }

        GUI.enabled = !isTransitioning;

        if (GUI.Button(
            new Rect(320, 455, 200, 75),
            "STAGE SELECTION"))
        {
            ReturnToStageSelection();
        }

        if (GUI.Button(
            new Rect(540, 455, 200, 75),
            "RETRY STAGE"))
        {
            RetryStage();
        }

        // 下一关尚未解锁或战斗失败时禁用按钮
        GUI.enabled =
            !isTransitioning
            && GetAvailableNextStage() != null;

        if (GUI.Button(
            new Rect(760, 455, 200, 75),
            "NEXT STAGE"))
        {
            EnterNextStage();
        }

        GUI.enabled = true;
        GUI.matrix = oldMatrix;
        GUI.depth = oldDepth;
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