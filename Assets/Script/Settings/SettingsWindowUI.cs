using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using UnityEngine.Serialization;
using Zenject;

public class SettingsWindowUI : MonoBehaviour
{
    [Header("UI Structure & Animation")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform windowPanel;
    [SerializeField] private float animDuration = 0.3f;

    [Header("Open / Close Buttons")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    [Header("Global Volume - All Game Audio")]
    [FormerlySerializedAs("musicSlider")]
    [SerializeField] private Slider volumeSlider;

    [Header("Settings Toggles")]
    [SerializeField] private Toggle vibrationToggle;
    [SerializeField] private Toggle notificationsToggle;
    [SerializeField] private Toggle batterySaverToggle;

    [Header("Toggle Handles")]
    [SerializeField] private RectTransform vibrationHandle;
    [SerializeField] private RectTransform notificationsHandle;
    [SerializeField] private RectTransform batterySaverHandle;
    [SerializeField] private Graphic vibrationTrack;
    [SerializeField] private Graphic notificationsTrack;
    [SerializeField] private Graphic batterySaverTrack;
    [SerializeField] private float toggleAnimDuration = 0.2f;
    [SerializeField] private float toggleHandlePadding = 3f;
    [SerializeField] private Color toggleOnColor = new Color32(105, 10, 8, 255);
    [SerializeField] private Color toggleOffColor = new Color32(157, 105, 75, 255);

    [Header("Dropdowns")]
    [SerializeField] private TMP_Dropdown fpsDropdown;
    [SerializeField] private TMP_Dropdown languageDropdown;

    private static readonly int[] FpsValues = { 30, 60, 90, 120, -1 };

    private ISettingsService settingsService;
    private readonly List<Locale> availableLocales = new List<Locale>();
    private bool isLanguageDropdownInitializing;
    private bool isFpsDropdownInitializing;
    private bool suppressServiceRefresh;

    [Inject]
    public void Construct(ISettingsService settingsService)
    {
        this.settingsService = settingsService;
    }

    private void Awake()
    {
        ResolveReferences();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }

        if (windowPanel != null)
            windowPanel.localScale = Vector3.one * 0.8f;
    }

    private void OnEnable()
    {
        ResolveReferences();
        BindOpenClose();
        BindControls();
        InitializeFpsDropdown();
        StartCoroutine(InitLanguageDropdown());
        RefreshFromService();
    }

    private void OnDisable()
    {
        UnbindControls();
        KillToggleTweens();
        settingsService?.Save();
    }

    public void OpenWindow()
    {
        gameObject.SetActive(true);
        RefreshFromService();

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.DOFade(1f, animDuration);
            canvasGroup.blocksRaycasts = true;
        }

        if (windowPanel != null)
        {
            windowPanel.DOKill();
            windowPanel.localScale = Vector3.one * 0.8f;
            windowPanel.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack);
        }
    }

    public void CloseWindow()
    {
        settingsService?.Save();

        if (canvasGroup == null)
        {
            gameObject.SetActive(false);
            return;
        }

        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, animDuration).OnComplete(() =>
        {
            canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        });

        if (windowPanel != null)
        {
            windowPanel.DOKill();
            windowPanel.DOScale(Vector3.one * 0.8f, animDuration).SetEase(Ease.InBack);
        }
    }

    private void ResolveReferences()
    {
        if (fpsDropdown == null)
            fpsDropdown = FindDropdownByName("fps");

        if (languageDropdown == null)
            languageDropdown = FindDropdownByName("language");

        if (volumeSlider == null)
            volumeSlider = FindSliderByName("volume") ?? FindSliderByName("sound") ?? FindSliderByName("music");

        if (vibrationToggle == null)
            vibrationToggle = FindToggleByName("vibration");

        if (notificationsToggle == null)
            notificationsToggle = FindToggleByName("notification");

        if (batterySaverToggle == null)
            batterySaverToggle = FindToggleByName("saving") ?? FindToggleByName("battery");

        vibrationHandle = ResolveToggleHandle(vibrationToggle, vibrationHandle);
        notificationsHandle = ResolveToggleHandle(notificationsToggle, notificationsHandle);
        batterySaverHandle = ResolveToggleHandle(batterySaverToggle, batterySaverHandle);

        if (vibrationTrack == null && vibrationToggle != null)
            vibrationTrack = vibrationToggle.targetGraphic as Graphic;

        if (notificationsTrack == null && notificationsToggle != null)
            notificationsTrack = notificationsToggle.targetGraphic as Graphic;

        if (batterySaverTrack == null && batterySaverToggle != null)
            batterySaverTrack = batterySaverToggle.targetGraphic as Graphic;

        vibrationHandle = PrepareToggleVisuals(vibrationToggle, vibrationHandle, vibrationTrack);
        notificationsHandle = PrepareToggleVisuals(notificationsToggle, notificationsHandle, notificationsTrack);
        batterySaverHandle = PrepareToggleVisuals(batterySaverToggle, batterySaverHandle, batterySaverTrack);
    }

    private static RectTransform PrepareToggleVisuals(Toggle toggle, RectTransform handle, Graphic track)
    {
        if (toggle == null)
            return handle;

        toggle.transition = Selectable.Transition.None;
        toggle.toggleTransition = Toggle.ToggleTransition.None;

        Graphic checkGraphic = toggle.graphic;
        if (checkGraphic != null)
        {
            if (handle == null && checkGraphic != track && checkGraphic.rectTransform != toggle.transform)
                handle = checkGraphic.rectTransform;

            bool isHandleVisual = handle != null &&
                (checkGraphic.rectTransform == handle ||
                 checkGraphic.transform.IsChildOf(handle) ||
                 handle.IsChildOf(checkGraphic.transform));

            if (isHandleVisual)
            {
                toggle.graphic = null;
                checkGraphic.CrossFadeAlpha(1f, 0f, true);
                checkGraphic.canvasRenderer.SetAlpha(1f);
            }
        }

        if (handle != null)
        {
            handle.gameObject.SetActive(true);
            Graphic[] handleGraphics = handle.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < handleGraphics.Length; i++)
            {
                handleGraphics[i].enabled = true;
                handleGraphics[i].canvasRenderer.SetAlpha(1f);
            }
        }

        return handle;
    }

    private TMP_Dropdown FindDropdownByName(string search)
    {
        TMP_Dropdown[] dropdowns = GetComponentsInChildren<TMP_Dropdown>(true);
        for (int i = 0; i < dropdowns.Length; i++)
        {
            if (dropdowns[i].name.ToLowerInvariant().Contains(search))
                return dropdowns[i];
        }

        return null;
    }

    private Slider FindSliderByName(string search)
    {
        Slider[] sliders = GetComponentsInChildren<Slider>(true);
        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i].name.ToLowerInvariant().Contains(search))
                return sliders[i];
        }

        return null;
    }

    private Toggle FindToggleByName(string search)
    {
        Toggle[] toggles = GetComponentsInChildren<Toggle>(true);
        for (int i = 0; i < toggles.Length; i++)
        {
            if (toggles[i].name.ToLowerInvariant().Contains(search))
                return toggles[i];
        }

        return null;
    }

    private RectTransform ResolveToggleHandle(Toggle toggle, RectTransform assigned)
    {
        if (assigned != null || toggle == null)
            return assigned;

        RectTransform[] children = toggle.GetComponentsInChildren<RectTransform>(true);
        string[] names = { "handle", "knob", "thumb", "circle", "switcher" };

        for (int n = 0; n < names.Length; n++)
        {
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == toggle.transform)
                    continue;

                if (children[i].name.ToLowerInvariant().Contains(names[n]))
                    return children[i];
            }
        }

        return null;
    }

    private void BindOpenClose()
    {
        if (openButton != null)
        {
            openButton.onClick.RemoveListener(OpenWindow);
            openButton.onClick.AddListener(OpenWindow);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseWindow);
            closeButton.onClick.AddListener(CloseWindow);
        }
    }

    private void BindControls()
    {
        if (settingsService == null)
            return;

        AddSlider(volumeSlider, OnGlobalVolumeChanged);

        AddToggle(vibrationToggle, OnVibrationChanged);
        AddToggle(notificationsToggle, OnNotificationsChanged);
        AddToggle(batterySaverToggle, OnBatterySaverChanged);

        if (fpsDropdown != null)
        {
            fpsDropdown.onValueChanged.RemoveListener(OnFpsDropdownChanged);
            fpsDropdown.onValueChanged.AddListener(OnFpsDropdownChanged);
        }

        if (languageDropdown != null)
        {
            languageDropdown.onValueChanged.RemoveListener(OnLanguageDropdownChanged);
            languageDropdown.onValueChanged.AddListener(OnLanguageDropdownChanged);
        }

        settingsService.OnSettingsChanged -= RefreshFromService;
        settingsService.OnSettingsChanged += RefreshFromService;
    }

    private void UnbindControls()
    {
        RemoveSlider(volumeSlider, OnGlobalVolumeChanged);

        RemoveToggle(vibrationToggle, OnVibrationChanged);
        RemoveToggle(notificationsToggle, OnNotificationsChanged);
        RemoveToggle(batterySaverToggle, OnBatterySaverChanged);

        if (fpsDropdown != null)
            fpsDropdown.onValueChanged.RemoveListener(OnFpsDropdownChanged);

        if (languageDropdown != null)
            languageDropdown.onValueChanged.RemoveListener(OnLanguageDropdownChanged);

        if (settingsService != null)
            settingsService.OnSettingsChanged -= RefreshFromService;
    }

    private void InitializeFpsDropdown()
    {
        if (fpsDropdown == null)
            return;

        isFpsDropdownInitializing = true;
        fpsDropdown.ClearOptions();

        List<string> options = new List<string>();
        for (int i = 0; i < FpsValues.Length; i++)
            options.Add(FpsValues[i] < 0 ? "Unlimited" : FpsValues[i] + " FPS");

        fpsDropdown.AddOptions(options);

        int currentFps = settingsService != null ? settingsService.Current.TargetFps : 60;
        int selectedIndex = GetFpsIndex(currentFps);
        fpsDropdown.SetValueWithoutNotify(selectedIndex);
        fpsDropdown.RefreshShownValue();
        isFpsDropdownInitializing = false;
    }

    private void OnGlobalVolumeChanged(float value)
    {
        settingsService?.SetMasterVolume(value);
    }

    private void OnFpsDropdownChanged(int index)
    {
        if (isFpsDropdownInitializing || settingsService == null)
            return;

        if (index >= 0 && index < FpsValues.Length)
            settingsService.SetTargetFps(FpsValues[index]);
    }

    private IEnumerator InitLanguageDropdown()
    {
        if (languageDropdown == null)
            yield break;

        var initOperation = LocalizationSettings.InitializationOperation;
        if (!initOperation.IsDone)
            yield return initOperation;

        isLanguageDropdownInitializing = true;
        availableLocales.Clear();
        availableLocales.AddRange(LocalizationSettings.AvailableLocales.Locales);
        languageDropdown.ClearOptions();

        List<string> options = new List<string>();
        int selectedIndex = 0;
        string currentLanguage = settingsService != null ? settingsService.Current.Language : "en";

        for (int i = 0; i < availableLocales.Count; i++)
        {
            Locale locale = availableLocales[i];
            string displayName = locale.Identifier.CultureInfo != null
                ? locale.Identifier.CultureInfo.NativeName
                : locale.Identifier.Code;

            if (!string.IsNullOrEmpty(displayName))
                displayName = char.ToUpper(displayName[0]) + displayName.Substring(1);

            options.Add(displayName);

            if (locale.Identifier.Code.Equals(currentLanguage, System.StringComparison.OrdinalIgnoreCase))
                selectedIndex = i;
        }

        languageDropdown.AddOptions(options);
        languageDropdown.SetValueWithoutNotify(selectedIndex);
        languageDropdown.RefreshShownValue();
        languageDropdown.interactable = false;
        isLanguageDropdownInitializing = false;
    }

    private void OnLanguageDropdownChanged(int index)
    {
        if (isLanguageDropdownInitializing || settingsService == null)
            return;

        settingsService.SetLanguage("en");
    }

    private void OnVibrationChanged(bool enabled)
    {
        AnimateToggle(vibrationToggle, vibrationHandle, vibrationTrack, enabled, true);
        UpdateSetting(() => settingsService?.SetVibration(enabled));
    }

    private void OnNotificationsChanged(bool enabled)
    {
        AnimateToggle(notificationsToggle, notificationsHandle, notificationsTrack, enabled, true);
        UpdateSetting(() => settingsService?.SetNotifications(enabled));
    }

    private void OnBatterySaverChanged(bool enabled)
    {
        AnimateToggle(batterySaverToggle, batterySaverHandle, batterySaverTrack, enabled, true);
        UpdateSetting(() => settingsService?.SetBatterySaver(enabled));
    }

    private void UpdateSetting(UnityAction update)
    {
        if (update == null)
            return;

        suppressServiceRefresh = true;
        try
        {
            update.Invoke();
        }
        finally
        {
            suppressServiceRefresh = false;
        }
    }

    private void RefreshFromService()
    {
        if (settingsService == null || suppressServiceRefresh)
            return;

        SettingsData data = settingsService.Current;

        if (volumeSlider != null)
            volumeSlider.SetValueWithoutNotify(data.MasterVolume);

        if (vibrationToggle != null)
        {
            vibrationToggle.SetIsOnWithoutNotify(data.VibrationEnabled);
            AnimateToggle(vibrationToggle, vibrationHandle, vibrationTrack, data.VibrationEnabled, false);
        }

        if (notificationsToggle != null)
        {
            notificationsToggle.SetIsOnWithoutNotify(data.NotificationsEnabled);
            AnimateToggle(notificationsToggle, notificationsHandle, notificationsTrack, data.NotificationsEnabled, false);
        }

        if (batterySaverToggle != null)
        {
            batterySaverToggle.SetIsOnWithoutNotify(data.BatterySaverMode);
            AnimateToggle(batterySaverToggle, batterySaverHandle, batterySaverTrack, data.BatterySaverMode, false);
        }

        if (fpsDropdown != null)
        {
            fpsDropdown.SetValueWithoutNotify(GetFpsIndex(data.TargetFps));
            fpsDropdown.RefreshShownValue();
        }

        if (languageDropdown != null && availableLocales.Count > 0)
        {
            int index = availableLocales.FindIndex(locale =>
                locale.Identifier.Code.Equals(data.Language, System.StringComparison.OrdinalIgnoreCase));

            if (index >= 0)
            {
                languageDropdown.SetValueWithoutNotify(index);
                languageDropdown.RefreshShownValue();
            }
        }
    }

    private void AnimateToggle(Toggle toggle, RectTransform handle, Graphic track, bool enabled, bool animated)
    {
        if (toggle == null)
            return;

        if (handle == null)
        {
            RectTransform fallback = toggle.transform as RectTransform;
            if (fallback != null)
            {
                fallback.DOKill();
                if (animated)
                    fallback.DOScale(enabled ? Vector3.one : Vector3.one * 0.97f, toggleAnimDuration).SetEase(Ease.OutCubic);
                else
                    fallback.localScale = enabled ? Vector3.one : Vector3.one * 0.97f;
            }
        }
        else
        {
            RectTransform parent = handle.parent as RectTransform;
            if (parent != null)
            {
                Canvas.ForceUpdateCanvases();
                float width = parent.rect.width;
                float handleWidth = handle.rect.width;
                float anchorX = (handle.anchorMin.x + handle.anchorMax.x) * 0.5f;
                float anchorReferenceX = parent.rect.xMin + width * anchorX;
                float leftX = parent.rect.xMin + handleWidth * handle.pivot.x + toggleHandlePadding - anchorReferenceX;
                float rightX = parent.rect.xMax - handleWidth * (1f - handle.pivot.x) - toggleHandlePadding - anchorReferenceX;
                float targetX = enabled ? rightX : leftX;
                Vector2 targetPosition = new Vector2(targetX, handle.anchoredPosition.y);

                handle.DOKill();
                if (animated)
                {
                    handle.DOAnchorPos(targetPosition, toggleAnimDuration).SetEase(Ease.OutCubic);
                    handle.DOScale(enabled ? Vector3.one : Vector3.one * 0.94f, toggleAnimDuration).SetEase(Ease.OutCubic);
                }
                else
                {
                    handle.anchoredPosition = targetPosition;
                    handle.localScale = enabled ? Vector3.one : Vector3.one * 0.94f;
                }
            }
        }

        if (track != null)
        {
            track.DOKill();
            Color targetColor = enabled ? toggleOnColor : toggleOffColor;
            if (animated)
                track.DOColor(targetColor, toggleAnimDuration).SetEase(Ease.OutCubic);
            else
                track.color = targetColor;
        }
    }

    private void KillToggleTweens()
    {
        if (vibrationHandle != null)
            vibrationHandle.DOKill();
        if (notificationsHandle != null)
            notificationsHandle.DOKill();
        if (batterySaverHandle != null)
            batterySaverHandle.DOKill();
        if (vibrationTrack != null)
            vibrationTrack.DOKill();
        if (notificationsTrack != null)
            notificationsTrack.DOKill();
        if (batterySaverTrack != null)
            batterySaverTrack.DOKill();
    }

    private static int GetFpsIndex(int fps)
    {
        for (int i = 0; i < FpsValues.Length; i++)
        {
            if (FpsValues[i] == fps)
                return i;
        }

        return 1;
    }

    private static void AddSlider(Slider slider, UnityAction<float> handler)
    {
        if (slider == null || handler == null)
            return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.onValueChanged.RemoveListener(handler);
        slider.onValueChanged.AddListener(handler);
    }

    private static void RemoveSlider(Slider slider, UnityAction<float> handler)
    {
        if (slider == null || handler == null)
            return;

        slider.onValueChanged.RemoveListener(handler);
    }

    private static void AddToggle(Toggle toggle, UnityAction<bool> handler)
    {
        if (toggle == null || handler == null)
            return;

        toggle.onValueChanged.RemoveListener(handler);
        toggle.onValueChanged.AddListener(handler);
    }

    private static void RemoveToggle(Toggle toggle, UnityAction<bool> handler)
    {
        if (toggle == null || handler == null)
            return;

        toggle.onValueChanged.RemoveListener(handler);
    }
}
