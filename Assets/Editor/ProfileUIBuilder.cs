#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ProfileUIBuilder
{
    private const string ProfileFolder = "Assets/Sprite/Profile/";
    private const string AvatarsFolder = "Assets/Resources/Avatars/";
    private const string ArenaScenePath = "Assets/Scenes/Arena.unity";

    private static readonly Color DarkRed = new Color(0.48f, 0.016f, 0.031f, 1f);
    private static readonly Color Gold = new Color(0.945f, 0.792f, 0.518f, 1f);

    private static TMP_FontAsset font;

    [MenuItem("Circus Rebels/Build Profile UI")]
    public static void Build()
    {
        MatchmakingUIController matchmaking = Object.FindObjectOfType<MatchmakingUIController>(true);
        if (matchmaking == null)
        {
            EditorUtility.DisplayDialog("Profile UI", "Open the Loby scene first.", "OK");
            return;
        }

        PrepareSprites();
        string[] fonts = AssetDatabase.FindAssets("Cinzel t:TMP_FontAsset");
        font = fonts.Length > 0 ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(fonts[0])) : null;

        BuildLoby(matchmaking);
        BuildArena();

        Debug.Log("[ProfileUIBuilder] Profile UI built in Loby and avatars added in Arena. Scenes saved.");
    }

    private static void BuildLoby(MatchmakingUIController matchmaking)
    {
        Transform mainMenu = matchmaking.transform;
        Transform canvasRoot = matchmaking.GetComponentInParent<Canvas>(true).rootCanvas.transform;
        Scene scene = mainMenu.gameObject.scene;

        Transform old = canvasRoot.Find("ProfilePopups");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        RectTransform container = NewRect("ProfilePopups", canvasRoot);
        Stretch(container, 0, 0, 0, 0);
        Transform bottomBar = canvasRoot.Find("BottomBar");
        Transform resourcePopup = canvasRoot.Find("ResourceInfoPopup");
        Transform after = resourcePopup != null ? resourcePopup : bottomBar;
        if (after != null) container.SetSiblingIndex(after.GetSiblingIndex() + 1);

        ProfilePopupUI ui = container.gameObject.AddComponent<ProfilePopupUI>();
        SerializedObject so = new SerializedObject(ui);

        Transform plate = mainMenu.Find("TopBar/ProfilePanel");
        if (plate != null)
        {
            Button plateButton = plate.GetComponent<Button>();
            if (plateButton == null) plateButton = plate.gameObject.AddComponent<Button>();
            Image plateImage = plate.GetComponent<Image>();
            if (plateImage != null) { plateImage.raycastTarget = true; plateButton.targetGraphic = plateImage; }
            so.FindProperty("openButton").objectReferenceValue = plateButton;
        }
        else
        {
            Debug.LogWarning("[ProfileUIBuilder] TopBar/ProfilePanel not found — profile button not connected.");
        }

        CanvasGroup profileRoot = NewPopupRoot("ProfileWindow", container, out Button profileDim);
        RectTransform profileWindow = NewImage("Window", profileRoot.transform, Load(ProfileFolder + "Profile bg"), out Image profileBg);
        Center(profileWindow, 0.5f, 0.5f, 900f, 634f);
        profileBg.preserveAspect = true;

        RectTransform avatar = NewImage("Avatar", profileWindow, Load(AvatarsFolder + "Placeholder"), out Image avatarImage);
        Center(avatar, 0.228f, 0.567f, 285f, 285f);
        avatarImage.preserveAspect = true;

        RectTransform avatarEdit = NewImage("AvatarEditButton", profileWindow, Load(ProfileFolder + "button white rename"), out Image avatarEditImage);
        Center(avatarEdit, 0.352f, 0.43f, 86f, 86f);
        Button avatarEditButton = AddButton(avatarEdit, avatarEditImage);

        RectTransform nameField = NewImage("NameField", profileWindow, Load(ProfileFolder + "rename string"), out Image nameFieldImage);
        Center(nameField, 0.668f, 0.514f, 426f, 68f);
        nameFieldImage.preserveAspect = true;
        Button nameEditButton = AddButton(nameField, nameFieldImage);
        TMP_Text nameText = NewText("NameText", nameField, "Player", 32f, DarkRed);
        Anchors(nameText.rectTransform, 0.06f, 0.08f, 0.82f, 0.92f);
        AutoSize(nameText, 16f, 32f);

        TMP_Text trophiesText = NewStatBox("Trophies", profileWindow, "cups prof", 0.2005f, out Button trophiesButton);
        TMP_Text winsText = NewStatBox("Wins", profileWindow, "winss prof", 0.4985f, out Button winsButton);
        TMP_Text cardsText = NewStatBox("OwnedCards", profileWindow, "cars prof", 0.7975f, out Button cardsButton);

        Button profileClose = NewCloseButton(profileWindow, 0.905f, 0.86f);

        CanvasGroup avatarRoot = NewPopupRoot("ChangeAvatarWindow", container, out Button avatarDim);
        RectTransform avatarWindow = NewChangeWindow(avatarRoot.transform, "AVATAR", "SAVE", out Button saveAvatar);
        Button[] options = new Button[PlayerProfileStore.AvatarCount];
        float[] xs = { 0.18f, 0.5f, 0.82f };
        for (int i = 0; i < options.Length; i++)
        {
            RectTransform option = NewImage("Avatar" + (i + 1), avatarWindow, Load(AvatarsFolder + "PFP" + (i + 1)), out Image optionImage);
            Center(option, xs[i], 0.47f, 200f, 200f);
            optionImage.preserveAspect = true;
            options[i] = AddButton(option, optionImage);
            options[i].transition = Selectable.Transition.None;
        }
        Button avatarClose = NewCloseButton(avatarWindow, 0.905f, 0.84f);

        CanvasGroup nameRoot = NewPopupRoot("ChangeNameWindow", container, out Button nameDim);
        RectTransform nameWindow = NewChangeWindow(nameRoot.transform, "NAME", "SAVE", out Button saveName);
        TMP_InputField input = NewInputField(nameWindow);
        Button nameClose = NewCloseButton(nameWindow, 0.905f, 0.84f);

        RectTransform priceRow = NewRect("Price", nameWindow);
        Center(priceRow, 0.5f, 0.34f, 300f, 60f);
        HorizontalLayoutGroup priceLayout = priceRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        priceLayout.childAlignment = TextAnchor.MiddleCenter;
        priceLayout.spacing = 12f;
        priceLayout.childControlWidth = true;
        priceLayout.childControlHeight = true;
        priceLayout.childForceExpandWidth = false;
        priceLayout.childForceExpandHeight = false;
        RectTransform crystal = NewImage("CrystalIcon", priceRow, Load("Assets/Sprite/Shop/Icon crystal"), out Image crystalImage);
        crystalImage.preserveAspect = true;
        crystalImage.raycastTarget = false;
        LayoutElement crystalLayout = crystal.gameObject.AddComponent<LayoutElement>();
        crystalLayout.preferredWidth = 52f;
        crystalLayout.preferredHeight = 46f;
        TMP_Text priceText = NewText("PriceText", priceRow, "x100", 40f, DarkRed);
        priceText.enableWordWrapping = false;

        RectTransform tip = NewImage("StatTooltip", container, Load(ProfileFolder + "Tooltip white"), out Image tipImage);
        tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0.5f);
        tip.pivot = new Vector2(0.5f, 0f);
        tip.sizeDelta = new Vector2(360f, 96f);
        tipImage.type = Image.Type.Sliced;
        tipImage.raycastTarget = false;
        CanvasGroup tipGroup = tip.gameObject.AddComponent<CanvasGroup>();
        tipGroup.alpha = 0f;
        tipGroup.blocksRaycasts = false;
        TMP_Text tipText = NewText("Text", tip, "Trophies: 0", 32f, DarkRed);
        Stretch(tipText.rectTransform, 20f, 20f, 10f, 10f);
        AutoSize(tipText, 16f, 32f);

        ShopToastUI toast = NewToast(container);

        so.FindProperty("profileRoot").objectReferenceValue = profileRoot;
        so.FindProperty("profileWindow").objectReferenceValue = profileWindow;
        so.FindProperty("avatarImage").objectReferenceValue = avatarImage;
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.FindProperty("trophiesText").objectReferenceValue = trophiesText;
        so.FindProperty("winsText").objectReferenceValue = winsText;
        so.FindProperty("cardsText").objectReferenceValue = cardsText;
        so.FindProperty("avatarEditButton").objectReferenceValue = avatarEditButton;
        so.FindProperty("nameEditButton").objectReferenceValue = nameEditButton;
        so.FindProperty("trophiesButton").objectReferenceValue = trophiesButton;
        so.FindProperty("winsButton").objectReferenceValue = winsButton;
        so.FindProperty("cardsButton").objectReferenceValue = cardsButton;
        so.FindProperty("profileCloseButton").objectReferenceValue = profileClose;
        so.FindProperty("profileDimButton").objectReferenceValue = profileDim;

        so.FindProperty("avatarRoot").objectReferenceValue = avatarRoot;
        so.FindProperty("avatarWindow").objectReferenceValue = avatarWindow;
        SerializedProperty optionsProperty = so.FindProperty("avatarOptions");
        optionsProperty.arraySize = options.Length;
        for (int i = 0; i < options.Length; i++)
            optionsProperty.GetArrayElementAtIndex(i).objectReferenceValue = options[i];
        so.FindProperty("saveAvatarButton").objectReferenceValue = saveAvatar;
        so.FindProperty("avatarCloseButton").objectReferenceValue = avatarClose;
        so.FindProperty("avatarDimButton").objectReferenceValue = avatarDim;

        so.FindProperty("nameRoot").objectReferenceValue = nameRoot;
        so.FindProperty("nameWindow").objectReferenceValue = nameWindow;
        so.FindProperty("nameInput").objectReferenceValue = input;
        so.FindProperty("priceText").objectReferenceValue = priceText;
        so.FindProperty("saveNameButton").objectReferenceValue = saveName;
        so.FindProperty("nameCloseButton").objectReferenceValue = nameClose;
        so.FindProperty("nameDimButton").objectReferenceValue = nameDim;

        so.FindProperty("tooltip").objectReferenceValue = tipGroup;
        so.FindProperty("tooltipText").objectReferenceValue = tipText;
        so.FindProperty("toast").objectReferenceValue = toast;
        so.ApplyModifiedPropertiesWithoutUndo();

        profileRoot.gameObject.SetActive(false);
        avatarRoot.gameObject.SetActive(false);
        nameRoot.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static TMP_Text NewStatBox(string name, Transform window, string sprite, float centerX, out Button button)
    {
        RectTransform box = NewImage(name, window, Load(ProfileFolder + sprite), out Image image);
        Center(box, centerX, 0.20f, 221f, 92f);
        image.preserveAspect = true;
        button = AddButton(box, image);

        TMP_Text value = NewText("Value", box, "0", 36f, DarkRed);
        Anchors(value.rectTransform, 0.40f, 0.1f, 0.95f, 0.9f);
        AutoSize(value, 16f, 36f);
        return value;
    }

    private static RectTransform NewChangeWindow(Transform root, string title, string buttonLabel, out Button saveButton)
    {
        RectTransform window = NewImage("Window", root, Load(ProfileFolder + "CHANGE Name or pfp bg"), out Image bg);
        Center(window, 0.5f, 0.5f, 900f, 543f);
        bg.preserveAspect = true;

        TMP_Text titleText = NewText("Title", window, title, 44f, DarkRed);
        Anchors(titleText.rectTransform, 0.25f, 0.74f, 0.75f, 0.91f);
        AutoSize(titleText, 20f, 44f);

        RectTransform save = NewImage("SaveButton", window, null, out Image saveImage);
        Anchors(save, 0.335f, 0.06f, 0.665f, 0.265f);
        saveImage.color = new Color(1f, 1f, 1f, 0f);
        saveButton = save.gameObject.AddComponent<Button>();
        saveButton.targetGraphic = saveImage;
        saveButton.transition = Selectable.Transition.None;
        TMP_Text label = NewText("Label", save, buttonLabel, 40f, Gold);
        Stretch(label.rectTransform, 40f, 40f, 8f, 8f);
        AutoSize(label, 18f, 40f);
        return window;
    }

    private static TMP_InputField NewInputField(Transform window)
    {
        GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        go.name = "NameInput";
        go.layer = window.gameObject.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(window, false);
        Center(rect, 0.5f, 0.53f, 640f, 101f);

        Image image = go.GetComponent<Image>();
        image.sprite = Load(ProfileFolder + "rename string");
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;

        TMP_InputField input = go.GetComponent<TMP_InputField>();
        RectTransform textArea = input.textViewport;
        if (textArea != null)
        {
            textArea.anchorMin = Vector2.zero;
            textArea.anchorMax = Vector2.one;
            textArea.offsetMin = new Vector2(40f, 12f);
            textArea.offsetMax = new Vector2(-115f, -12f);
        }

        StyleInputText(input.textComponent, DarkRed, 38f);
        StyleInputText(input.placeholder as TMP_Text, new Color(DarkRed.r, DarkRed.g, DarkRed.b, 0.45f), 34f);
        if (input.placeholder is TMP_Text placeholder) placeholder.text = "Enter new name";
        input.characterLimit = 16;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.fontAsset = font;
        return input;
    }

    private static void StyleInputText(TMP_Text text, Color color, float size)
    {
        if (text == null) return;
        if (font != null) text.font = font;
        text.color = color;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableWordWrapping = false;
    }

    private static CanvasGroup NewPopupRoot(string name, Transform parent, out Button dimButton)
    {
        RectTransform root = NewRect(name, parent);
        Stretch(root, 0, 0, 0, 0);
        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();

        RectTransform dim = NewImage("Dim", root, null, out Image dimImage);
        Stretch(dim, 0, 0, 0, 0);
        dimImage.color = new Color(0f, 0f, 0f, 0.55f);
        dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.targetGraphic = dimImage;
        return group;
    }

    private static Button NewCloseButton(Transform window, float x, float y)
    {
        RectTransform close = NewImage("CloseButton", window, Load("Assets/Sprite/UI/Buttons/Button Close upd"), out Image image);
        Center(close, x, y, 96f, 96f);
        return AddButton(close, image);
    }

    private static ShopToastUI NewToast(Transform parent)
    {
        RectTransform rect = NewImage("ProfileToast", parent, Load("Assets/Sprite/Shop/text pop up"), out Image image);
        Center(rect, 0.5f, 0.5f, 1060f, 104f);
        rect.anchoredPosition = new Vector2(0f, -420f);
        image.raycastTarget = false;
        CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        TMP_Text text = NewText("Message", rect, "Name changed!", 40f, Color.white);
        Stretch(text.rectTransform, 150f, 150f, 8f, 8f);
        AutoSize(text, 20f, 40f);

        ShopToastUI toast = rect.gameObject.AddComponent<ShopToastUI>();
        SerializedObject toastSo = new SerializedObject(toast);
        toastSo.FindProperty("messageText").objectReferenceValue = text;
        toastSo.ApplyModifiedPropertiesWithoutUndo();
        return toast;
    }

    private static void BuildArena()
    {
        Scene arena = SceneManager.GetSceneByPath(ArenaScenePath);
        bool openedHere = false;
        if (!arena.IsValid() || !arena.isLoaded)
        {
            arena = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        int added = 0;
        foreach (GameObject rootObject in arena.GetRootGameObjects())
        {
            foreach (string windowName in new[] { "MatchStartWindow", "MatchResultWindow" })
            {
                Transform panel = FindDeep(rootObject.transform, windowName);
                if (panel == null) continue;

                Transform top = FindDeep(panel, "TopPlayerBar");
                Transform bottom = FindDeep(panel, "BottomPlayerBar");
                if (top != null) { AddBarAvatar(top, "OpponentAvatar", 0.676f, 0.898f); added++; }
                if (bottom != null) { AddBarAvatar(bottom, "PlayerAvatar", 0.087f, 0.309f); added++; }
            }
        }

        EditorSceneManager.MarkSceneDirty(arena);
        EditorSceneManager.SaveScene(arena);
        if (openedHere) EditorSceneManager.CloseScene(arena, true);

        Debug.Log("[ProfileUIBuilder] Avatars added to match bars in Arena: " + added);
    }

    private static void AddBarAvatar(Transform bar, string avatarName, float minX, float maxX)
    {
        Transform oldArea = bar.Find("AvatarArea");
        if (oldArea != null) Object.DestroyImmediate(oldArea.gameObject);

        RectTransform area = NewRect("AvatarArea", bar);
        Stretch(area, 0, 0, 0, 0);
        AspectRatioFitter fitter = area.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 596f / 153f;

        RectTransform avatar = NewImage(avatarName, area, Load(AvatarsFolder + "Placeholder"), out Image image);
        float insetX = (maxX - minX) * 0.03f;
        Anchors(avatar, minX + insetX, 0.09f, maxX - insetX, 0.915f);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform NewImage(string name, Transform parent, Sprite sprite, out Image image)
    {
        RectTransform rect = NewRect(name, parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        return rect;
    }

    private static TMP_Text NewText(string name, Transform parent, string value, float size, Color color)
    {
        RectTransform rect = NewRect(name, parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        Stretch(rect, 0, 0, 0, 0);
        return text;
    }

    private static Button AddButton(RectTransform rect, Image image)
    {
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    private static void AutoSize(TMP_Text text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
        text.enableWordWrapping = false;
    }

    private static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(x, y);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Anchors(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float left, float right, float bottom, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static Sprite Load(string pathWithoutExtension)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pathWithoutExtension + ".png");
        if (sprite == null) Debug.LogWarning("[ProfileUIBuilder] Sprite not found: " + pathWithoutExtension + ".png");
        return sprite;
    }

    private static void PrepareSprites()
    {
        string[] paths =
        {
            ProfileFolder + "Profile bg.png", ProfileFolder + "CHANGE Name or pfp bg.png",
            ProfileFolder + "button white rename.png", ProfileFolder + "rename string.png",
            ProfileFolder + "cups prof.png", ProfileFolder + "winss prof.png", ProfileFolder + "cars prof.png",
            ProfileFolder + "Tooltip white.png",
            AvatarsFolder + "PFP1.png", AvatarsFolder + "PFP2.png", AvatarsFolder + "PFP3.png", AvatarsFolder + "Placeholder.png"
        };

        foreach (string path in paths)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning("[ProfileUIBuilder] Missing image: " + path); continue; }

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }

            if (path.EndsWith("Tooltip white.png"))
            {
                Vector4 border = new Vector4(30f, 30f, 30f, 30f);
                if (importer.spriteBorder != border) { importer.spriteBorder = border; changed = true; }
            }

            if (changed) importer.SaveAndReimport();
        }
    }
}
#endif
