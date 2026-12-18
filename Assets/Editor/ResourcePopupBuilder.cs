#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ResourcePopupBuilder
{
    private static readonly Color DarkRed = new Color(0.48f, 0.016f, 0.031f, 1f);

    [MenuItem("Circus Rebels/Build Resource Info Popup")]
    public static void Build()
    {
        ResourceInventoryUI inventory = Object.FindObjectOfType<ResourceInventoryUI>(true);
        if (inventory == null)
        {
            EditorUtility.DisplayDialog("Resource Info Popup", "ResourceInventoryUI not found. Open the Loby scene first.", "OK");
            return;
        }

        Canvas canvas = inventory.GetComponentInParent<Canvas>(true);
        Transform canvasRoot = canvas != null ? canvas.rootCanvas.transform : null;
        if (canvasRoot == null)
        {
            EditorUtility.DisplayDialog("Resource Info Popup", "Canvas not found.", "OK");
            return;
        }

        PrepareSprite("Assets/Sprite/Deck/Resource info panel.png");

        Transform old = canvasRoot.Find("ResourceInfoPopup");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        TMP_FontAsset font = null;
        string[] fonts = AssetDatabase.FindAssets("Cinzel t:TMP_FontAsset");
        if (fonts.Length > 0)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(fonts[0]));

        RectTransform root = NewRect("ResourceInfoPopup", canvasRoot);
        Stretch(root);
        root.gameObject.AddComponent<CanvasGroup>();
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Resource Info Popup");

        Transform bottomBar = canvasRoot.Find("BottomBar");
        Transform pages = canvasRoot.Find("PagesContainer");
        if (bottomBar != null) root.SetSiblingIndex(bottomBar.GetSiblingIndex() + 1);
        else if (pages != null) root.SetSiblingIndex(pages.GetSiblingIndex() + 1);

        RectTransform dim = NewImage("Dim", root, null, out Image dimImage);
        Stretch(dim);
        dimImage.color = new Color(0f, 0f, 0f, 0.55f);
        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;

        RectTransform window = NewImage("Window", root, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/Deck/Resource info panel.png"), out Image windowImage);
        window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
        window.sizeDelta = new Vector2(800f, 903f);
        windowImage.preserveAspect = true;
        windowImage.raycastTarget = true;

        RectTransform icon = NewImage("TokenIcon", window, null, out Image iconImage);
        SetAnchors(icon, 0.335f, 0.52f, 0.665f, 0.86f);
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        TMP_Text count = NewText("CountText", window, "300/500", 34f, DarkRed, font);
        SetAnchors(count.rectTransform, 0.30f, 0.405f, 0.70f, 0.49f);

        TMP_Text title = NewText("TitleText", window, "Token Joker", 54f, DarkRed, font);
        SetAnchors(title.rectTransform, 0.08f, 0.275f, 0.92f, 0.375f);
        title.enableAutoSizing = true;
        title.fontSizeMin = 30f;
        title.fontSizeMax = 54f;

        TMP_Text description = NewText("DescriptionText", window, "Spend these tokens to upgrade your Joker cards.", 38f, DarkRed, font);
        SetAnchors(description.rectTransform, 0.10f, 0.06f, 0.90f, 0.235f);
        description.enableAutoSizing = true;
        description.fontSizeMin = 22f;
        description.fontSizeMax = 38f;
        description.enableWordWrapping = true;

        RectTransform close = NewImage("CloseButton", window, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/UI/Buttons/Button Close upd.png"), out Image closeImage);
        close.anchorMin = close.anchorMax = new Vector2(1f, 1f);
        close.anchoredPosition = new Vector2(-20f, -20f);
        close.sizeDelta = new Vector2(120f, 120f);
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;

        ResourceInfoPopupUI popup = root.gameObject.AddComponent<ResourceInfoPopupUI>();
        SerializedObject so = new SerializedObject(popup);
        so.FindProperty("window").objectReferenceValue = window;
        so.FindProperty("iconImage").objectReferenceValue = iconImage;
        so.FindProperty("countText").objectReferenceValue = count;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("descriptionText").objectReferenceValue = description;
        so.FindProperty("closeButton").objectReferenceValue = closeButton;
        so.FindProperty("dimButton").objectReferenceValue = dimButton;
        so.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject inventorySo = new SerializedObject(inventory);
        inventorySo.FindProperty("infoPopup").objectReferenceValue = popup;
        inventorySo.ApplyModifiedPropertiesWithoutUndo();

        root.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(inventory.gameObject.scene);
        EditorSceneManager.SaveScene(inventory.gameObject.scene);
        Debug.Log("[ResourcePopupBuilder] Resource info popup built and scene saved.");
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

    private static TMP_Text NewText(string name, Transform parent, string value, float size, Color color, TMP_FontAsset font)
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
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetAnchors(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void PrepareSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
        if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (changed) importer.SaveAndReimport();
    }
}
#endif
