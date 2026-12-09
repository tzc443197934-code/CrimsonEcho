using System;
using System.Collections.Generic;
using UnityEngine;

// 关卡地图界面：保留原有关卡及存档系统
[DisallowMultipleComponent]
public class StageSelectionUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StageDatabase database;

    [Header("Map Appearance")]
    [SerializeField] private Texture2D mapBackground;
    [SerializeField] private StageArtwork[] stageArtworks;

    // 通过已有的 StageDefinition 绑定关卡预览图
    [Serializable]
    private class StageArtwork
    {
        public StageDefinition stage;
        public Texture2D image;
    }

    private PlayerSaveData saveData;
    private CampaignProgressData campaignProgress;
    private StageDefinition selectedStage;
    private string statusMessage = "";
    private bool isTransitioning;

    private readonly List<int> chapters = new List<int>();
    private readonly List<StageDefinition> stages = new List<StageDefinition>();
    private readonly List<StageDefinition> chapterStages = new List<StageDefinition>();
    private int chapterIndex;
    private int mapPage;
    private const int NodesPerPage = 6;
    private Vector2 descriptionScroll;

    private static readonly Color Background = new Color32(16, 16, 22, 255);
    private static readonly Color Panel = new Color32(29, 27, 35, 255);
    private static readonly Color Gold = new Color32(199, 166, 117, 255);
    private static readonly Color Crimson = new Color32(120, 49, 63, 255);
    private static readonly Color Ink = new Color32(229, 223, 213, 255);
    private static readonly Color Muted = new Color32(147, 141, 146, 255);
    private static readonly Color Green = new Color32(139, 166, 126, 255);
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;

    private void Start()
    {
        Time.timeScale = 1f;
        LoadPlayerData();
    }

    private void LoadPlayerData()
    {
        saveData = SaveSystem.Load();
        if (saveData == null)
        {
            statusMessage = "No valid player save found.";
            return;
        }

        campaignProgress = saveData.campaignProgressData != null
            ? saveData.campaignProgressData.Clone()
            : new CampaignProgressData();

        if (database == null)
        {
            statusMessage = "Stage Database Missing.";
            return;
        }

        // 只显示数据库已经登记的关卡，并按章节和编号排序
        foreach (StageDefinition stage in database.Stages)
        {
            if (stage == null) continue;
            stages.Add(stage);
            if (!chapters.Contains(stage.chapterNumber))
                chapters.Add(stage.chapterNumber);
        }

        stages.Sort((a, b) =>
        {
            int c = a.chapterNumber.CompareTo(b.chapterNumber);
            return c != 0 ? c : a.stageNumber.CompareTo(b.stageNumber);
        });
        chapters.Sort();

        foreach (StageDefinition stage in stages)
        {
            if (StageUnlockCalculator.IsUnlocked(stage, campaignProgress))
            {
                selectedStage = stage;
                break;
            }
        }

        if (selectedStage != null)
            chapterIndex = chapters.IndexOf(selectedStage.chapterNumber);

        RefreshChapter();
        if (selectedStage != null)
            mapPage = Mathf.Max(0, chapterStages.IndexOf(selectedStage) / NodesPerPage);

        if (stages.Count == 0)
            statusMessage = "No stages registered.";
        Debug.Log($"Stage Selection Loaded | Lv.{saveData.level} | Class: {saveData.characterClass}");
    }

    private void RefreshChapter()
    {
        chapterStages.Clear();
        mapPage = 0;
        if (chapters.Count == 0) return;
        foreach (StageDefinition stage in stages)
            if (stage.chapterNumber == chapters[chapterIndex])
                chapterStages.Add(stage);
    }

    private void ChangeChapter(int offset)
    {
        int next = chapterIndex + offset;
        if (next < 0 || next >= chapters.Count || isTransitioning) return;
        chapterIndex = next;
        selectedStage = null;
        descriptionScroll = Vector2.zero;
        statusMessage = "";
        RefreshChapter();
        foreach (StageDefinition stage in chapterStages)
        {
            if (StageUnlockCalculator.IsUnlocked(stage, campaignProgress))
            {
                selectedStage = stage;
                mapPage = chapterStages.IndexOf(stage) / NodesPerPage;
                break;
            }
        }
    }

    private void ChangePage(int offset)
    {
        int next = mapPage + offset;
        if (next < 0 || next >= PageCount || isTransitioning) return;
        mapPage = next;
        selectedStage = null;
        descriptionScroll = Vector2.zero;
        statusMessage = "";
        int end = Mathf.Min(chapterStages.Count, (mapPage + 1) * NodesPerPage);
        for (int i = mapPage * NodesPerPage; i < end; i++)
        {
            if (StageUnlockCalculator.IsUnlocked(chapterStages[i], campaignProgress))
            {
                selectedStage = chapterStages[i];
                break;
            }
        }
    }

    private int PageCount => Mathf.Max(1,
        Mathf.CeilToInt(chapterStages.Count / (float)NodesPerPage));

    // 保留现有公开接口；锁定关卡只能查看情报，不能进入备战
    public void SelectStage(StageDefinition stage)
    {
        if (stage == null || saveData == null || isTransitioning) return;
        if (!StageUnlockCalculator.IsUnlocked(stage, campaignProgress))
        {
            statusMessage = "This stage is locked.";
            return;
        }
        selectedStage = stage;
        descriptionScroll = Vector2.zero;
        statusMessage = $"Selected: {stage.stageName}";
    }

    private void InspectStage(StageDefinition stage)
    {
        if (StageUnlockCalculator.IsUnlocked(stage, campaignProgress))
            SelectStage(stage);
        else
        {
            selectedStage = stage;
            descriptionScroll = Vector2.zero;
            statusMessage = "This stage is locked.";
        }
    }

    public void OpenPreparation()
    {
        if (selectedStage == null || saveData == null || isTransitioning) return;
        if (!StageUnlockCalculator.IsUnlocked(selectedStage, campaignProgress))
        {
            statusMessage = "This stage is locked.";
            return;
        }
        isTransitioning = true;
        if (!AdventureSession.SelectStage(selectedStage, campaignProgress))
        {
            isTransitioning = false;
            statusMessage = "Failed to open preparation.";
        }
    }

    public void ReturnToMainMenu()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        if (!AdventureSession.ReturnToMainMenu())
        {
            isTransitioning = false;
            statusMessage = "Failed to return to main menu.";
        }
    }

    private void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0f) return;
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        Color oldContent = GUI.contentColor;
        Color oldBackground = GUI.backgroundColor;
        bool oldEnabled = GUI.enabled;

        try
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            GUI.contentColor = Color.white;
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Background);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 1280f * scale) / 2f,
                    (Screen.height - 720f * scale) / 2f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.clipping = TextClipping.Clip;
                buttonStyle = new GUIStyle(GUIStyle.none);
            }

            Fill(new Rect(0, 0, 1280, 720), Background);
            Text(new Rect(35, 22, 226, 42), "CRIMSON ECHO", 23, Crimson, true);
            Fill(new Rect(268, 28, 1, 30), Gold);
            Text(new Rect(284, 22, 460, 42), "WORLD MAP", 30, Gold, true);
            if (saveData != null)
                Text(new Rect(780, 22, 460, 42),
                    $"{saveData.characterClass}  |  Lv.{saveData.level}", 20, Ink,
                    false, TextAnchor.MiddleRight);
            Fill(new Rect(35, 73, 1210, 1), Gold);

            if (saveData != null)
            {
                DrawMap();
                DrawDetails();
            }

            if (Button(new Rect(35, 645, 205, 50), "BACK", true))
                ReturnToMainMenu();
            Text(new Rect(255, 645, 590, 50), statusMessage, 17, Gold);
            bool canEnter = selectedStage != null && saveData != null &&
                StageUnlockCalculator.IsUnlocked(selectedStage, campaignProgress);
            if (Button(new Rect(864, 645, 381, 50),
                "ENTER PREPARATION", canEnter, true))
                OpenPreparation();
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.contentColor = oldContent;
            GUI.backgroundColor = oldBackground;
            GUI.enabled = oldEnabled;
        }
    }

    private void Fill(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void Frame(Rect rect, Color color)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, 1), color);
        Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), color);
        Fill(new Rect(rect.x, rect.y, 1, rect.height), color);
        Fill(new Rect(rect.xMax - 1, rect.y, 1, rect.height), color);
    }

    private void Text(Rect rect, string value, int size, Color color,
        bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        labelStyle.fontSize = size;
        labelStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        labelStyle.alignment = alignment;
        labelStyle.wordWrap = false;
        labelStyle.normal.textColor = color;
        GUI.Label(rect, value, labelStyle);
    }

    private bool Button(Rect rect, string caption, bool available, bool accent = false)
    {
        bool enabled = available && !isTransitioning;
        bool hover = enabled && rect.Contains(Event.current.mousePosition);
        Fill(rect, enabled && (hover || accent) ? Crimson : Panel);
        Frame(rect, enabled ? Gold : Muted);
        bool old = GUI.enabled;
        GUI.enabled = enabled;
        bool clicked = GUI.Button(rect, GUIContent.none, buttonStyle);
        GUI.enabled = old;
        Text(rect, caption, 18, enabled ? Ink : Muted, true, TextAnchor.MiddleCenter);
        return clicked && enabled;
    }

    private void DrawMap()
    {
        Rect panel = new Rect(35, 92, 805, 532);
        Fill(panel, Panel);
        Frame(panel, Gold);

        if (Button(new Rect(50, 105, 45, 38), "<", chapterIndex > 0))
            ChangeChapter(-1);
        Text(new Rect(105, 105, 660, 38),
            chapters.Count > 0 ? $"CHAPTER {chapters[chapterIndex]:D2}" : "NO CHAPTERS",
            23, Gold, true, TextAnchor.MiddleCenter);
        if (Button(new Rect(780, 105, 45, 38), ">", chapterIndex + 1 < chapters.Count))
            ChangeChapter(1);

        // 地图底图为空时使用低饱和度占位背景
        Rect map = new Rect(50, 155, 775, 409);
        Fill(map, new Color32(36, 39, 35, 255));
        if (mapBackground != null)
        {
            GUI.DrawTexture(map, mapBackground, ScaleMode.ScaleAndCrop);
            Fill(map, new Color(0.03f, 0.03f, 0.04f, 0.35f));
        }
        Frame(map, new Color32(101, 91, 72, 255));

        int start = mapPage * NodesPerPage;
        int count = Mathf.Min(NodesPerPage, chapterStages.Count - start);
        // 蛇形节点布局只是章节导航，不代表实际地图路线或解锁关系
        for (int i = 0; i < count - 1; i++)
        {
            Vector2 a = NodePosition(i);
            Vector2 b = NodePosition(i + 1);
            DrawLine(a, b, new Color32(126, 112, 87, 255));
        }

        for (int i = 0; i < count; i++)
            DrawNode(chapterStages[start + i], NodePosition(i));

        Text(new Rect(61, 570, 570, 40), "CLEARED   /   AVAILABLE   /   LOCKED",
            15, Muted);
        if (Button(new Rect(650, 574, 40, 36), "<", mapPage > 0))
            ChangePage(-1);
        Text(new Rect(694, 574, 80, 36), $"{mapPage + 1}/{PageCount}", 17,
            Ink, true, TextAnchor.MiddleCenter);
        if (Button(new Rect(780, 574, 40, 36), ">", mapPage + 1 < PageCount))
            ChangePage(1);
    }

    private Vector2 NodePosition(int index)
    {
        int row = index / 3;
        int column = index % 3;
        if (row == 1) column = 2 - column;
        return new Vector2(185 + 250 * column, 260 + 190 * row);
    }

    private void DrawLine(Vector2 a, Vector2 b, Color color)
    {
        // 只绘制虚线视觉连接，不影响任何关卡逻辑
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 15f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
            Fill(new Rect(p.x - 3, p.y - 2, 6, 4), color);
        }
    }

    private void DrawNode(StageDefinition stage, Vector2 center)
    {
        bool unlocked = StageUnlockCalculator.IsUnlocked(stage, campaignProgress);
        bool cleared = campaignProgress.IsCleared(stage.stageId);
        bool selected = selectedStage == stage;
        Color edge = selected ? Gold : cleared ? Green : unlocked ? Gold : Muted;

        Rect card = new Rect(center.x - 100, center.y - 56, 200, 112);
        bool hover = !isTransitioning && card.Contains(Event.current.mousePosition);
        Fill(card, selected || hover ? Crimson : Background);
        Frame(card, edge);
        if (selected) Fill(new Rect(card.x, card.y, 4, card.height), Gold);

        bool old = GUI.enabled;
        GUI.enabled = !isTransitioning;
        bool clicked = GUI.Button(card, GUIContent.none, buttonStyle);
        GUI.enabled = old;

        Text(new Rect(card.x + 5, card.y + 4, 190, 35),
            $"{stage.chapterNumber:D2}-{stage.stageNumber:D2}", 24, edge,
            true, TextAnchor.MiddleCenter);
        Text(new Rect(card.x + 5, card.y + 43, 190, 27),
            stage.stageName, 16, unlocked ? Ink : Muted,
            false, TextAnchor.MiddleCenter);
        Text(new Rect(card.x + 5, card.y + 75, 190, 28),
            cleared ? "CLEARED" : unlocked ? "AVAILABLE" : "LOCKED",
            15, edge, true, TextAnchor.MiddleCenter);

        if (clicked && !isTransitioning) InspectStage(stage);
    }

    private Texture2D GetArtwork(StageDefinition stage)
    {
        if (stageArtworks == null) return null;
        foreach (StageArtwork art in stageArtworks)
            if (art != null && art.stage == stage)
                return art.image;
        return null;
    }

    private void DrawDetails()
    {
        Rect panel = new Rect(860, 92, 385, 532);
        Fill(panel, Panel);
        Frame(panel, Gold);

        if (selectedStage == null)
        {
            Text(new Rect(877, 115, 350, 50), "SELECT A STAGE", 22, Gold, true);
            return;
        }

        bool unlocked = StageUnlockCalculator.IsUnlocked(selectedStage, campaignProgress);
        bool cleared = campaignProgress.IsCleared(selectedStage.stageId);
        Rect preview = new Rect(875, 108, 355, 180);
        Fill(preview, new Color32(43, 39, 44, 255));
        Texture2D art = GetArtwork(selectedStage);
        if (art != null)
            GUI.DrawTexture(preview, art, ScaleMode.ScaleAndCrop);
        else
            Text(preview, "STAGE PREVIEW", 19, Muted, true, TextAnchor.MiddleCenter);
        Frame(preview, Gold);

        // 关卡名称支持换行，长描述可滚动
        GUIStyle heading = new GUIStyle(labelStyle);
        heading.fontSize = 26;
        heading.fontStyle = FontStyle.Bold;
        heading.alignment = TextAnchor.UpperLeft;
        heading.wordWrap = true;
        heading.normal.textColor = Gold;
        GUI.Label(new Rect(875, 300, 355, 68), selectedStage.stageName, heading);

        Text(new Rect(875, 370, 355, 28),
            $"Chapter {selectedStage.chapterNumber} - Stage {selectedStage.stageNumber}", 17, Ink);
        Text(new Rect(875, 402, 355, 30),
            $"Recommended Lv. {selectedStage.recommendedLevel}", 18, Ink);
        Fill(new Rect(875, 440, 355, 1), Gold);

        GUIStyle desc = new GUIStyle(labelStyle);
        desc.fontSize = 17;
        desc.fontStyle = FontStyle.Normal;
        desc.alignment = TextAnchor.UpperLeft;
        desc.wordWrap = true;
        desc.normal.textColor = Ink;
        string description = selectedStage.description ?? "";
        float height = Mathf.Max(112, desc.CalcHeight(new GUIContent(description), 330));
        descriptionScroll = GUI.BeginScrollView(new Rect(875, 450, 355, 112),
            descriptionScroll, new Rect(0, 0, 330, height));
        GUI.Label(new Rect(0, 0, 330, height), description, desc);
        GUI.EndScrollView();

        Text(new Rect(875, 576, 355, 34),
            cleared ? "CLEARED" : unlocked ? "AVAILABLE" : "LOCKED",
            20, cleared ? Green : unlocked ? Gold : Muted, true);
    }
}
