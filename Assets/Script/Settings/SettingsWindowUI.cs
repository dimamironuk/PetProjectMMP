using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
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

    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Toggles")]
    [SerializeField] private Toggle vibrationToggle;
    [SerializeField] private Toggle notificationsToggle;
    [SerializeField] private Toggle batterySaverToggle;

    [Header("Language Selection")]
    [SerializeField] private TMP_Dropdown languageDropdown;

    private ISettingsService settingsService;
    private List<Locale> availableLocales = new List<Locale>();
    private bool isDropdownInitializing;

    [Inject]
    public void Construct(ISettingsService settingsService)
    {
        this.settingsService = settingsService;
    }

    private void Awake()
    {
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
        BindOpenClose();
        BindControls();
        StartCoroutine(InitLanguageDropdown());
        RefreshFromService();
    }

    private void OnDisable()
    {
        UnbindControls();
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

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.DOFade(0f, animDuration).OnComplete(() =>
            {
                canvasGroup.blocksRaycasts = false;
                gameObject.SetActive(false);
            });
        }

        if (windowPanel != null)
        {
            windowPanel.DOKill();
            windowPanel.DOScale(Vector3.one * 0.8f, animDuration).SetEase(Ease.InBack);
        }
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
        if (settingsService == null) return;

        AddSlider(masterSlider, settingsService.SetMasterVolume);
        AddSlider(musicSlider, settingsService.SetMusicVolume);
        AddSlider(sfxSlider, settingsService.SetSfxVolume);
        AddToggle(vibrationToggle, settingsService.SetVibration);
        AddToggle(notificationsToggle, settingsService.SetNotifications);
        AddToggle(batterySaverToggle, settingsService.SetBatterySaver);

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
        RemoveSlider(masterSlider, settingsService != null ? settingsService.SetMasterVolume : null);
        RemoveSlider(musicSlider, settingsService != null ? settingsService.SetMusicVolume : null);
        RemoveSlider(sfxSlider, settingsService != null ? settingsService.SetSfxVolume : null);
        RemoveToggle(vibrationToggle, settingsService != null ? settingsService.SetVibration : null);
        RemoveToggle(notificationsToggle, settingsService != null ? settingsService.SetNotifications : null);
        RemoveToggle(batterySaverToggle, settingsService != null ? settingsService.SetBatterySaver : null);

        if (languageDropdown != null)
            languageDropdown.onValueChanged.RemoveListener(OnLanguageDropdownChanged);

        if (settingsService != null)
            settingsService.OnSettingsChanged -= RefreshFromService;
    }

    private IEnumerator InitLanguageDropdown()
    {
        if (languageDropdown == null) yield break;

        var initOp = LocalizationSettings.InitializationOperation;
        if (!initOp.IsDone)
            yield return initOp;

        isDropdownInitializing = true;

        availableLocales = LocalizationSettings.AvailableLocales.Locales;
        languageDropdown.ClearOptions();

        List<string> options = new List<string>();
        int selectedIndex = 0;
        string currentLangCode = settingsService != null ? settingsService.Current.Language : "uk";

        for (int i = 0; i < availableLocales.Count; i++)
        {
            var locale = availableLocales[i];

            string displayName = locale.Identifier.CultureInfo != null
                ? locale.Identifier.CultureInfo.NativeName
                : locale.Identifier.Code;

            if (!string.IsNullOrEmpty(displayName))
            {
                displayName = char.ToUpper(displayName[0]) + displayName.Substring(1);
            }

            options.Add(displayName);

            if (locale.Identifier.Code.Equals(currentLangCode, System.StringComparison.OrdinalIgnoreCase))
            {
                selectedIndex = i;
            }
        }

        languageDropdown.AddOptions(options);
        languageDropdown.SetValueWithoutNotify(selectedIndex);

        isDropdownInitializing = false;
    }

    private void OnLanguageDropdownChanged(int index)
    {
        if (isDropdownInitializing || settingsService == null) return;
        if (index >= 0 && index < availableLocales.Count)
        {
            string langCode = availableLocales[index].Identifier.Code;
            settingsService.SetLanguage(langCode);
        }
    }

    private void RefreshFromService()
    {
        if (settingsService == null) return;

        SettingsData data = settingsService.Current;
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(data.MasterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(data.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(data.SfxVolume);
        if (vibrationToggle != null) vibrationToggle.SetIsOnWithoutNotify(data.VibrationEnabled);
        if (notificationsToggle != null) notificationsToggle.SetIsOnWithoutNotify(data.NotificationsEnabled);
        if (batterySaverToggle != null) batterySaverToggle.SetIsOnWithoutNotify(data.BatterySaverMode);

        if (languageDropdown != null && availableLocales.Count > 0)
        {
            int index = availableLocales.FindIndex(l => l.Identifier.Code.Equals(data.Language, System.StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                languageDropdown.SetValueWithoutNotify(index);
            }
        }
    }

    private static void AddSlider(Slider slider, UnityAction<float> handler)
    {
        if (slider == null || handler == null) return;
        slider.onValueChanged.RemoveListener(handler);
        slider.onValueChanged.AddListener(handler);
    }

    private static void RemoveSlider(Slider slider, UnityAction<float> handler)
    {
        if (slider == null || handler == null) return;
        slider.onValueChanged.RemoveListener(handler);
    }

    private static void AddToggle(Toggle toggle, UnityAction<bool> handler)
    {
        if (toggle == null || handler == null) return;
        toggle.onValueChanged.RemoveListener(handler);
        toggle.onValueChanged.AddListener(handler);
    }

    private static void RemoveToggle(Toggle toggle, UnityAction<bool> handler)
    {
        if (toggle == null || handler == null) return;
        toggle.onValueChanged.RemoveListener(handler);
    }
}