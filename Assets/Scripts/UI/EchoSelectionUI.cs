using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class EchoSelectionUI : MonoBehaviour
{
    [Header("UI Settings")]

    // 可以在Inspector中调整字体
    [SerializeField]
    private TMP_FontAsset fontAsset;

    [SerializeField]
    private Color overlayColor =
        new Color(0.035f, 0.04f, 0.055f, 0.96f);

    [SerializeField]
    private Color cardColor =
        new Color(0.105f, 0.11f, 0.14f, 1f);

    [SerializeField]
    private Color goldColor =
        new Color(0.87f, 0.77f, 0.56f, 1f);

    private RectTransform overlay;
    private RectTransform cardsContainer;

    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text statusText;

    private readonly List<Button> cardButtons =
        new List<Button>();

    private bool initialized;

    private void Awake()
    {
        BuildInterface();
    }

    // 自动创建整个残响选择界面
    private void BuildInterface()
    {
        if (initialized)
            return;

        initialized = true;

        if (fontAsset == null)
        {
            fontAsset =
                TMP_Settings.defaultFontAsset;
        }

        // 全屏遮罩
        overlay = CreateRect(
            "EchoSelectionOverlay",
            transform
        );

        Stretch(overlay);

        Image overlayImage =
            overlay.gameObject.AddComponent<Image>();

        overlayImage.color = overlayColor;
        overlayImage.raycastTarget = true;

        // 确保界面显示于其他HUD上方
        overlay.SetAsLastSibling();

        // 主标题
        titleText = CreateText(
            "Title",
            overlay,
            "CHOOSE YOUR ECHO",
            48f,
            goldColor
        );

        SetAnchorArea(
            titleText.rectTransform,
            new Vector2(0.1f, 0.83f),
            new Vector2(0.9f, 0.94f)
        );

        titleText.fontStyle = FontStyles.Bold;

        // 副标题
        subtitleText = CreateText(
            "Subtitle",
            overlay,
            "LEVEL 3 - SELECT ONE",
            22f,
            Color.white
        );

        SetAnchorArea(
            subtitleText.rectTransform,
            new Vector2(0.1f, 0.77f),
            new Vector2(0.9f, 0.83f)
        );

        // 卡片布局容器
        cardsContainer = CreateRect(
            "CardsContainer",
            overlay
        );

        SetAnchorArea(
            cardsContainer,
            new Vector2(0.035f, 0.22f),
            new Vector2(0.965f, 0.74f)
        );

        HorizontalLayoutGroup layout =
            cardsContainer.gameObject
                .AddComponent<HorizontalLayoutGroup>();

        layout.spacing = 18f;

        layout.childAlignment =
            TextAnchor.MiddleCenter;

        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        // 底部提示
        statusText = CreateText(
            "StatusText",
            overlay,
            "Choose one Echo to continue.",
            24f,
            goldColor
        );

        SetAnchorArea(
            statusText.rectTransform,
            new Vector2(0.1f, 0.08f),
            new Vector2(0.9f, 0.18f)
        );

        overlay.gameObject.SetActive(false);
    }

    // 显示一轮残响选择
    public void Show(
        int rewardLevel,
        List<EchoDefinition> choices,
        Action<EchoDefinition> onSelected
    )
    {
        BuildInterface();

        ClearCards();

        subtitleText.text =
            $"LEVEL {rewardLevel} - SELECT ONE";

        statusText.text =
            "Choose one Echo to continue.";

        foreach (EchoDefinition echo in choices)
        {
            if (echo == null)
                continue;

            CreateCard(echo, onSelected);
        }

        overlay.SetAsLastSibling();

        overlay.gameObject.SetActive(true);
    }

    // 创建单张残响卡片
    private void CreateCard(
        EchoDefinition echo,
        Action<EchoDefinition> onSelected
    )
    {
        Color rarityColor =
            echo.GetRarityColor();

        // 卡片外边框
        RectTransform card = CreateRect(
            echo.echoId,
            cardsContainer
        );

        Image border =
            card.gameObject.AddComponent<Image>();

        border.color = rarityColor;

        LayoutElement layout =
            card.gameObject
                .AddComponent<LayoutElement>();

        layout.flexibleWidth = 1f;

        // 卡片深色背景
        RectTransform inner = CreateRect(
            "CardBackground",
            card
        );

        Stretch(inner);

        inner.offsetMin = new Vector2(3f, 3f);
        inner.offsetMax = new Vector2(-3f, -3f);

        Image background =
            inner.gameObject.AddComponent<Image>();

        background.color = cardColor;
        background.raycastTarget = false;

        // 卡片点击组件
        Button button =
            card.gameObject.AddComponent<Button>();

        button.targetGraphic = border;

        ColorBlock colors = button.colors;

        colors.normalColor = Color.white;

        colors.highlightedColor =
            new Color(1f, 0.9f, 0.65f, 1f);

        colors.pressedColor =
            new Color(0.75f, 0.7f, 0.6f, 1f);

        button.colors = colors;

        button.onClick.AddListener(() =>
        {
            SetButtonsInteractable(false);

            onSelected?.Invoke(echo);
        });

        cardButtons.Add(button);

        // 稀有度
        TMP_Text rarityText = CreateText(
            "Rarity",
            inner,
            echo.rarity.ToString().ToUpperInvariant(),
            22f,
            rarityColor
        );

        SetAnchorArea(
            rarityText.rectTransform,
            new Vector2(0.05f, 0.87f),
            new Vector2(0.95f, 0.97f)
        );

        // 残响图标
        RectTransform iconRect = CreateRect(
            "Icon",
            inner
        );

        SetAnchorArea(
            iconRect,
            new Vector2(0.12f, 0.53f),
            new Vector2(0.88f, 0.85f)
        );

        Image icon = iconRect.gameObject
            .AddComponent<Image>();

        icon.sprite = echo.icon;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        // 暂无图标时隐藏图片
        icon.enabled = echo.icon != null;

        // 暂时使用文字作为图标占位
        if (echo.icon == null)
        {
            TMP_Text placeholder = CreateText(
                "IconPlaceholder",
                iconRect,
                "ECHO",
                36f,
                rarityColor
            );

            Stretch(placeholder.rectTransform);
        }

        // 残响名称
        string displayName =
            string.IsNullOrWhiteSpace(echo.englishName)
                ? echo.echoName
                : echo.englishName;

        TMP_Text nameText = CreateText(
            "EchoName",
            inner,
            displayName,
            30f,
            goldColor
        );

        nameText.fontStyle = FontStyles.Bold;

        SetAnchorArea(
            nameText.rectTransform,
            new Vector2(0.04f, 0.40f),
            new Vector2(0.96f, 0.53f)
        );

        // 残响类别及获取类型
        string typeName = echo.IsClassSpecific
            ? echo.requiredClass.ToString()
            : echo.category.ToString();

        if (echo.acquisitionType ==
            EchoAcquisitionType.Upgrade)
        {
            typeName += " | UPGRADE";
        }
        else if (echo.acquisitionType ==
            EchoAcquisitionType.Fusion)
        {
            typeName += " | FUSION";
        }

        TMP_Text categoryText = CreateText(
            "Category",
            inner,
            typeName,
            18f,
            rarityColor
        );

        SetAnchorArea(
            categoryText.rectTransform,
            new Vector2(0.04f, 0.33f),
            new Vector2(0.96f, 0.40f)
        );

        // 残响具体效果
        TMP_Text description = CreateText(
            "Description",
            inner,
            echo.description,
            22f,
            new Color(0.85f, 0.85f, 0.85f)
        );

        SetAnchorArea(
            description.rectTransform,
            new Vector2(0.07f, 0.13f),
            new Vector2(0.93f, 0.32f)
        );

        // 底部选择提示
        TMP_Text selectText = CreateText(
            "SelectLabel",
            inner,
            "SELECT",
            24f,
            rarityColor
        );

        SetAnchorArea(
            selectText.rectTransform,
            new Vector2(0.1f, 0.025f),
            new Vector2(0.9f, 0.12f)
        );
    }

    // 设置全部卡片的可点击状态
    private void SetButtonsInteractable(bool state)
    {
        foreach (Button button in cardButtons)
        {
            if (button != null)
            {
                button.interactable = state;
            }
        }
    }

    // 显示操作失败等提示
    public void ShowStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }

        // 允许玩家重新尝试选择
        SetButtonsInteractable(true);
    }

    // 隐藏残响选择界面
    public void Hide()
    {
        if (overlay != null)
        {
            overlay.gameObject.SetActive(false);
        }
    }

    // 清除上一轮创建的卡片
    private void ClearCards()
    {
        cardButtons.Clear();

        for (int i = cardsContainer.childCount - 1;
            i >= 0;
            i--)
        {
            Transform child =
                cardsContainer.GetChild(i);

            child.gameObject.SetActive(false);

            child.SetParent(null, false);

            Destroy(child.gameObject);
        }
    }

    // 创建UI物体
    private RectTransform CreateRect(
        string objectName,
        Transform parent
    )
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        obj.layer = gameObject.layer;

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.localScale = Vector3.one;

        return rect;
    }

    // 创建TextMeshPro文字
    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string content,
        float fontSize,
        Color color
    )
    {
        RectTransform rect =
            CreateRect(objectName, parent);

        TextMeshProUGUI text =
            rect.gameObject
                .AddComponent<TextMeshProUGUI>();

        if (fontAsset != null)
        {
            text.font = fontAsset;
        }

        text.text = content;
        text.fontSize = fontSize;
        text.color = color;

        text.alignment =
            TextAlignmentOptions.Center;

        // 允许缩小字号，但禁止异常放大
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * 0.65f;
        text.fontSizeMax = fontSize;

        text.raycastTarget = false;

        return text;
    }

    // 铺满整个父物体
    private void Stretch(RectTransform rect)
    {
        SetAnchorArea(
            rect,
            Vector2.zero,
            Vector2.one
        );
    }

    // 设置相对于父物体的布局区域
    private void SetAnchorArea(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax
    )
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}