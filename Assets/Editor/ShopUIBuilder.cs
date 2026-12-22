#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ShopUIBuilder
{
    private const string ShopSpritesFolder = "Assets/Sprite/Shop/";
    private const string ElementsFolder = "Assets/ScriptableObjects/Elements/";

    private static readonly Color Gold = new Color(0.945f, 0.792f, 0.518f, 1f);
    private static readonly Color Cream = new Color(0.97f, 0.91f, 0.79f, 1f);
    private static readonly Color DarkRed = new Color(0.55f, 0.07f, 0.08f, 1f);

    private const float BottomBarSpace = 285f;

    private static TMP_FontAsset font;
    private static Sprite coinIcon;
    private static Sprite crystalIcon;

    [MenuItem("Circus Rebels/Build Shop UI")]
    public static void Build()
    {
        ShopUIController controller = Object.FindObjectOfType<ShopUIController>(true);
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Build Shop UI",
                "ShopUIController not found. Open the Loby scene first.", "OK");
            return;
        }

        PrepareSprites();

        font = FindFont();
        coinIcon = LoadSprite("Icon coin");
        crystalIcon = LoadSprite("Icon crystal");

        GameObject shopPanel = controller.gameObject;
        Undo.RegisterFullObjectHierarchyUndo(shopPanel, "Build Shop UI");

        GridLayoutGroup oldGrid = shopPanel.GetComponent<GridLayoutGroup>();
        if (oldGrid != null) Object.DestroyImmediate(oldGrid);

        Transform oldRoot = shopPanel.transform.Find("ShopRoot");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot.gameObject);

        RectTransform root = CreateRect("ShopRoot", shopPanel.transform);
        Stretch(root, 0, 0, 0, 0);

        RectTransform currencyBar = CreateRect("CurrencyBar", root);
        currencyBar.anchorMin = new Vector2(0f, 1f);
        currencyBar.anchorMax = new Vector2(1f, 1f);
        currencyBar.pivot = new Vector2(0.5f, 1f);
        currencyBar.anchoredPosition = new Vector2(0f, -45f);
        currencyBar.sizeDelta = new Vector2(0f, 110f);
        HorizontalLayoutGroup barLayout = currencyBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        barLayout.childAlignment = TextAnchor.MiddleCenter;
        barLayout.spacing = 60f;
        barLayout.childControlWidth = false;
        barLayout.childControlHeight = false;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = false;

        TMP_Text coinsText = CreateCounter("CoinsCounter", currencyBar, LoadSprite("Coins counter", "Assets/Sprite/MainMenu/"));
        TMP_Text crystalsText = CreateCounter("CrystalsCounter", currencyBar, LoadSprite("crystal counter", "Assets/Sprite/MainMenu/"));

        RectTransform panel = CreateImage("ShopPanelFrame", root, LoadSprite("SHOP panel"), out Image panelImage);
        Stretch(panel, 40f, 40f, BottomBarSpace, 175f);
        panelImage.type = Image.Type.Sliced;
        panelImage.pixelsPerUnitMultiplier = 0.72f;
        panelImage.raycastTarget = true;

        RectTransform viewport = CreateRect("Viewport", panel);
        Stretch(viewport, 25f, 25f, 30f, 150f);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image viewportHit = viewport.gameObject.AddComponent<Image>();
        viewportHit.color = new Color(1f, 1f, 1f, 0f);

        RectTransform content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(0, 0, 10, 40);
        contentLayout.spacing = 26f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;

        CreateSectionHeader("SPECIAL OFFERS", content);
        CreateStarterPackRow(content);

        CreateSectionHeader("DAILY OFFERS", content);
        RectTransform daily = CreateGrid("DailyOffersGrid", content);
        CreateCard(daily, "Shop coins 1", ShopRewardType.Coins, 100, ShopCurrency.Crystals, 10, null);
        CreateCard(daily, "Shop coins 2", ShopRewardType.Coins, 550, ShopCurrency.Crystals, 50, null);
        CreateCard(daily, "Shop coins 3", ShopRewardType.Coins, 1200, ShopCurrency.Crystals, 100, null);
        CreateCard(daily, "Shop crystal 1", ShopRewardType.Crystals, 50, ShopCurrency.RealMoney, 1, "$0.99");
        CreateCard(daily, "Shop crystal 2", ShopRewardType.Crystals, 300, ShopCurrency.RealMoney, 1, "$4.99");
        CreateCard(daily, "Shop crystal 3", ShopRewardType.Crystals, 700, ShopCurrency.RealMoney, 1, "$9.99");

        CreateSectionHeader("TOKENS", content);
        RectTransform tokens = CreateGrid("TokensGrid", content);
        CreateTokenCard(tokens, "Shop Token Circus", "Circus");
        CreateTokenCard(tokens, "Shop Token Joker", "Joker");
        CreateTokenCard(tokens, "Shop Token Magicians", "Magicians");
        CreateTokenCard(tokens, "Shop Token Marionettes", "Marionettes");
        CreateTokenCard(tokens, "Shop Token Theater", "Theater");
        CreateCard(tokens, "Shop Tickets", ShopRewardType.Crystals, 5, ShopCurrency.Coins, 250, null);

        ShopToastUI toast = CreateToast(root);

        MakeBottomBarGlobal(shopPanel.transform);

        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("coinsBalanceText").objectReferenceValue = coinsText;
        so.FindProperty("crystalsBalanceText").objectReferenceValue = crystalsText;
        so.FindProperty("toast").objectReferenceValue = toast;
        so.ApplyModifiedPropertiesWithoutUndo();

        Scene scene = shopPanel.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root.gameObject;

        Debug.Log("[ShopUIBuilder] Shop UI built and scene saved.");
    }

    private static TMP_Text CreateCounter(string name, Transform parent, Sprite sprite)
    {
        RectTransform rect = CreateImage(name, parent, sprite, out Image image);
        rect.sizeDelta = new Vector2(300f, 110f);
        image.preserveAspect = true;
        image.raycastTarget = false;

        TMP_Text text = CreateText("Value", rect, "0", 42f, Gold, FontStyles.Bold);
        Stretch(text.rectTransform, 98f, 28f, 18f, 14f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = 42f;
        return text;
    }

    private static void CreateSectionHeader(string title, Transform parent)
    {
        RectTransform header = CreateRect("Header " + title, parent);
        AddLayoutElement(header.gameObject, -1f, 64f);
        HorizontalLayoutGroup layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 18f;
        layout.padding = new RectOffset(20, 20, 0, 0);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        Sprite divider = LoadSprite("Shop divider");

        RectTransform left = CreateImage("LineLeft", header, divider, out Image leftImage);
        leftImage.raycastTarget = false;
        LayoutElement leftLayout = AddLayoutElement(left.gameObject, 0f, 22f);
        leftLayout.flexibleWidth = 1f;

        TMP_Text text = CreateText("Title", header, title, 40f, DarkRed, FontStyles.Bold);
        text.enableWordWrapping = false;
        LayoutElement textLayout = text.gameObject.AddComponent<LayoutElement>();
        textLayout.preferredHeight = 64f;

        RectTransform right = CreateImage("LineRight", header, divider, out Image rightImage);
        rightImage.raycastTarget = false;
        LayoutElement rightLayout = AddLayoutElement(right.gameObject, 0f, 22f);
        rightLayout.flexibleWidth = 1f;
        right.localScale = new Vector3(-1f, 1f, 1f);
    }

    private static void CreateStarterPackRow(Transform parent)
    {
        RectTransform row = CreateRect("SpecialOffersRow", parent);
        AddLayoutElement(row.gameObject, -1f, 330f);

        Sprite arrow = LoadSprite("navigation arrow", "Assets/Sprite/Deck/");

        RectTransform leftArrow = CreateImage("ArrowLeft", row, arrow, out Image leftImage);
        leftArrow.anchorMin = leftArrow.anchorMax = new Vector2(0f, 0.5f);
        leftArrow.pivot = new Vector2(0f, 0.5f);
        leftArrow.anchoredPosition = new Vector2(8f, 0f);
        leftArrow.sizeDelta = new Vector2(54f, 90f);
        leftImage.raycastTarget = false;

        RectTransform rightArrow = CreateImage("ArrowRight", row, arrow, out Image rightImage);
        rightArrow.anchorMin = rightArrow.anchorMax = new Vector2(1f, 0.5f);
        rightArrow.pivot = new Vector2(0f, 0.5f);
        rightArrow.anchoredPosition = new Vector2(-8f, 0f);
        rightArrow.sizeDelta = new Vector2(54f, 90f);
        rightArrow.localScale = new Vector3(-1f, 1f, 1f);
        rightImage.raycastTarget = false;

        RectTransform banner = CreateImage("StarterPack", row, LoadSprite("starter pack 1"), out Image bannerImage);
        banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.5f);
        banner.sizeDelta = new Vector2(680f, 309f);
        bannerImage.preserveAspect = true;
        Button button = banner.gameObject.AddComponent<Button>();
        button.targetGraphic = bannerImage;

        TMP_Text title = CreateText("Title", banner, "STARTER\nPACK", 42f, Gold, FontStyles.Bold);
        SetAnchors(title.rectTransform, 0.52f, 0.60f, 0.97f, 0.90f);
        title.lineSpacing = -12f;

        TMP_Text crystals = CreateText("CrystalsAmount", banner, "x100", 28f, Cream, FontStyles.Bold);
        SetAnchors(crystals.rectTransform, 0.585f, 0.40f, 0.72f, 0.51f);
        crystals.alignment = TextAlignmentOptions.MidlineLeft;

        TMP_Text coins = CreateText("CoinsAmount", banner, "x1000", 28f, Cream, FontStyles.Bold);
        SetAnchors(coins.rectTransform, 0.79f, 0.40f, 0.97f, 0.51f);
        coins.alignment = TextAlignmentOptions.MidlineLeft;

        RectTransform priceButton = CreateImage("PriceButton", banner, LoadSprite("Button upd", "Assets/Sprite/UI/Buttons/"), out Image priceImage);
        SetAnchors(priceButton, 0.60f, 0.10f, 0.88f, 0.30f);
        priceImage.raycastTarget = false;

        TMP_Text price = CreateText("PriceText", priceButton, "$2.99", 30f, Gold, FontStyles.Bold);
        Stretch(price.rectTransform, 6f, 6f, 4f, 4f);

        ShopItemUI item = banner.gameObject.AddComponent<ShopItemUI>();
        item.rewardType = ShopRewardType.StarterPack;
        item.rewardAmount = 1;
        item.starterPackCoins = 1000;
        item.starterPackCrystals = 100;
        item.currency = ShopCurrency.RealMoney;
        item.realMoneyPrice = "$2.99";
        BindItem(item, button, price, null, null, banner);
    }

    private static RectTransform CreateGrid(string name, Transform parent)
    {
        RectTransform grid = CreateRect(name, parent);
        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(250f, 324f);
        layout.spacing = new Vector2(28f, 28f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 3;
        layout.childAlignment = TextAnchor.UpperCenter;
        AddLayoutElement(grid.gameObject, -1f, 324f * 2f + 28f);
        return grid;
    }

    private static void CreateTokenCard(Transform grid, string spriteName, string elementName)
    {
        ElementData element = AssetDatabase.LoadAssetAtPath<ElementData>(ElementsFolder + elementName + ".asset");
        if (element == null)
            Debug.LogWarning("[ShopUIBuilder] Element not found: " + elementName);

        CreateCard(grid, spriteName, ShopRewardType.ElementToken, 5, ShopCurrency.Coins, 50, null, element);
    }

    private static void CreateCard(Transform grid, string spriteName, ShopRewardType reward, int amount,
        ShopCurrency currency, int price, string realPrice, ElementData element = null)
    {
        RectTransform card = CreateImage(spriteName, grid, LoadSprite(spriteName), out Image cardImage);
        Button button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = cardImage;

        TMP_Text amountText = CreateText("AmountText", card, "x" + amount, 30f, Cream, FontStyles.Bold);
        SetAnchors(amountText.rectTransform, 0.05f, 0.235f, 0.95f, 0.335f);

        RectTransform priceGroup = CreateRect("Price", card);
        SetAnchors(priceGroup, 0.19f, 0.099f, 0.81f, 0.227f);
        HorizontalLayoutGroup layout = priceGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 6f;
        layout.padding = new RectOffset(4, 4, 4, 4);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        RectTransform icon = CreateImage("CurrencyIcon", priceGroup, null, out Image iconImage);
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        LayoutElement iconLayout = AddLayoutElement(icon.gameObject, 30f, 30f);
        iconLayout.minWidth = 30f;

        TMP_Text priceText = CreateText("PriceText", priceGroup, price.ToString(), 28f, Gold, FontStyles.Bold);
        priceText.enableWordWrapping = false;

        ShopItemUI item = card.gameObject.AddComponent<ShopItemUI>();
        item.rewardType = reward;
        item.rewardAmount = amount;
        item.element = element;
        item.currency = currency;
        item.price = price;
        item.realMoneyPrice = string.IsNullOrEmpty(realPrice) ? "$0.99" : realPrice;
        BindItem(item, button, priceText, iconImage, amountText, card);
    }

    private static ShopToastUI CreateToast(Transform parent)
    {
        RectTransform toastRect = CreateImage("ShopToast", parent, LoadSprite("text pop up"), out Image image);
        toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 0.5f);
        toastRect.anchoredPosition = new Vector2(0f, -40f);
        toastRect.sizeDelta = new Vector2(1060f, 98f);
        image.raycastTarget = false;
        toastRect.gameObject.AddComponent<CanvasGroup>();

        TMP_Text text = CreateText("Message", toastRect, "Not enough coins", 40f, Color.white, FontStyles.Bold);
        Stretch(text.rectTransform, 140f, 140f, 8f, 8f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 22f;
        text.fontSizeMax = 40f;

        ShopToastUI toast = toastRect.gameObject.AddComponent<ShopToastUI>();
        SerializedObject so = new SerializedObject(toast);
        so.FindProperty("messageText").objectReferenceValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();

        toastRect.SetAsLastSibling();
        toastRect.GetComponent<CanvasGroup>().alpha = 0f;
        return toast;
    }

    private static void BindItem(ShopItemUI item, Button button, TMP_Text priceText, Image icon, TMP_Text amountText, RectTransform animated)
    {
        SerializedObject so = new SerializedObject(item);
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("priceText").objectReferenceValue = priceText;
        so.FindProperty("currencyIcon").objectReferenceValue = icon;
        so.FindProperty("amountText").objectReferenceValue = amountText;
        so.FindProperty("coinIcon").objectReferenceValue = coinIcon;
        so.FindProperty("crystalIcon").objectReferenceValue = crystalIcon;
        so.FindProperty("animatedContent").objectReferenceValue = animated;
        so.ApplyModifiedPropertiesWithoutUndo();
        item.RefreshVisuals();
    }

    private static void MakeBottomBarGlobal(Transform shopPanel)
    {
        Transform pages = shopPanel.parent;
        Transform canvas = pages != null ? pages.parent : null;
        if (canvas == null) return;

        Transform bottomBar = canvas.Find("BottomBar");
        if (bottomBar == null)
        {
            Transform mainMenu = pages.Find("MainMenuPanel");
            bottomBar = mainMenu != null ? mainMenu.Find("BottomBar") : null;
            if (bottomBar == null)
            {
                Debug.LogWarning("[ShopUIBuilder] BottomBar not found.");
                return;
            }

            Undo.SetTransformParent(bottomBar, canvas, "Move BottomBar");
        }

        bottomBar.SetSiblingIndex(pages.GetSiblingIndex() + 1);

        Transform deckContent = pages.Find("DeckPanel/BG_Main");
        if (deckContent != null)
        {
            VerticalLayoutGroup deckLayout = deckContent.GetComponent<VerticalLayoutGroup>();
            if (deckLayout != null)
            {
                Undo.RecordObject(deckLayout, "Deck bottom padding");
                deckLayout.padding = new RectOffset(deckLayout.padding.left, deckLayout.padding.right,
                    deckLayout.padding.top, (int)BottomBarSpace + 15);
            }
        }
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static RectTransform CreateImage(string name, Transform parent, Sprite sprite, out Image image)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        return rect;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, Color color, FontStyles style)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        Stretch(rect, 0f, 0f, 0f, 0f);
        return text;
    }

    private static LayoutElement AddLayoutElement(GameObject go, float preferredWidth, float preferredHeight)
    {
        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = preferredWidth;
        element.preferredHeight = preferredHeight;
        return element;
    }

    private static void Stretch(RectTransform rect, float left, float right, float bottom, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetAnchors(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite LoadSprite(string fileName, string folder = ShopSpritesFolder)
    {
        string path = folder + fileName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning("[ShopUIBuilder] Sprite not found: " + path);
        return sprite;
    }

    private static TMP_FontAsset FindFont()
    {
        string[] guids = AssetDatabase.FindAssets("Cinzel t:TMP_FontAsset");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

        return TMP_Settings.defaultFontAsset;
    }

    private static void PrepareSprites()
    {
        string[] names =
        {
            "Icon coin", "Icon crystal", "SHOP panel", "Shop item bg", "text pop up", "Shop divider"
        };

        foreach (string fileName in names)
        {
            string path = ShopSpritesFolder + fileName + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (fileName == "SHOP panel")
            {
                Vector4 border = new Vector4(60f, 60f, 60f, 140f);
                if (importer.spriteBorder != border)
                {
                    importer.spriteBorder = border;
                    changed = true;
                }
            }

            if (changed) importer.SaveAndReimport();
        }
    }
}
#endif
