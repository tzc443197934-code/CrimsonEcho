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


    // 绘制Sprite图标，支持从图标图集中读取单个图标
    private void DrawEchoSprite(Rect rect, Sprite sprite)
    {
        if (sprite == null)
            return;

        Texture2D texture = sprite.texture;
        Rect source = sprite.textureRect;

        // 计算当前Sprite所在的纹理区域
        Rect uv = new Rect(
            source.x / texture.width,
            source.y / texture.height,
            source.width / texture.width,
            source.height / texture.height
        );

        // 保持原始图标比例
        float scale = Mathf.Min(
            rect.width / source.width,
            rect.height / source.height
        );

        float width = source.width * scale;
        float height = source.height * scale;

        Rect target = new Rect(
            rect.center.x - width / 2f,
            rect.center.y - height / 2f,
            width,
            height
        );

        GUI.DrawTextureWithTexCoords(
            target,
            texture,
            uv,
            true
        );
    }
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


    [Header("Pixel UI Appearance")]
    [SerializeField] private Font pixelFont;
    [SerializeField] private Texture2D panelFrame;
    [SerializeField] private Texture2D buttonFrame;
    [SerializeField] private Sprite lockedIcon;
    [SerializeField] private Texture2D warriorPortrait;
    [SerializeField] private Texture2D archerPortrait;
    [SerializeField] private Texture2D magePortrait;
    [SerializeField] private StageArtwork[] stageArtworks;
    [SerializeField] private EchoArtwork[] echoArtworks;

    [System.Serializable]
    private class StageArtwork
    {
        public StageDefinition stage;
        public Texture2D image;
    }

    [System.Serializable]
    private class EchoArtwork
    {
        public string echoId;
        public Texture2D icon;
        [TextArea] public string effectDescription;
    }

    private static readonly Color Background = new Color32(25, 25, 27, 255);
    private static readonly Color Panel = new Color32(32, 30, 32, 255);
    private static readonly Color Gold = new Color32(164, 138, 105, 255);
    private static readonly Color Ink = new Color32(214, 195, 161, 255);
    private static readonly Color Crimson = new Color32(102, 50, 56, 255);
    private static readonly Color Muted = new Color32(147, 141, 132, 255);
    private static readonly Color Green = new Color32(139, 166, 126, 255);
    private GUIStyle label;
    private GUIStyle invisibleButton;
    private string inspectedEchoId;
    private bool showStats;
    private Vector2 stageScroll;
    private Vector2 detailScroll;

    private void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0f) return;
        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color;
        Color content = GUI.contentColor;
        Color background = GUI.backgroundColor;
        bool enabled = GUI.enabled;
        try
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
            GUI.enabled = true;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Background);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 1280 * scale) / 2,
                    (Screen.height - 720 * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label);
                if (pixelFont != null) label.font = pixelFont;
                invisibleButton = new GUIStyle(GUIStyle.none);
            }

            Text(new Rect(30, 9, 305, 48), "CRIMSON ECHO", 30, Crimson, true);
            Fill(new Rect(350, 11, 2, 36), Gold);
            Text(new Rect(378, 9, 360, 48), "PREPARATION", 32, Ink, true);
            Fill(new Rect(755, 29, 490, 2), Gold);
            Fill(new Rect(6, 62, 1268, 2), Gold);

            bool modal = showStats || inspectedEchoId != null;
            GUI.enabled = !modal && !isTransitioning;
            if (isReady)
            {
                DrawCharacterPanel();
                DrawEchoPanel();
                DrawStagePanel();
            }
            if (Button(new Rect(12, 650, 245, 48), "BACK TO MAP"))
                ReturnToStageSelection();
            Text(new Rect(270, 632, 590, 70), statusMessage, 16, Ink, false,
                TextAnchor.MiddleLeft, true);
            if (Button(new Rect(877, 635, 391, 67), "START BATTLE", isReady, true, 28))
                StartBattle();

            GUI.enabled = !isTransitioning;
            if (showStats) DrawStatsModal();
            else if (inspectedEchoId != null) DrawEchoModal();
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.color = color;
            GUI.contentColor = content;
            GUI.backgroundColor = background;
            GUI.enabled = enabled;
        }
    }

    private void Fill(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // 像素切角边框；正式纹理可通过 Inspector 更换
    private void Frame(Rect r, Color color, Texture2D texture = null)
    {
        if (texture != null)
        {
            GUI.DrawTexture(r, texture, ScaleMode.StretchToFill);
            return;
        }
        const float corner = 3;
        Fill(new Rect(r.x + corner, r.y, r.width - corner * 2, 2), color);
        Fill(new Rect(r.x + corner, r.yMax - 2, r.width - corner * 2, 2), color);
        Fill(new Rect(r.x, r.y + corner, 2, r.height - corner * 2), color);
        Fill(new Rect(r.xMax - 2, r.y + corner, 2, r.height - corner * 2), color);
        Fill(new Rect(r.x + 2, r.y + 2, 2, 2), color);
        Fill(new Rect(r.xMax - 4, r.y + 2, 2, 2), color);
        Fill(new Rect(r.x + 2, r.yMax - 4, 2, 2), color);
        Fill(new Rect(r.xMax - 4, r.yMax - 4, 2, 2), color);
    }

    private void Text(Rect r, string value, int size, Color color, bool bold = false,
        TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
    {
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = align;
        label.wordWrap = wrap;
        label.clipping = TextClipping.Clip;
        label.normal.textColor = color;
        GUI.Label(r, value ?? "", label);
    }

    private bool Button(Rect r, string caption, bool available = true,
        bool accent = false, int size = 18)
    {
        bool old = GUI.enabled;
        bool active = old && available && !isTransitioning;
        bool hover = active && r.Contains(Event.current.mousePosition);
        Fill(r, active && (accent || hover) ? Crimson : Panel);
        Frame(r, active ? Gold : Muted, buttonFrame);
        GUI.enabled = active;
        bool clicked = GUI.Button(r, GUIContent.none, invisibleButton);
        GUI.enabled = old;
        Text(r, caption, size, active ? Ink : Muted, true, TextAnchor.MiddleCenter);
        return active && clicked;
    }

    private void DrawCharacterPanel()
    {
        Rect panel = new Rect(9, 78, 310, 538);
        Fill(panel, Panel);
        Frame(panel, Gold, panelFrame);
        Rect portrait = new Rect(13, 82, 302, 377);
        Texture2D image = saveData.characterClass == CharacterClass.Warrior
            ? warriorPortrait : saveData.characterClass == CharacterClass.Archer
                ? archerPortrait : magePortrait;
        Fill(portrait, new Color32(43, 41, 43, 255));
        if (image != null) GUI.DrawTexture(portrait, image, ScaleMode.ScaleAndCrop);
        else Text(portrait, saveData.characterClass + "\nCHARACTER PORTRAIT", 20, Muted,
            true, TextAnchor.MiddleCenter, true);

        Text(new Rect(23, 462, 282, 32), $"Lv. {saveData.level}  |  {saveData.characterClass}",
            21, Ink, true);
        if (previewBaseStats != null && previewFinalStats != null)
        {
            StatRow("HP", previewBaseStats.maxHealth, previewFinalStats.maxHealth, 496, false, 23, 282);
            StatRow("ATK", previewBaseStats.attackPower, previewFinalStats.attackPower, 522, false, 23, 282);
            StatRow("DEF", previewBaseStats.defense, previewFinalStats.defense, 548, false, 23, 282);
        }
        if (Button(new Rect(23, 580, 282, 28), "ATTRIBUTE DETAILS", true, false, 14))
            showStats = true;
    }

    private void StatRow(string title, float baseValue, float finalValue, float y,
        bool percent, float x, float width)
    {
        float d = finalValue - baseValue;
        string value = percent ? $"{finalValue * 100:F1}%" : $"{finalValue:F2}";
        string change = Mathf.Abs(d) <= .0001f ? "" :
            percent ? $"{d * 100:+0.0;-0.0}%" : $"{d:+0.00;-0.00}";
        Fill(new Rect(x, y, width, 1), new Color(Gold.r, Gold.g, Gold.b, .5f));
        Text(new Rect(x + 5, y + 1, width * .44f, 25), title, 17, Ink);
        Text(new Rect(x + width * .42f, y + 1, width * .31f, 25), value, 17, Ink,
            false, TextAnchor.MiddleRight);
        Text(new Rect(x + width * .74f, y + 1, width * .25f, 25), change, 15,
            d >= 0 ? Green : new Color32(204, 105, 105, 255), false, TextAnchor.MiddleRight);
    }

    private EchoArtwork GetEchoArt(string id)
    {
        if (echoArtworks != null)
            foreach (EchoArtwork art in echoArtworks)
                if (art != null && art.echoId == id) return art;
        return null;
    }

    private Color RarityColor(EchoDefinition echo)
    {
        if (echo == null) return Muted;
        // 使用现有枚举名称，不新增或修改稀有度枚举
        switch (echo.rarity.ToString().ToLowerInvariant())
        {
            case "common": return Muted;
            case "uncommon": return Green;
            case "rare": return new Color32(116, 153, 198, 255);
            case "epic": return new Color32(168, 130, 190, 255);
            case "legendary": return new Color32(219, 170, 95, 255);
            default: return Gold;
        }
    }

    private void DrawEchoPanel()
    {
        Rect panel = new Rect(327, 78, 502, 538);
        Fill(panel, Panel);
        Frame(panel, Gold, panelFrame);
        int capacity = EchoLoadoutCalculator.GetSlotCapacity(saveData.level);
        Text(new Rect(340, 95, 475, 36), "ECHO SLOTS", 26, Ink, true, TextAnchor.MiddleCenter);
        Text(new Rect(340, 132, 475, 22),
            $"{draftEchoData.equippedEchoIds.Count} / {capacity} EQUIPPED", 15, Muted,
            false, TextAnchor.MiddleCenter);

        int displayed = Mathf.Max(5, capacity, draftEchoData.equippedEchoIds.Count);
        float slotWidth = Mathf.Min(87, 470f / displayed - 7);
        for (int i = 0; i < displayed; i++)
        {
            Rect r = new Rect(342 + i * (slotWidth + 7), 157, slotWidth, slotWidth + 7);
            if (i >= capacity)
            {
                Fill(r, Background);
                Frame(r, Muted);
                if (lockedIcon != null)
                    DrawEchoSprite(
                        new Rect(
                            r.x + 12,
                            r.y + 12,
                            r.width - 24,
                            r.height - 24
                        ),
                        lockedIcon
                    );
                else Text(r, "LOCKED", 13, Muted, true, TextAnchor.MiddleCenter);
            }
            else if (i >= draftEchoData.equippedEchoIds.Count)
            {
                Fill(r, Background);
                Frame(r, Gold);
                Text(r, "EMPTY", 14, Muted, false, TextAnchor.MiddleCenter);
            }
            else
            {
                string id = draftEchoData.equippedEchoIds[i];
                if (EchoTile(r, id, false)) inspectedEchoId = id;
            }
        }

        Text(new Rect(340, 281, 475, 42), "AVAILABLE ECHOES", 24, Ink, true, TextAnchor.MiddleCenter);
        int count = draftEchoData.ownedEchoIds.Count;
        if (count == 0)
        {
            Text(new Rect(345, 360, 465, 50), "No Echoes acquired yet.", 18, Muted,
                false, TextAnchor.MiddleCenter);
            return;
        }
        float contentHeight = Mathf.Max(270, Mathf.CeilToInt(count / 4f) * 126f);
        echoScrollPosition = GUI.BeginScrollView(new Rect(343, 331, 470, 271),
            echoScrollPosition, new Rect(0, 0, 450, contentHeight));
        string clickedId = null;
        for (int i = 0; i < count; i++)
        {
            string id = draftEchoData.ownedEchoIds[i];
            Rect r = new Rect((i % 4) * 112 + 3, (i / 4) * 126 + 3, 103, 113);
            if (EchoTile(r, id, true)) clickedId = id;
        }
        GUI.EndScrollView();
        if (clickedId != null) inspectedEchoId = clickedId;
    }

    private bool EchoTile(Rect r, string id, bool inventory)
    {
        EchoDefinition echo = echoDatabase.GetEchoById(id);
        EchoArtwork art = GetEchoArt(id);
        bool equipped = draftEchoData.equippedEchoIds.Contains(id);
        bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
        Fill(r, hover || equipped ? Crimson : Background);
        Frame(r, RarityColor(echo));
        Sprite icon = echo != null ? echo.icon : null;
        string name = echo != null ? echo.englishName : "Unknown";
        if (icon != null)
            DrawEchoSprite(
                new Rect(
                    r.x + 8,
                    r.y + 6,
                    r.width - 16,
                    r.height - 30
                ),
                icon
            );
        else
            Text(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 25), name, 15, Ink,
                true, TextAnchor.MiddleCenter, true);
        if (inventory)
            Text(new Rect(r.x + 2, r.yMax - 23, r.width - 4, 20), equipped ? "EQUIPPED" :
                echo != null ? $"TIER {echo.tier}" : "UNKNOWN", 12, equipped ? Ink : Muted,
                true, TextAnchor.MiddleCenter);
        else if (icon != null)
            Text(new Rect(r.x + 2, r.yMax - 20, r.width - 4, 18), $"T{(echo != null ? echo.tier.ToString() : "?")}", 12, Ink,
                true, TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, invisibleButton);
    }

    private void DrawStagePanel()
    {
        Rect panel = new Rect(838, 78, 433, 538);
        Fill(panel, Panel);
        Frame(panel, Gold, panelFrame);
        Rect preview = new Rect(842, 82, 425, 272);
        Fill(preview, new Color32(43, 41, 43, 255));
        Texture2D image = null;
        if (stageArtworks != null)
            foreach (StageArtwork art in stageArtworks)
                if (art != null && art.stage == selectedStage) { image = art.image; break; }
        if (image != null) GUI.DrawTexture(preview, image, ScaleMode.ScaleAndCrop);
        else Text(preview, "STAGE PREVIEW", 22, Muted, true, TextAnchor.MiddleCenter);
        Fill(new Rect(842, 354, 425, 2), Gold);
        Text(new Rect(858, 360, 394, 54), selectedStage.stageName.ToUpperInvariant(), 27, Ink,
            true, TextAnchor.MiddleLeft, true);
        Text(new Rect(858, 416, 394, 32), $"Recommended Lv. {selectedStage.recommendedLevel}", 20, Ink);
        Fill(new Rect(858, 454, 394, 2), Gold);

        GUIStyle desc = new GUIStyle(label);
        desc.fontSize = 18;
        desc.fontStyle = FontStyle.Normal;
        desc.alignment = TextAnchor.UpperLeft;
        desc.wordWrap = true;
        desc.normal.textColor = Ink;
        string description = selectedStage.description ?? "";
        float h = Mathf.Max(112, desc.CalcHeight(new GUIContent(description), 371));
        stageScroll = GUI.BeginScrollView(new Rect(858, 466, 394, 112), stageScroll,
            new Rect(0, 0, 371, h));
        GUI.Label(new Rect(0, 0, 371, h), description, desc);
        GUI.EndScrollView();
        bool cleared = campaignProgress.IsCleared(selectedStage.stageId);
        Text(new Rect(858, 580, 394, 29), cleared ? "PREVIOUSLY CLEARED" : "NOT CLEARED",
            15, cleared ? Green : Muted, true);
    }

    private void ModalBackground(Rect r, string heading)
    {
        Fill(new Rect(0, 0, 1280, 720), new Color(0, 0, 0, .8f));
        Fill(r, Background);
        Frame(r, Gold, panelFrame);
        Text(new Rect(r.x + 22, r.y + 12, r.width - 44, 44), heading, 25, Ink, true,
            TextAnchor.MiddleCenter);
        Fill(new Rect(r.x + 20, r.y + 62, r.width - 40, 2), Gold);
    }

    private void DrawStatsModal()
    {
        ModalBackground(new Rect(345, 105, 590, 510), "COMBAT ATTRIBUTES");
        Text(new Rect(370, 174, 540, 25), $"EXP: {saveData.currentExperience:F0}", 18, Ink);
        StatValues b = previewBaseStats;
        StatValues f = previewFinalStats;
        if (b != null && f != null)
        {
            StatRow("Max Health", b.maxHealth, f.maxHealth, 206, false, 370, 540);
            StatRow("Attack Power", b.attackPower, f.attackPower, 237, false, 370, 540);
            StatRow("Defense", b.defense, f.defense, 268, false, 370, 540);
            StatRow("Attack Speed", b.attackSpeed, f.attackSpeed, 299, false, 370, 540);
            StatRow("Critical Rate", b.criticalChance, f.criticalChance, 330, true, 370, 540);
            StatRow("Attack Range", b.attackRange, f.attackRange, 361, false, 370, 540);
            StatRow("Life Steal", b.lifeSteal, f.lifeSteal, 392, true, 370, 540);
            StatRow("Damage Reduction", b.damageReduction, f.damageReduction, 423, true, 370, 540);
            StatRow("Skill CDR", b.skillCooldownReduction, f.skillCooldownReduction, 454, true, 370, 540);
            StatRow("Max Mana", b.maxMana, f.maxMana, 485, false, 370, 540);
        }
        if (Button(new Rect(520, 553, 240, 43), "CLOSE")) showStats = false;
    }

    private void DrawEchoModal()
    {
        string id = inspectedEchoId;
        EchoDefinition echo = echoDatabase.GetEchoById(id);
        EchoArtwork art = GetEchoArt(id);
        ModalBackground(new Rect(350, 125, 580, 470), echo != null ? echo.englishName : "UNKNOWN ECHO");
        Rect icon = new Rect(375, 205, 115, 115);
        Fill(icon, Panel);
        Frame(icon, RarityColor(echo));
        if (echo != null && echo.icon != null)
            DrawEchoSprite(icon, echo.icon);
        else Text(icon, echo != null ? echo.englishName : "?", 17, Ink, true, TextAnchor.MiddleCenter, true);
        bool equipped = draftEchoData.equippedEchoIds.Contains(id);
        Text(new Rect(510, 210, 390, 35),
            echo != null ? $"{echo.rarity}  |  Tier {echo.tier}" : "Unknown", 20, RarityColor(echo), true);
        Text(new Rect(510, 253, 390, 35), equipped ? "EQUIPPED" : "NOT EQUIPPED", 18, Ink);
        string description = art != null && !string.IsNullOrEmpty(art.effectDescription)
            ? art.effectDescription : "Effect description not assigned.";
        GUIStyle desc = new GUIStyle(label);
        desc.fontSize = 17;
        desc.wordWrap = true;
        desc.alignment = TextAnchor.UpperLeft;
        desc.normal.textColor = Ink;
        float h = Mathf.Max(95, desc.CalcHeight(new GUIContent(description), 500));
        detailScroll = GUI.BeginScrollView(new Rect(375, 333, 530, 95), detailScroll,
            new Rect(0, 0, 500, h));
        GUI.Label(new Rect(0, 0, 500, h), description, desc);
        GUI.EndScrollView();
        Text(new Rect(375, 432, 530, 58), statusMessage, 16, Ink, false, TextAnchor.MiddleLeft, true);
        if (Button(new Rect(375, 529, 180, 44), "CLOSE"))
        {
            inspectedEchoId = null;
            detailScroll = Vector2.zero;
            return;
        }
        if (Button(new Rect(575, 529, 330, 44), equipped ? "REMOVE" : "EQUIP", equipped || echo != null, true))
        {
            bool success = equipped
                ? EchoManualLoadout.TryUnequip(id, draftEchoData, out statusMessage)
                : EchoManualLoadout.TryEquip(id, draftEchoData, echoDatabase,
                    saveData.characterClass, saveData.level, out statusMessage);
            if (success) RefreshStatPreview();
        }
    }
}
