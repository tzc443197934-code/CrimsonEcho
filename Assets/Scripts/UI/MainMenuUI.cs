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


    private void OnGUI()
    {
        float scale = Mathf.Min(
            Screen.width / 1280f,
            Screen.height / 720f
        );

        Matrix4x4 oldMatrix = GUI.matrix;

        // 统一使用1280×720的界面设计坐标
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

        titleStyle.fontSize = 56;
        titleStyle.fontStyle = FontStyle.Bold;

        titleStyle.alignment =
            TextAnchor.MiddleCenter;

        titleStyle.normal.textColor =
            new Color(0.85f, 0.72f, 0.48f);

        GUIStyle textStyle =
            new GUIStyle(GUI.skin.label);

        textStyle.fontSize = 18;

        GUIStyle buttonStyle =
            new GUIStyle(GUI.skin.button);

        buttonStyle.fontSize = 20;

        // 根据当前页面绘制不同内容
        switch (currentPage)
        {
            case MenuPage.Main:

                DrawMainMenu(
                    titleStyle,
                    textStyle,
                    buttonStyle
                );

                break;

            case MenuPage.NewGame:

                DrawSaveSelection(
                    true,
                    titleStyle,
                    textStyle,
                    buttonStyle
                );

                break;

            case MenuPage.LoadGame:

                DrawSaveSelection(
                    false,
                    titleStyle,
                    textStyle,
                    buttonStyle
                );

                break;
        }

        GUI.enabled = true;
        GUI.matrix = oldMatrix;
    }


    // 绘制主菜单
    private void DrawMainMenu(
        GUIStyle titleStyle,
        GUIStyle textStyle,
        GUIStyle buttonStyle)
    {
        GUI.Label(
            new Rect(0, 80, 1280, 100),
            "CRIMSON ECHO",
            titleStyle
        );

        GUIStyle subtitleStyle =
            new GUIStyle(textStyle);

        subtitleStyle.alignment =
            TextAnchor.MiddleCenter;

        GUI.Label(
            new Rect(0, 175, 1280, 45),
            "Dark Fantasy Action RPG",
            subtitleStyle
        );

        // 有有效存档时才允许继续游戏
        bool canContinue =
            saveSlots != null
            && saveSlots[
                SaveSystem.ActiveSlot - 1
            ] != null;

        GUI.enabled =
            canContinue && !isTransitioning;

        if (GUI.Button(
            new Rect(480, 270, 320, 55),
            "CONTINUE GAME",
            buttonStyle))
        {
            ContinueGame();
        }

        GUI.enabled = !isTransitioning;

        if (GUI.Button(
            new Rect(480, 340, 320, 55),
            "NEW GAME",
            buttonStyle))
        {
            OpenPage(MenuPage.NewGame);
        }

        if (GUI.Button(
            new Rect(480, 410, 320, 55),
            "LOAD GAME",
            buttonStyle))
        {
            OpenPage(MenuPage.LoadGame);
        }

        // 设置功能暂未实现
        GUI.enabled = false;

        GUI.Button(
            new Rect(480, 480, 320, 55),
            "SETTINGS",
            buttonStyle
        );

        GUI.enabled = !isTransitioning;

        if (GUI.Button(
            new Rect(480, 550, 320, 55),
            "EXIT GAME",
            buttonStyle))
        {
            ExitGame();
        }

        GUI.Label(
            new Rect(1000, 660, 260, 35),
            "Development Build",
            textStyle
        );

        GUI.Label(
            new Rect(100, 620, 1080, 35),
            statusMessage,
            subtitleStyle
        );
    }


    // 绘制新游戏及读取存档页面
    private void DrawSaveSelection(
        bool creatingNewGame,
        GUIStyle titleStyle,
        GUIStyle textStyle,
        GUIStyle buttonStyle)
    {
        titleStyle.fontSize = 38;

        GUI.Label(
            new Rect(0, 25, 1280, 70),
            creatingNewGame
                ? "NEW GAME"
                : "SELECT SAVE",
            titleStyle
        );

        // 新游戏页面提供职业选择
        if (creatingNewGame)
        {
            DrawClassSelection(
                textStyle,
                buttonStyle
            );
        }

        // 绘制三个独立存档槽位
        if (saveSlots != null)
        {
            for (int i = 0;
                i < SaveSystem.MaxSaveSlots;
                i++)
            {
                DrawSaveSlot(
                    i + 1,
                    saveSlots[i],
                    creatingNewGame,
                    textStyle,
                    buttonStyle
                );
            }
        }

        GUI.enabled = !isTransitioning;

        if (GUI.Button(
            new Rect(70, 625, 220, 45),
            "BACK",
            buttonStyle))
        {
            OpenPage(MenuPage.Main);
        }

        GUI.Label(
            new Rect(320, 625, 890, 45),
            statusMessage,
            textStyle
        );
    }


    // 绘制职业选择按钮
    private void DrawClassSelection(
        GUIStyle textStyle,
        GUIStyle buttonStyle)
    {
        GUI.Label(
            new Rect(70, 110, 300, 35),
            "SELECT CLASS",
            textStyle
        );

        DrawClassButton(
            CharacterClass.Warrior,
            new Rect(370, 105, 240, 45),
            buttonStyle
        );

        DrawClassButton(
            CharacterClass.Archer,
            new Rect(630, 105, 240, 45),
            buttonStyle
        );

        DrawClassButton(
            CharacterClass.Mage,
            new Rect(890, 105, 240, 45),
            buttonStyle
        );

        GUI.Label(
            new Rect(70, 155, 1100, 30),
            $"Selected Class: {selectedClass}",
            textStyle
        );
    }


    // 绘制单个职业按钮
    private void DrawClassButton(
        CharacterClass characterClass,
        Rect position,
        GUIStyle buttonStyle)
    {
        Color oldColor =
            GUI.backgroundColor;

        // 高亮当前选中的职业
        if (selectedClass == characterClass)
        {
            GUI.backgroundColor =
                new Color(0.85f, 0.72f, 0.48f);
        }

        if (GUI.Button(
            position,
            characterClass.ToString(),
            buttonStyle))
        {
            selectedClass = characterClass;
        }

        GUI.backgroundColor = oldColor;
    }


    // 绘制单个存档槽位
    private void DrawSaveSlot(
        int slot,
        PlayerSaveData data,
        bool creatingNewGame,
        GUIStyle textStyle,
        GUIStyle buttonStyle)
    {
        float y =
            200 + (slot - 1) * 135;

        GUI.Box(
            new Rect(70, y, 1140, 120),
            ""
        );

        GUI.Label(
            new Rect(90, y + 10, 220, 30),
            $"SAVE SLOT {slot:D2}",
            textStyle
        );

        bool occupied =
            occupiedSlots[slot - 1];

        // 显示有效存档的信息
        if (data != null)
        {
            int clearedCount = 0;

            if (data.campaignProgressData != null
                && data.campaignProgressData
                    .clearedStageIds != null)
            {
                clearedCount =
                    data.campaignProgressData
                        .clearedStageIds.Count;
            }

            GUI.Label(
                new Rect(90, y + 50, 700, 30),
                $"{data.characterClass} | " +
                $"Lv.{data.level} | " +
                $"Cleared Stages: {clearedCount}",
                textStyle
            );

            if (slot == SaveSystem.ActiveSlot)
            {
                GUI.Label(
                    new Rect(90, y + 85, 450, 25),
                    "LAST PLAYED",
                    textStyle
                );
            }
        }
        else
        {
            GUI.Label(
                new Rect(90, y + 50, 700, 30),
                occupied
                    ? "INVALID OR DAMAGED SAVE"
                    : "EMPTY SLOT",
                textStyle
            );
        }

        // 已存在存档的槽位禁止创建新游戏
        bool canUseSlot = creatingNewGame
            ? !occupied
            : data != null;

        GUI.enabled =
            canUseSlot && !isTransitioning;

        string buttonText;

        if (creatingNewGame)
        {
            buttonText = occupied
                ? "OCCUPIED"
                : "CREATE GAME";
        }
        else
        {
            buttonText = data != null
                ? "LOAD"
                : "UNAVAILABLE";
        }

        if (GUI.Button(
            new Rect(900, y + 35, 280, 55),
            buttonText,
            buttonStyle))
        {
            if (creatingNewGame)
            {
                CreateNewGame(slot);
            }
            else
            {
                LoadGame(slot);
            }
        }

        GUI.enabled = true;
    }
}