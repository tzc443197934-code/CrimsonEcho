using UnityEngine;

// 主菜单及存档选择界面
[DisallowMultipleComponent]
public class MainMenuUI : MonoBehaviour
{
    // 当前主菜单页面
    private enum MenuPage
    {
        Main,
        NewGame,
        LoadGame
    }

    private MenuPage currentPage =
        MenuPage.Main;

    // 创建新游戏时选择的职业
    private CharacterClass selectedClass =
        CharacterClass.Warrior;

    // 各个存档槽位的数据缓存
    private PlayerSaveData[] saveSlots;

    // 记录各个槽位是否存在存档文件
    private bool[] occupiedSlots;

    private string statusMessage = "";

    private bool isTransitioning;

    // 等待确认删除的存档槽位
    // 0代表没有正在进行的删除操作
    private int pendingDeleteSlot;


    private void Start()
    {
        // 防止之前的战斗暂停影响主菜单
        Time.timeScale = 1f;

        RefreshSaveSlots();
    }


    // 重新读取全部存档信息
    private void RefreshSaveSlots()
    {
        saveSlots =
            new PlayerSaveData[
                SaveSystem.MaxSaveSlots
            ];

        occupiedSlots =
            new bool[
                SaveSystem.MaxSaveSlots
            ];

        for (int i = 0;
            i < SaveSystem.MaxSaveSlots;
            i++)
        {
            occupiedSlots[i] =
                SaveSystem.HasSave(i + 1);

            saveSlots[i] =
                SaveSystem.LoadSlot(i + 1);
        }
    }


    // 继续上一次使用的存档
    public void ContinueGame()
    {
        LoadGame(
            SaveSystem.ActiveSlot
        );
    }


    // 读取指定存档
    public void LoadGame(int slot)
    {
        if (isTransitioning)
            return;

        PlayerSaveData data =
            SaveSystem.LoadSlot(slot);

        if (data == null)
        {
            statusMessage =
                "No valid save found.";

            return;
        }

        int previousSlot =
            SaveSystem.ActiveSlot;

        if (!SaveSystem.SelectSlot(slot))
        {
            statusMessage =
                "Failed to select save slot.";

            return;
        }

        // 加载存档后进入关卡选择页面
        isTransitioning = true;

        if (!AdventureSession.OpenStageSelection())
        {
            SaveSystem.SelectSlot(previousSlot);

            isTransitioning = false;

            statusMessage =
                "Failed to open stage selection.";
        }
    }


    // 在空白槽位创建新游戏
    public void CreateNewGame(int slot)
    {
        if (isTransitioning)
            return;

        if (!NewGameService.CreateNewGame(
            slot,
            selectedClass,
            out statusMessage))
        {
            return;
        }

        RefreshSaveSlots();

        // 创建成功后进入对应的关卡选择
        LoadGame(slot);
    }


    // 切换主菜单页面
    private void OpenPage(MenuPage page)
    {
        currentPage = page;

        statusMessage = "";

        RefreshSaveSlots();
    }


    // 退出游戏
    public void ExitGame()
    {
#if UNITY_EDITOR

        // 在Unity编辑器中退出Play Mode
        UnityEditor.EditorApplication.isPlaying =
            false;

#else

        // 正式打包后关闭游戏程序
        Application.Quit();

#endif
    }


    [Header("Menu Appearance")]
    [SerializeField] private Texture2D backgroundImage;

    private static readonly Color Background = new Color32(16, 16, 22, 255);
    private static readonly Color Panel = new Color32(29, 27, 35, 255);
    private static readonly Color Gold = new Color32(199, 166, 117, 255);
    private static readonly Color Crimson = new Color32(120, 49, 63, 255);
    private static readonly Color Ink = new Color32(229, 223, 213, 255);
    private static readonly Color Muted = new Color32(147, 141, 146, 255);

    private GUIStyle labelStyle;
    private GUIStyle menuButtonStyle;

    private void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0f) return;

        Matrix4x4 oldMatrix = GUI.matrix;
        bool oldEnabled = GUI.enabled;
        Color oldColor = GUI.color;
        Color oldBackground = GUI.backgroundColor;
        Color oldContent = GUI.contentColor;

        try
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Background);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 1280f * scale) / 2f,
                    (Screen.height - 720f * scale) / 2f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            GUI.enabled = true;
            GUI.contentColor = Color.white;
            GUI.backgroundColor = Color.white;

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.clipping = TextClipping.Clip;
                menuButtonStyle = new GUIStyle(GUIStyle.none);
                menuButtonStyle.alignment = TextAnchor.MiddleCenter;
                menuButtonStyle.fontSize = 20;
                menuButtonStyle.fontStyle = FontStyle.Bold;
                menuButtonStyle.normal.textColor = Ink;
                menuButtonStyle.hover.textColor = Gold;
                menuButtonStyle.active.textColor = Gold;
                menuButtonStyle.focused.textColor = Gold;
            }

            DrawBackground();

            // 确认窗口打开时，禁止操作背景菜单
            bool beforeDeleteDialogEnabled = GUI.enabled;

            GUI.enabled =
                beforeDeleteDialogEnabled && pendingDeleteSlot == 0;

            if (currentPage == MenuPage.Main)
            {
                DrawMainMenu();
            }
            else
            {
                DrawSaveSelection(
                    currentPage == MenuPage.NewGame
                );
            }

            GUI.enabled = beforeDeleteDialogEnabled;

            // 最后绘制确认窗口，保证显示于最上层
            if (pendingDeleteSlot > 0)
            {
                DrawDeleteConfirmation();
            }
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.enabled = oldEnabled;
            GUI.color = oldColor;
            GUI.backgroundColor = oldBackground;
            GUI.contentColor = oldContent;
        }
    }

    // 绘制纯色块，不需要额外的图片资源
    private void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void Text(Rect rect, string value, int size, Color color,
        bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        labelStyle.fontSize = size;
        labelStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        labelStyle.alignment = alignment;
        labelStyle.normal.textColor = color;
        GUI.Label(rect, value, labelStyle);
    }

    // 保留 IMGUI 按钮的原有点击行为，仅自定义外观
    private bool MenuButton(Rect rect, string caption, bool available,
        bool selected = false)
    {
        bool enabled = available && !isTransitioning;
        bool hover = enabled && rect.Contains(Event.current.mousePosition);
        Fill(rect, selected || hover ? Crimson : Panel);
        Fill(new Rect(rect.x, rect.y, 3, rect.height),
            enabled ? Gold : Muted);
        Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1),
            new Color(Gold.r, Gold.g, Gold.b, 0.35f));

        bool wasEnabled = GUI.enabled;
        GUI.enabled = enabled;
        bool clicked = GUI.Button(rect, GUIContent.none, menuButtonStyle);
        GUI.enabled = wasEnabled;

        Text(rect, caption, 20, enabled ? (hover || selected ? Gold : Ink) : Muted,
            true, TextAnchor.MiddleCenter);
        return enabled && clicked;
    }

    private void DrawBackground()
    {
        Rect full = new Rect(0, 0, 1280, 720);
        Fill(full, Background);
        if (backgroundImage != null)
        {
            GUI.DrawTexture(full, backgroundImage, ScaleMode.ScaleAndCrop);
            Fill(full, new Color(0.04f, 0.04f, 0.07f, 0.38f));
        }
        else
        {
            // 暂定背景：用暗红色渐变占位，之后替换正式美术
            for (int i = 0; i < 64; i++)
            {
                float t = i / 63f;
                Fill(new Rect(i * 20, 0, 20, 720),
                    Color.Lerp(Background, new Color32(57, 25, 36, 255), t));
            }
        }

        Fill(new Rect(24, 24, 1232, 1), Gold);
        Fill(new Rect(24, 695, 1232, 1), Gold);
    }

    private void DrawMainMenu()
    {
        Fill(new Rect(25, 25, 535, 670), new Color(0.04f, 0.04f, 0.06f, 0.78f));

        Text(new Rect(90, 72, 460, 28), "DARK FANTASY ACTION RPG", 17, Muted);
        Text(new Rect(87, 111, 460, 78), "CRIMSON ECHO", 49, Gold, true);
        Fill(new Rect(92, 205, 390, 2), Gold);

        int index = SaveSystem.ActiveSlot - 1;
        bool canContinue = saveSlots != null && index >= 0 &&
            index < saveSlots.Length && saveSlots[index] != null;

        if (MenuButton(new Rect(92, 248, 350, 55), "CONTINUE GAME", canContinue))
            ContinueGame();
        if (MenuButton(new Rect(92, 315, 350, 55), "NEW GAME", true))
            OpenPage(MenuPage.NewGame);
        if (MenuButton(new Rect(92, 382, 350, 55), "LOAD GAME", true))
            OpenPage(MenuPage.LoadGame);
        MenuButton(new Rect(92, 449, 350, 55), "SETTINGS - COMING SOON", false);
        if (MenuButton(new Rect(92, 516, 350, 55), "EXIT GAME", true))
            ExitGame();

        Text(new Rect(92, 590, 1050, 40), statusMessage, 18, Gold);
        Text(new Rect(92, 647, 420, 28), "DEVELOPMENT BUILD", 15, Muted);
    }

    private void DrawSaveSelection(bool creatingNewGame)
    {
        Fill(new Rect(48, 40, 1184, 642), new Color(0.05f, 0.05f, 0.08f, 0.90f));
        Text(new Rect(76, 53, 1128, 58),
            creatingNewGame ? "NEW GAME" : "SELECT SAVE", 39, Gold, true);
        Fill(new Rect(76, 112, 1128, 1), Gold);

        if (creatingNewGame)
        {
            Text(new Rect(78, 124, 190, 48), "SELECT CLASS", 18, Muted, true);
            DrawClassButton(CharacterClass.Warrior, new Rect(275, 124, 270, 48));
            DrawClassButton(CharacterClass.Archer, new Rect(565, 124, 270, 48));
            DrawClassButton(CharacterClass.Mage, new Rect(855, 124, 270, 48));
        }
        else
        {
            Text(new Rect(78, 124, 1100, 48), "Choose an existing adventure.", 20, Muted);
        }

        if (saveSlots != null)
        {
            // 根据存档数量计算高度，保留底部返回按钮空间
            float step = 410f / Mathf.Max(1, saveSlots.Length);
            for (int i = 0; i < saveSlots.Length; i++)
                DrawSaveSlot(i + 1, saveSlots[i], creatingNewGame,
                    new Rect(78, 190 + i * step, 1124, step - 12));
        }

        if (MenuButton(new Rect(78, 618, 200, 46), "BACK", true))
            OpenPage(MenuPage.Main);
        Text(new Rect(298, 618, 900, 46), statusMessage, 18, Gold);
    }

    private void DrawClassButton(CharacterClass characterClass, Rect position)
    {
        if (MenuButton(position, characterClass.ToString(), true,
            selectedClass == characterClass))
            selectedClass = characterClass;
    }

    private void DrawSaveSlot(int slot, PlayerSaveData data,
        bool creatingNewGame, Rect rect)
    {
        bool occupied = occupiedSlots[slot - 1];
        bool active = data != null && slot == SaveSystem.ActiveSlot;

        Fill(rect, Panel);
        Fill(new Rect(rect.x, rect.y, 4, rect.height), active ? Gold : Muted);
        Text(new Rect(rect.x + 22, rect.y + 8, 650, 32),
            $"SAVE SLOT {slot:D2}", 21, active ? Gold : Ink, true);

        if (data != null)
        {
            int clearedCount = 0;
            if (data.campaignProgressData != null &&
                data.campaignProgressData.clearedStageIds != null)
                clearedCount = data.campaignProgressData.clearedStageIds.Count;

            Text(new Rect(rect.x + 22, rect.y + 44, 740, 28),
                $"{data.characterClass}   |   Lv.{data.level}   |   Cleared Stages: {clearedCount}",
                19, Ink);

            if (active)
                Text(new Rect(rect.x + 22, rect.y + 76, 650, 25),
                    "LAST PLAYED", 15, Gold);
        }
        else
        {
            Text(new Rect(rect.x + 22, rect.y + 44, 740, 30),
                occupied ? "INVALID OR DAMAGED SAVE" : "EMPTY SLOT", 19, Muted);
        }

        bool canUseSlot = creatingNewGame ? !occupied : data != null;
        string caption = creatingNewGame
            ? (occupied ? "OCCUPIED" : "CREATE GAME")
            : (data != null ? "LOAD" : "UNAVAILABLE");

        // 已占用存档显示删除按钮
        // 保持所有存档卡片的操作区域对齐
        Rect actionRect = new Rect(
            rect.xMax - 290,
            rect.center.y - 26,
            occupied ? 150 : 265,
            52
        );

        if (MenuButton(
            actionRect,
            caption,
            canUseSlot))
        {
            if (creatingNewGame)
                CreateNewGame(slot);
            else
                LoadGame(slot);
        }

        // 删除按钮
        if (occupied)
        {
            Rect deleteRect = new Rect(
                rect.xMax - 125,
                rect.center.y - 26,
                100,
                52
            );

            if (MenuButton(
                deleteRect,
                "DELETE",
                true))
            {
                pendingDeleteSlot = slot;
            }
        }
    }

    // 绘制删除存档确认窗口
    private void DrawDeleteConfirmation()
    {
        if (pendingDeleteSlot <= 0 ||
            pendingDeleteSlot > SaveSystem.MaxSaveSlots)
        {
            return;
        }

        // 背景遮罩
        Fill(
            new Rect(0, 0, 1280, 720),
            new Color(0f, 0f, 0f, 0.82f)
        );

        Rect panel =
            new Rect(340, 175, 600, 370);

        // 外边框
        Fill(panel, Gold);

        // 内部背景
        Fill(
            new Rect(342, 177, 596, 366),
            new Color32(25, 25, 27, 255)
        );

        Color warningColor =
            new Color32(190, 96, 96, 255);

        Text(
            new Rect(370, 200, 540, 54),
            "DELETE SAVE?",
            34,
            warningColor,
            true,
            TextAnchor.MiddleCenter
        );

        Fill(
            new Rect(380, 265, 520, 1),
            Gold
        );

        PlayerSaveData data =
            saveSlots[pendingDeleteSlot - 1];

        string slotInfo =
            $"SAVE SLOT {pendingDeleteSlot:D2}";

        if (data != null)
        {
            slotInfo +=
                $"  |  {data.characterClass}" +
                $"  |  Lv.{data.level}";
        }

        Text(
            new Rect(365, 280, 550, 40),
            slotInfo,
            21,
            Gold,
            true,
            TextAnchor.MiddleCenter
        );

        Text(
            new Rect(365, 330, 550, 32),
            "All progress in this slot will be lost.",
            18,
            Ink,
            false,
            TextAnchor.MiddleCenter
        );

        Text(
            new Rect(365, 365, 550, 32),
            "This action cannot be undone.",
            18,
            warningColor,
            false,
            TextAnchor.MiddleCenter
        );

        // 取消删除
        if (MenuButton(
            new Rect(380, 445, 250, 54),
            "CANCEL",
            true))
        {
            pendingDeleteSlot = 0;
        }

        // 确认删除
        if (MenuButton(
            new Rect(650, 445, 250, 54),
            "DELETE SAVE",
            true,
            true))
        {
            ConfirmDeleteSave();
        }
    }


    // 执行存档删除
    private void ConfirmDeleteSave()
    {
        int slot = pendingDeleteSlot;

        // 防止重复执行
        pendingDeleteSlot = 0;

        if (slot < 1 ||
            slot > SaveSystem.MaxSaveSlots)
        {
            return;
        }

        if (SaveSystem.DeleteSlot(slot))
        {
            RefreshSaveSlots();

            // 删除的是当前激活存档时，
            // 自动选中其他有效存档
            if (SaveSystem.ActiveSlot == slot)
            {
                for (int i = 0;
                    i < saveSlots.Length;
                    i++)
                {
                    if (saveSlots[i] == null)
                        continue;

                    SaveSystem.SelectSlot(i + 1);

                    break;
                }
            }

            statusMessage =
                $"Save Slot {slot:D2} deleted.";
        }
        else
        {
            RefreshSaveSlots();

            statusMessage =
                "Failed to delete save. Please retry.";
        }
    }
}
