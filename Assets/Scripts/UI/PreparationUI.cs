using UnityEngine;

// 独立备战页面控制器
[DisallowMultipleComponent]
public class PreparationUI : MonoBehaviour
{
    // 当前选择的关卡
    private StageDefinition selectedStage;

    // 当前角色存档
    private PlayerSaveData saveData;

    [Header("Echo Settings")]
    [SerializeField]
    private EchoDatabase echoDatabase;

    [Header("Class Definitions")]
    [SerializeField]
    private ClassDefinition[] classDefinitions;

    // 当前角色的职业配置
    private ClassDefinition currentClassDefinition;

    // 无残响时的基础属性
    private StatValues previewBaseStats;

    // 装备残响后的最终属性
    private StatValues previewFinalStats;

    // 备战阶段独立的残响配置副本
    private EchoProgressData draftEchoData;

    // 残响收藏列表滚动位置
    private Vector2 echoScrollPosition;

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

        // 检查残响数据库
        if (echoDatabase == null)
        {
            statusMessage = "Echo database is missing.";
            Debug.LogError(statusMessage);
            return;
        }

        // 创建独立的残响配置副本
        // 避免未确认的操作直接影响存档
        draftEchoData =
            saveData.echoProgressData != null
                ? saveData.echoProgressData.Clone()
                : new EchoProgressData();

        // 获取存档中对应的职业配置
        currentClassDefinition =
            FindClassDefinition(
                saveData.characterClass
            );

        if (currentClassDefinition == null)
        {
            statusMessage =
                "Class definition is missing.";

            Debug.LogError(statusMessage);
            return;
        }

        // 初始化备战属性预览
        RefreshStatPreview();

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
    // 确认备战配置并进入战斗
    public void StartBattle()
    {
        if (!isReady || isTransitioning)
            return;

        // 确认备战所需数据有效
        if (saveData == null
            || draftEchoData == null
            || selectedStage == null
            || echoDatabase == null)
        {
            statusMessage = "Invalid preparation data.";
            return;
        }

        // 再次检查关卡是否已经解锁
        if (!StageUnlockCalculator.IsUnlocked(
            selectedStage,
            campaignProgress))
        {
            statusMessage = "Selected stage is locked.";
            return;
        }

        // 检查目标战斗场景是否可用
        if (string.IsNullOrEmpty(
            selectedStage.battleSceneName)
            || !Application.CanStreamedLevelBeLoaded(
                selectedStage.battleSceneName))
        {
            statusMessage = "Battle scene is unavailable.";
            return;
        }

        // 最终验证残响携带数量
        int capacity =
            EchoLoadoutCalculator.GetSlotCapacity(
                saveData.level
            );

        if (draftEchoData.equippedEchoIds.Count > capacity)
        {
            statusMessage = "Too many equipped Echoes.";
            return;
        }

        // 创建用于最终验证的独立数据副本
        EchoProgressData verifiedData =
            draftEchoData.Clone();

        verifiedData.equippedEchoIds.Clear();

        // 逐个验证玩家选择的残响
        foreach (string echoId
            in draftEchoData.equippedEchoIds)
        {
            if (!EchoManualLoadout.TryEquip(
                echoId,
                verifiedData,
                echoDatabase,
                saveData.characterClass,
                saveData.level,
                out string errorMessage))
            {
                statusMessage = errorMessage;
                return;
            }
        }

        isTransitioning = true;

        // 保留原有残响数据
        // 防止保存失败时丢失原有配置
        EchoProgressData previousEchoData =
            saveData.echoProgressData;

        // 将通过验证的备战配置写入存档数据
        saveData.echoProgressData =
            verifiedData.Clone();

        // 保存失败时禁止进入战斗
        if (!SaveSystem.Save(saveData))
        {
            saveData.echoProgressData =
                previousEchoData;

            isTransitioning = false;

            statusMessage =
                "Failed to save Echo loadout.";

            return;
        }

        // 输出备战确认信息
        Debug.Log(
            $"Preparation Confirmed | " +
            $"Stage: {selectedStage.stageId} | " +
            $"Equipped Echoes: " +
            $"{verifiedData.equippedEchoIds.Count}"
        );

        // 输出实际保存的残响ID
        foreach (string echoId
            in verifiedData.equippedEchoIds)
        {
            Debug.Log($"Equipped Echo: {echoId}");
        }

        // 保存成功后进入战斗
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

    // 根据存档中的职业查找对应的数据资源
    private ClassDefinition FindClassDefinition(
        CharacterClass characterClass)
    {
        if (classDefinitions == null)
            return null;

        foreach (ClassDefinition definition
            in classDefinitions)
        {
            if (definition != null
                && definition.characterClass
                    == characterClass)
            {
                return definition;
            }
        }

        return null;
    }


    // 刷新备战阶段的角色属性
    private void RefreshStatPreview()
    {
        if (currentClassDefinition == null
            || saveData == null)
        {
            return;
        }

        // 计算不包含残响加成的基础属性
        previewBaseStats =
            StatCalculator.CalculateFinalStats(
                currentClassDefinition,
                saveData.level
            );

        // 计算当前备战配置的最终属性
        previewFinalStats =
            PreparationStatCalculator.Calculate(
                currentClassDefinition,
                saveData.level,
                draftEchoData,
                echoDatabase
            );
    }


    // 绘制单项属性及其变化
    private void DrawStatRow(
        string statName,
        float baseValue,
        float finalValue,
        float y,
        bool isPercentage = false)
    {
        float difference =
            finalValue - baseValue;

        string finalText = isPercentage
            ? $"{finalValue * 100f:F1}%"
            : $"{finalValue:F2}";

        string differenceText = "";

        // 仅在属性真正发生改变时显示差值
        if (Mathf.Abs(difference) > 0.0001f)
        {
            differenceText = isPercentage
                ? $"{difference * 100f:+0.0;-0.0}%"
                : $"{difference:+0.00;-0.00}";
        }

        GUIStyle labelStyle =
            new GUIStyle(GUI.skin.label);

        labelStyle.fontSize = 15;

        GUIStyle valueStyle =
            new GUIStyle(labelStyle);

        valueStyle.alignment =
            TextAnchor.MiddleRight;

        GUIStyle differenceStyle =
            new GUIStyle(labelStyle);

        differenceStyle.alignment =
            TextAnchor.MiddleRight;

        // 正向增益显示绿色
        // 负向变化显示红色
        differenceStyle.normal.textColor =
            difference >= 0f
                ? new Color(0.45f, 0.85f, 0.5f)
                : new Color(0.95f, 0.4f, 0.4f);

        GUI.Label(
            new Rect(80, y, 150, 27),
            statName,
            labelStyle
        );

        GUI.Label(
            new Rect(230, y, 75, 27),
            finalText,
            valueStyle
        );

        GUI.Label(
            new Rect(310, y, 70, 27),
            differenceText,
            differenceStyle
        );
    }

    // 左侧角色信息及实时属性预览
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

        // 显示当前职业及等级
        GUI.Label(
            new Rect(80, 190, 300, 30),
            $"{saveData.characterClass} | " +
            $"Lv.{saveData.level}",
            textStyle
        );

        GUI.Label(
            new Rect(80, 220, 300, 30),
            $"EXP: {saveData.currentExperience:F0}",
            textStyle
        );

        if (previewBaseStats == null
            || previewFinalStats == null)
        {
            return;
        }

        StatValues b = previewBaseStats;
        StatValues f = previewFinalStats;

        // 显示属性列表标题
        GUI.Label(
            new Rect(80, 255, 300, 30),
            "COMBAT ATTRIBUTES",
            textStyle
        );

        // 显示最终属性以及残响提供的增幅
        DrawStatRow(
            "Max Health",
            b.maxHealth,
            f.maxHealth,
            290
        );

        DrawStatRow(
            "Attack Power",
            b.attackPower,
            f.attackPower,
            320
        );

        DrawStatRow(
            "Defense",
            b.defense,
            f.defense,
            350
        );

        DrawStatRow(
            "Attack Speed",
            b.attackSpeed,
            f.attackSpeed,
            380
        );

        DrawStatRow(
            "Critical Rate",
            b.criticalChance,
            f.criticalChance,
            410,
            true
        );

        DrawStatRow(
            "Attack Range",
            b.attackRange,
            f.attackRange,
            440
        );

        DrawStatRow(
            "Life Steal",
            b.lifeSteal,
            f.lifeSteal,
            470,
            true
        );

        DrawStatRow(
            "Damage Reduction",
            b.damageReduction,
            f.damageReduction,
            500,
            true
        );

        DrawStatRow(
            "Skill CDR",
            b.skillCooldownReduction,
            f.skillCooldownReduction,
            530,
            true
        );

        DrawStatRow(
            "Max Mana",
            b.maxMana,
            f.maxMana,
            560
        );
    }

    // 中间残响配置区域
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

        // 当前等级对应的残响携带上限
        int capacity =
            EchoLoadoutCalculator.GetSlotCapacity(
                saveData.level
            );

        GUI.Label(
            new Rect(440, 185, 370, 35),
            $"Equipped: " +
            $"{draftEchoData.equippedEchoIds.Count}" +
            $" / {capacity}",
            textStyle
        );

        // 显示当前携带槽位
        for (int i = 0; i < 5; i++)
        {
            Rect slotRect = new Rect(
                440 + i * 72,
                225,
                65,
                65
            );

            // 尚未解锁的槽位
            if (i >= capacity)
            {
                GUI.Box(slotRect, "LOCKED");
                continue;
            }

            // 已解锁但未装备残响
            if (i >= draftEchoData.equippedEchoIds.Count)
            {
                GUI.Box(slotRect, "EMPTY");
                continue;
            }

            string echoId =
                draftEchoData.equippedEchoIds[i];

            EchoDefinition echo =
                echoDatabase.GetEchoById(echoId);

            string slotName = echo != null
                ? echo.englishName
                : "Unknown";

            // 点击已装备残响进行卸下
            GUIStyle slotStyle =
                new GUIStyle(GUI.skin.button);

            slotStyle.wordWrap = true;
            slotStyle.fontSize = 11;

            if (GUI.Button(
                slotRect,
                slotName,
                slotStyle))
            {
                EchoManualLoadout.TryUnequip(
                    echoId,
                    draftEchoData,
                    out statusMessage
                );

                // 卸下残响后立即刷新角色属性
                RefreshStatPreview();

                // 避免本次GUI继续使用旧的槽位数据
                GUIUtility.ExitGUI();
            }
        }

        GUI.Label(
            new Rect(440, 300, 370, 30),
            "OWNED ECHOES",
            textStyle
        );

        // 显示玩家拥有的全部残响
        int ownedCount =
            draftEchoData.ownedEchoIds.Count;

        if (ownedCount == 0)
        {
            GUI.Label(
                new Rect(440, 340, 370, 50),
                "No Echoes acquired yet.",
                textStyle
            );

            return;
        }

        // 根据收藏数量计算滚动区域高度
        float contentHeight =
            Mathf.Max(220f, ownedCount * 48f);

        echoScrollPosition = GUI.BeginScrollView(
            new Rect(440, 340, 370, 235),
            echoScrollPosition,
            new Rect(0, 0, 345, contentHeight)
        );

        for (int i = 0; i < ownedCount; i++)
        {
            string echoId =
                draftEchoData.ownedEchoIds[i];

            EchoDefinition echo =
                echoDatabase.GetEchoById(echoId);

            if (echo == null)
                continue;

            float y = i * 48f;

            bool isEquipped =
                draftEchoData.equippedEchoIds
                    .Contains(echoId);

            // 显示残响名称
            GUI.Label(
                new Rect(0, y, 245, 24),
                echo.englishName
            );

            // 显示稀有度和阶级
            GUI.Label(
                new Rect(0, y + 20, 245, 20),
                $"{echo.rarity} | Tier {echo.tier}"
            );

            // 根据装备状态显示对应按钮
            if (GUI.Button(
                new Rect(250, y + 4, 90, 34),
                isEquipped ? "REMOVE" : "EQUIP"))
            {
                bool success;

                if (isEquipped)
                {
                    success = EchoManualLoadout.TryUnequip(
                        echoId,
                        draftEchoData,
                        out statusMessage
                    );
                }
                else
                {
                    success = EchoManualLoadout.TryEquip(
                        echoId,
                        draftEchoData,
                        echoDatabase,
                        saveData.characterClass,
                        saveData.level,
                        out statusMessage
                    );
                }

                // 只有成功改变残响配置时
                // 才重新计算备战属性
                if (success)
                {
                    RefreshStatPreview();
                }

            }
        }

        GUI.EndScrollView();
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