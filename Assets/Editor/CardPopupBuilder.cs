#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CardPopupBuilder
{
    private const string Folder = "Assets/Sprite/Deck/";
    private static readonly Color DarkRed = new Color(0.55f, 0.07f, 0.08f, 1f);
    private static readonly Color Gold = new Color(0.945f, 0.792f, 0.518f, 1f);

    [MenuItem("Circus Rebels/Build Card Action Popup")]
    public static void Build()
    {
        CardActionPopupUI popup = Object.FindObjectOfType<CardActionPopupUI>(true);
        if (popup == null)
        {
            EditorUtility.DisplayDialog("Card Action Popup", "CardActionPopupUI not found. Open the Loby scene first.", "OK");
            return;
        }

        PrepareSprite("Card popup bg", new Vector4(22f, 22f, 22f, 22f));
        PrepareSprite("Button info white", Vector4.zero);
        PrepareSprite("Button use red", Vector4.zero);

        Undo.RegisterFullObjectHierarchyUndo(popup.gameObject, "Build Card Action Popup");

        RectTransform root = popup.transform as RectTransform;
        Transform frameTransform = root.Find("ActionFrame");
        if (frameTransform == null)
        {
            EditorUtility.DisplayDialog("Card Action Popup", "ActionFrame not found inside CardActionPopup.", "OK");
            return;
        }

        RectTransform frame = frameTransform as RectTransform;
        frame.anchorMin = Vector2.zero;
        frame.anchorMax = Vector2.one;
        frame.offsetMin = Vector2.zero;
        frame.offsetMax = Vector2.zero;
        frame.localScale = Vector3.one;

        Image frameImage = frame.GetComponent<Image>();
        if (frameImage == null) frameImage = frame.gameObject.AddComponent<Image>();
        frameImage.sprite = Load("Card popup bg");
        frameImage.type = Image.Type.Sliced;
        frameImage.pixelsPerUnitMultiplier = 0.8f;
        frameImage.color = Color.white;
        frameImage.raycastTarget = true;
        frameImage.enabled = true;

        VerticalLayoutGroup layout = frame.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = frame.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.padding = new RectOffset(14, 14, 14, 14);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        Transform slotTransform = frame.Find("CardSlot");
        RectTransform slot;
        if (slotTransform == null)
        {
            GameObject slotObject = new GameObject("CardSlot", typeof(RectTransform), typeof(LayoutElement));
            slotObject.layer = frame.gameObject.layer;
            slot = slotObject.GetComponent<RectTransform>();
            slot.SetParent(frame, false);
        }
        else
        {
            slot = slotTransform as RectTransform;
        }
        slot.SetAsFirstSibling();
        LayoutElement slotLayout = slot.GetComponent<LayoutElement>();
        slotLayout.preferredWidth = 200f;
        slotLayout.preferredHeight = 280f;

        StyleButton(frame.Find("InfoButton"), "Button info white", "INFO", DarkRed);
        StyleButton(frame.Find("UseButton"), "Button use red", "USE", Gold);

        SerializedObject so = new SerializedObject(popup);
        so.FindProperty("popupFrame").objectReferenceValue = root;
        so.FindProperty("dimBackground").objectReferenceValue = null;
        so.FindProperty("cardSlot").objectReferenceValue = slot;
        so.FindProperty("frameLayout").objectReferenceValue = layout;
        so.FindProperty("wrapAroundCard").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(228f, 450f);

        EditorSceneManager.MarkSceneDirty(popup.gameObject.scene);
        EditorSceneManager.SaveScene(popup.gameObject.scene);
        Selection.activeGameObject = popup.gameObject;
        Debug.Log("[CardPopupBuilder] Card action popup styled and scene saved.");
    }

    private static void StyleButton(Transform buttonTransform, string spriteName, string label, Color textColor)
    {
        if (buttonTransform == null)
        {
            Debug.LogWarning("[CardPopupBuilder] Button not found for " + label);
            return;
        }

        Image image = buttonTransform.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = Load(spriteName);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
        }

        LayoutElement element = buttonTransform.GetComponent<LayoutElement>();
        if (element == null) element = buttonTransform.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = 172f;
        element.preferredHeight = 63f;

        TMP_Text text = buttonTransform.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10f, 4f);
            rect.offsetMax = new Vector2(-10f, -4f);
            text.text = label;
            text.color = textColor;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = 34f;
            text.fontSize = 34f;
            text.enableWordWrapping = false;
        }
    }

    private static Sprite Load(string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
        if (sprite == null) Debug.LogWarning("[CardPopupBuilder] Sprite not found: " + Folder + name + ".png");
        return sprite;
    }

    private static void PrepareSprite(string name, Vector4 border)
    {
        TextureImporter importer = AssetImporter.GetAtPath(Folder + name + ".png") as TextureImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
        if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.spriteBorder != border) { importer.spriteBorder = border; changed = true; }
        if (changed) importer.SaveAndReimport();
    }
}
#endif
