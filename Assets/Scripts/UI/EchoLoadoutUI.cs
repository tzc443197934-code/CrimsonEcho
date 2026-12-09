using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 显示玩家当前携带的残响
[DisallowMultipleComponent]
public class EchoLoadoutUI : MonoBehaviour
{
    [Header("References")]

    [SerializeField]
    private PlayerProgression progression;

    [SerializeField]
    private EchoDatabase database;

    [SerializeField]
    private TMP_FontAsset fontAsset;


    [Header("Layout Settings")]

    [SerializeField]
    private Vector2 panelOffset =
        new Vector2(-30f, -30f);

    [SerializeField]
    private float slotSize = 72f;

    [SerializeField]
    private float slotSpacing = 10f;


    [Header("UI Colors")]

    [SerializeField]
    private Color panelColor =
        new Color32(20, 18, 23, 230);

    [SerializeField]
    private Color slotColor =
        new Color32(43, 39, 44, 255);

    [SerializeField]
    private Color lockedColor =
        new Color32(29, 27, 32, 255);

    [SerializeField]
    private Color titleColor =
        new Color32(218, 191, 137, 255);


    private RectTransform panel;

    private TextMeshProUGUI countText;

    private RectTransform tooltip;

    private TextMeshProUGUI tooltipTitle;

    private TextMeshProUGUI tooltipRarity;

    private TextMeshProUGUI tooltipDescription;


    // 每个槽位包含的UI元素
    private class EchoSlot
    {
        public GameObject root;
        public Image border;
        public Image background;
        public Image icon;
        public TextMeshProUGUI symbol;
        public TextMeshProUGUI tierText;
        public TextMeshProUGUI nameText;

        public EchoDefinition echo;
    }


    private readonly List<EchoSlot> slots =
        new List<EchoSlot>();


    private readonly List<string> lastEquippedIds =
        new List<string>();

    private int lastCapacity = -1;


    private void Start()
    {
        // 检查必要组件是否已经绑定
        if (progression == null || database == null)
        {
            Debug.LogError(
                "EchoLoadoutUI: Missing references.",
                this
            );

            enabled = false;
            return;
        }

        // 自动创建残响栏
        BuildUI();

        // 监听玩家成长及残响变化
        progression.OnExperienceChanged +=
            HandleProgressionChanged;

        // 初始刷新，包括读档后的残响
        RefreshUI(true);
    }


    private void OnDestroy()
    {
        // 解除事件监听
        if (progression != null)
        {
            progression.OnExperienceChanged -=
                HandleProgressionChanged;
        }

        if (panel != null)
        {
            Destroy(panel.gameObject);
        }
    }


    // 成长数据发生变化时检查残响栏
    private void HandleProgressionChanged(
        float currentExperience,
        int requiredExperience)
    {
        RefreshUI();
    }


    // 创建整个残响栏
    private void BuildUI()
    {
        float panelWidth =
            slotSize * 5f
            + slotSpacing * 4f
            + 24f;

        // 残响栏位于屏幕右上角
        panel = CreateRect(
            "EchoLoadoutPanel",
            transform,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            panelOffset,
            new Vector2(panelWidth, slotSize + 70f)
        );

        // 避免遮挡后续创建的残响选择弹窗
        panel.SetAsFirstSibling();

        AddImage(panel, panelColor);

        // 创建标题
        CreateText(
            "Header",
            panel,
            new Vector2(12f, -8f),
            new Vector2(panelWidth - 110f, 30f),
            "E C H O E S",
            20f,
            titleColor,
            TextAlignmentOptions.MidlineLeft
        );

        // 创建槽位数量显示
        countText = CreateText(
            "SlotCount",
            panel,
            new Vector2(panelWidth - 90f, -8f),
            new Vector2(78f, 30f),
            "0 / 3",
            20f,
            titleColor,
            TextAlignmentOptions.MidlineRight
        );

        // 始终创建五个槽位
        for (int i = 0; i < 5; i++)
        {
            CreateSlot(i);
        }

        // 创建鼠标悬停说明框
        BuildTooltip(panelWidth);
    }


    // 创建单个残响槽位
    private void CreateSlot(int index)
    {
        EchoSlot slot = new EchoSlot();

        float x =
            12f + index * (slotSize + slotSpacing);

        RectTransform root = CreateRect(
            $"EchoSlot_{index + 1:00}",
            panel,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(x, -42f),
            new Vector2(slotSize, slotSize)
        );

        slot.root = root.gameObject;

        // 外层图片作为稀有度边框
        slot.border = AddImage(
            root,
            Color.gray
        );

        // 允许鼠标悬停检测
        slot.border.raycastTarget = true;


        // 槽位内部背景
        RectTransform background = CreateRect(
            "Background",
            root,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(2f, -2f),
            new Vector2(
                slotSize - 4f,
                slotSize - 4f
            )
        );

        slot.background =
            AddImage(background, slotColor);


        // 正式残响图标
        RectTransform iconRect = CreateRect(
            "Icon",
            root,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(7f, -7f),
            new Vector2(
                slotSize - 14f,
                slotSize - 14f
            )
        );

        slot.icon = AddImage(
            iconRect,
            Color.white
        );

        slot.icon.preserveAspect = true;


        // 没有美术图标时使用文字代替
        slot.symbol = CreateText(
            "Symbol",
            root,
            new Vector2(5f, -5f),
            new Vector2(
                slotSize - 10f,
                slotSize - 10f
            ),
            "+",
            30f,
            Color.white,
            TextAlignmentOptions.Center
        );


        // 残响阶级
        slot.tierText = CreateText(
            "Tier",
            root,
            new Vector2(slotSize - 30f, -3f),
            new Vector2(27f, 20f),
            "",
            15f,
            Color.white,
            TextAlignmentOptions.Center
        );


        // 槽位下方的文字
        slot.nameText = CreateText(
            "SlotName",
            root,
            new Vector2(0f, -slotSize - 3f),
            new Vector2(slotSize, 22f),
            "",
            13f,
            Color.white,
            TextAlignmentOptions.Center
        );

        slot.nameText.enableAutoSizing = true;

        slot.nameText.fontSizeMin = 9f;
        slot.nameText.fontSizeMax = 13f;


        // 添加鼠标进入与离开事件
        EventTrigger trigger =
            root.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry enter =
            new EventTrigger.Entry();

        enter.eventID =
            EventTriggerType.PointerEnter;

        enter.callback.AddListener(
            _ => ShowSlotTooltip(slot)
        );

        trigger.triggers.Add(enter);


        EventTrigger.Entry exit =
            new EventTrigger.Entry();

        exit.eventID =
            EventTriggerType.PointerExit;

        exit.callback.AddListener(
            _ => HideTooltip()
        );

        trigger.triggers.Add(exit);

        slots.Add(slot);
    }


    // 创建残响效果说明框
    private void BuildTooltip(float panelWidth)
    {
        tooltip = CreateRect(
            "EchoTooltip",
            panel,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, -panel.rect.height - 8f),
            new Vector2(panelWidth, 175f)
        );

        AddImage(
            tooltip,
            new Color32(80, 68, 49, 255)
        );

        RectTransform background = CreateRect(
            "Background",
            tooltip,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(2f, -2f),
            new Vector2(panelWidth - 4f, 171f)
        );

        AddImage(background, panelColor);


        tooltipTitle = CreateText(
            "Title",
            tooltip,
            new Vector2(14f, -12f),
            new Vector2(panelWidth - 28f, 34f),
            "",
            23f,
            titleColor,
            TextAlignmentOptions.MidlineLeft
        );


        tooltipRarity = CreateText(
            "Rarity",
            tooltip,
            new Vector2(14f, -48f),
            new Vector2(panelWidth - 28f, 24f),
            "",
            15f,
            Color.white,
            TextAlignmentOptions.MidlineLeft
        );


        tooltipDescription = CreateText(
            "Description",
            tooltip,
            new Vector2(14f, -82f),
            new Vector2(panelWidth - 28f, 82f),
            "",
            19f,
            new Color32(230, 219, 202, 255),
            TextAlignmentOptions.TopLeft
        );

        // 较长的说明允许自动缩小
        tooltipDescription.textWrappingMode =
            TextWrappingModes.Normal;

        tooltipDescription.enableAutoSizing = true;
        tooltipDescription.fontSizeMin = 13f;
        tooltipDescription.fontSizeMax = 19f;

        tooltip.gameObject.SetActive(false);
    }


    // 根据实际携带数据刷新UI
    public void RefreshUI(bool forceRefresh = false)
    {
        if (progression == null
            || database == null
            || panel == null)
        {
            return;
        }

        EchoProgressData data =
            progression.EchoData;

        if (data == null
            || data.equippedEchoIds == null)
        {
            return;
        }

        int capacity =
            EchoLoadoutCalculator.GetSlotCapacity(
                progression.CurrentLevel
            );

        // 没有发生变化时不进行重复刷新
        if (!forceRefresh
            && lastCapacity == capacity
            && IsSameLoadout(data.equippedEchoIds))
        {
            return;
        }

        lastCapacity = capacity;

        lastEquippedIds.Clear();

        lastEquippedIds.AddRange(
            data.equippedEchoIds
        );

        // 携带状态变化后关闭旧提示框
        HideTooltip();

        countText.text =
            $"{data.equippedEchoIds.Count} / {capacity}";


        // 更新每一个槽位
        for (int i = 0; i < slots.Count; i++)
        {
            if (i >= capacity)
            {
                int unlockLevel =
                    i == 3 ? 20 : 36;

                SetLockedSlot(
                    slots[i],
                    unlockLevel
                );

                continue;
            }


            if (i >= data.equippedEchoIds.Count)
            {
                SetEmptySlot(slots[i]);
                continue;
            }


            EchoDefinition echo =
                database.GetEchoById(
                    data.equippedEchoIds[i]
                );

            if (echo == null)
            {
                SetEmptySlot(slots[i]);
                continue;
            }

            SetEquippedSlot(
                slots[i],
                echo
            );
        }
    }


    // 显示已携带的残响
    private void SetEquippedSlot(
        EchoSlot slot,
        EchoDefinition echo)
    {
        slot.echo = echo;

        Color rarityColor =
            GetRarityColor(echo.rarity);

        slot.border.color = rarityColor;
        slot.background.color = slotColor;

        slot.icon.sprite = echo.icon;

        bool hasIcon = echo.icon != null;

        slot.icon.enabled = hasIcon;
        slot.icon.color = Color.white;

        // 没有正式图标时显示名称缩写
        slot.symbol.gameObject.SetActive(!hasIcon);

        slot.symbol.text =
            GetEchoInitials(echo.englishName);

        slot.symbol.color = rarityColor;

        slot.tierText.text =
            GetRomanTier(echo.tier);

        slot.tierText.color = rarityColor;

        slot.nameText.text = echo.englishName;
        slot.nameText.color = rarityColor;
    }


    // 显示已经解锁但没有装备残响的槽位
    private void SetEmptySlot(EchoSlot slot)
    {
        slot.echo = null;

        slot.border.color =
            new Color32(100, 94, 105, 255);

        slot.background.color = lockedColor;

        slot.icon.sprite = null;
        slot.icon.enabled = false;

        slot.symbol.gameObject.SetActive(true);
        slot.symbol.text = "+";

        slot.symbol.color =
            new Color32(120, 115, 125, 255);

        slot.tierText.text = "";

        slot.nameText.text = "Empty";

        slot.nameText.color =
            new Color32(150, 145, 155, 255);
    }


    // 显示尚未解锁的槽位
    private void SetLockedSlot(
        EchoSlot slot,
        int unlockLevel)
    {
        slot.echo = null;

        slot.border.color =
            new Color32(65, 60, 68, 255);

        slot.background.color = lockedColor;

        slot.icon.sprite = null;
        slot.icon.enabled = false;

        slot.symbol.gameObject.SetActive(true);

        // 使用英文文字，避免字体缺少锁形符号
        slot.symbol.text = "LOCK";

        slot.symbol.color =
            new Color32(105, 100, 110, 255);

        slot.tierText.text = "";

        slot.nameText.text =
            $"Lv.{unlockLevel}";

        slot.nameText.color =
            new Color32(130, 123, 132, 255);
    }


    // 显示鼠标悬停的残响说明
    private void ShowSlotTooltip(EchoSlot slot)
    {
        if (slot.echo == null)
        {
            HideTooltip();
            return;
        }

        EchoDefinition echo = slot.echo;

        tooltipTitle.text = echo.englishName;

        tooltipTitle.color =
            GetRarityColor(echo.rarity);

        tooltipRarity.text =
            $"{echo.rarity.ToString().ToUpperInvariant()}" +
            $" | TIER {GetRomanTier(echo.tier)}";

        tooltipRarity.color =
            GetRarityColor(echo.rarity);

        tooltipDescription.text =
            echo.description;

        tooltip.gameObject.SetActive(true);
    }


    private void HideTooltip()
    {
        if (tooltip != null)
        {
            tooltip.gameObject.SetActive(false);
        }
    }


    // 判断携带残响是否发生变化
    private bool IsSameLoadout(
        List<string> currentIds)
    {
        if (currentIds.Count
            != lastEquippedIds.Count)
        {
            return false;
        }

        for (int i = 0; i < currentIds.Count; i++)
        {
            if (currentIds[i]
                != lastEquippedIds[i])
            {
                return false;
            }
        }

        return true;
    }


    // 获取残响名称缩写作为临时图标
    private string GetEchoInitials(string echoName)
    {
        if (string.IsNullOrWhiteSpace(echoName))
        {
            return "?";
        }

        string[] words =
            echoName.Trim().Split(' ');

        if (words.Length >= 2
            && words[0].Length > 0
            && words[1].Length > 0)
        {
            return (
                words[0][0].ToString()
                + words[1][0].ToString()
            ).ToUpperInvariant();
        }

        return words[0][0]
            .ToString()
            .ToUpperInvariant();
    }


    // 将阶级转换为罗马数字
    private string GetRomanTier(int tier)
    {
        switch (tier)
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            case 5: return "V";

            default:
                return tier.ToString();
        }
    }


    // 获取对应稀有度的显示颜色
    private Color GetRarityColor(EchoRarity rarity)
    {
        switch (rarity)
        {
            case EchoRarity.Common:
                return new Color32(
                    185, 190, 200, 255
                );

            case EchoRarity.Uncommon:
                return new Color32(
                    110, 190, 125, 255
                );

            case EchoRarity.Rare:
                return new Color32(
                    100, 155, 230, 255
                );

            case EchoRarity.Epic:
                return new Color32(
                    175, 125, 225, 255
                );

            case EchoRarity.Legendary:
                return new Color32(
                    230, 185, 90, 255
                );

            default:
                return Color.white;
        }
    }


    // 创建RectTransform
    private RectTransform CreateRect(
        string objectName,
        Transform parent,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        Vector2 size)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;

        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        rect.localScale = Vector3.one;

        // 使用父级UI所在的Layer
        obj.layer = parent.gameObject.layer;

        return rect;
    }


    // 添加UI图片
    private Image AddImage(
        RectTransform rect,
        Color color)
    {
        Image image =
            rect.gameObject.AddComponent<Image>();

        image.color = color;

        // 普通背景不拦截鼠标事件
        image.raycastTarget = false;

        return image;
    }


    // 创建TextMeshPro文字
    private TextMeshProUGUI CreateText(
        string objectName,
        Transform parent,
        Vector2 position,
        Vector2 size,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(
            objectName,
            parent,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            position,
            size
        );

        TextMeshProUGUI text =
            rect.gameObject
                .AddComponent<TextMeshProUGUI>();

        text.font = fontAsset != null
            ? fontAsset
            : TMP_Settings.defaultFontAsset;

        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;

        text.textWrappingMode =
            TextWrappingModes.NoWrap;

        text.overflowMode =
            TextOverflowModes.Ellipsis;

        // 文字不阻挡鼠标悬停检测
        text.raycastTarget = false;

        return text;
    }


    // Inspector调试：强制刷新残响栏
    [ContextMenu("Refresh Echo Loadout UI")]
    private void DebugRefreshUI()
    {
        if (Application.isPlaying)
        {
            RefreshUI(true);
        }
    }
}