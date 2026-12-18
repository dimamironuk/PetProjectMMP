#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class MenuExtrasBuilder
{
    [MenuItem("Circus Rebels/Build Menu Extras")]
    public static void Build()
    {
        MatchmakingUIController matchmaking = Object.FindObjectOfType<MatchmakingUIController>(true);
        if (matchmaking == null)
        {
            EditorUtility.DisplayDialog("Menu Extras", "MatchmakingUIController not found. Open the Loby scene first.", "OK");
            return;
        }

        PrepareSprite("Assets/Sprite/UI/Buttons/Button Close upd.png");

        Transform mainMenu = matchmaking.transform;
        Undo.RegisterFullObjectHierarchyUndo(mainMenu.gameObject, "Build Menu Extras");

        SerializedObject so = new SerializedObject(matchmaking);

        Transform oldToast = mainMenu.Find("ErrorToast");
        if (oldToast != null) Object.DestroyImmediate(oldToast.gameObject);

        RectTransform playRect = null;
        Object playButton = so.FindProperty("playButton").objectReferenceValue;
        if (playButton is Component playComponent) playRect = playComponent.transform as RectTransform;

        ShopToastUI toast = CreateToast(mainMenu, playRect);
        so.FindProperty("errorToast").objectReferenceValue = toast;

        Transform menuBackground = mainMenu.Find("MenuBackground");
        if (menuBackground != null)
        {
            CanvasGroup group = menuBackground.GetComponent<CanvasGroup>();
            if (group == null) group = menuBackground.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            SerializedProperty hideList = so.FindProperty("hideWhileSearching");
            bool alreadyInList = false;
            for (int i = 0; i < hideList.arraySize; i++)
                if (hideList.GetArrayElementAtIndex(i).objectReferenceValue == group) alreadyInList = true;

            if (!alreadyInList)
            {
                hideList.arraySize++;
                hideList.GetArrayElementAtIndex(hideList.arraySize - 1).objectReferenceValue = group;
            }
        }
        else
        {
            Debug.LogWarning("[MenuExtrasBuilder] MenuBackground not found in MainMenuPanel.");
        }

        so.ApplyModifiedPropertiesWithoutUndo();

        Transform center = mainMenu.Find("Center");
        Sprite nicknamePlate = null;
        Transform profile = mainMenu.Find("TopBar/ProfilePanel");
        if (profile != null && profile.GetComponent<Image>() != null)
            nicknamePlate = profile.GetComponent<Image>().sprite;

        if (center != null)
        {
            RectTransform plate = center.Find("BG_StatusText") as RectTransform;
            if (plate != null)
            {
                plate.anchoredPosition = new Vector2(0f, 360f);
                plate.sizeDelta = new Vector2(700f, 238f);
                Image plateImage = plate.GetComponent<Image>();
                if (plateImage != null && nicknamePlate != null)
                {
                    plateImage.sprite = nicknamePlate;
                    plateImage.type = Image.Type.Simple;
                    plateImage.preserveAspect = false;
                }

                TMP_Text status = plate.GetComponentInChildren<TMP_Text>(true);
                if (status != null)
                {
                    RectTransform statusRect = status.rectTransform;
                    statusRect.anchorMin = Vector2.zero;
                    statusRect.anchorMax = Vector2.one;
                    statusRect.offsetMin = new Vector2(70f, 45f);
                    statusRect.offsetMax = new Vector2(-70f, -45f);
                }

                RectTransform shadow = plate.Find("SearchIconShadow") as RectTransform;
                if (shadow != null) shadow.anchoredPosition = new Vector2(-20f, -520f);
            }

            RectTransform icon = center.Find("SearchIcon") as RectTransform;
            if (icon != null) icon.anchoredPosition = new Vector2(0f, -160f);
        }

        RectTransform cancel = mainMenu.Find("Cancel") as RectTransform;
        if (cancel != null) cancel.anchoredPosition = new Vector2(0f, -450f);

        Sprite newClose = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/UI/Buttons/Button Close upd.png");
        int swapped = 0;
        if (newClose != null)
        {
            foreach (Image image in Object.FindObjectsOfType<Image>(true))
            {
                if (image.sprite != null && image.sprite.name == "Button Close" && image.gameObject.scene == mainMenu.gameObject.scene)
                {
                    Undo.RecordObject(image, "Swap close button");
                    image.sprite = newClose;
                    swapped++;
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(mainMenu.gameObject.scene);
        EditorSceneManager.SaveScene(mainMenu.gameObject.scene);
        Debug.Log("[MenuExtrasBuilder] Done. Close buttons swapped: " + swapped + ". Scene saved.");
    }

    private static ShopToastUI CreateToast(Transform parent, RectTransform playRect)
    {
        GameObject go = new GameObject("ErrorToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        go.layer = parent.gameObject.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1060f, 110f);

        if (playRect != null && playRect.parent == parent)
        {
            rect.anchorMin = playRect.anchorMin;
            rect.anchorMax = playRect.anchorMax;
            rect.anchoredPosition = playRect.anchoredPosition + new Vector2(0f, playRect.rect.height * 0.5f + 90f);
        }
        else
        {
            rect.anchoredPosition = new Vector2(0f, -150f);
        }

        Image image = go.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/Shop/text pop up.png");
        image.raycastTarget = false;

        GameObject textGo = new GameObject("Message", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.layer = go.layer;
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.SetParent(rect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(150f, 8f);
        textRect.offsetMax = new Vector2(-150f, -8f);

        TextMeshProUGUI text = textGo.GetComponent<TextMeshProUGUI>();
        string[] fonts = AssetDatabase.FindAssets("Cinzel t:TMP_FontAsset");
        if (fonts.Length > 0)
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(fonts[0]));
        text.text = "Add 3 characters to your deck to play";
        text.color = Color.white;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 20f;
        text.fontSizeMax = 40f;
        text.raycastTarget = false;

        ShopToastUI toast = go.AddComponent<ShopToastUI>();
        SerializedObject toastSo = new SerializedObject(toast);
        toastSo.FindProperty("messageText").objectReferenceValue = text;
        toastSo.FindProperty("visibleDuration").floatValue = 2.4f;
        toastSo.ApplyModifiedPropertiesWithoutUndo();

        go.GetComponent<CanvasGroup>().alpha = 0f;
        rect.SetAsLastSibling();
        return toast;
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
