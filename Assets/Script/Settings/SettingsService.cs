using System;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Settings;
using Zenject;

[Serializable]
public class SettingsData
{
    public float MasterVolume = 1f;
    public float MusicVolume = 0.8f;
    public float SfxVolume = 0.8f;
    public string Language = "uk";
    public bool VibrationEnabled = true;
    public bool NotificationsEnabled = true;
    public bool BatterySaverMode;
}

public interface ISettingsService
{
    SettingsData Current { get; }
    event Action OnSettingsChanged;

    void SetMasterVolume(float value);
    void SetMusicVolume(float value);
    void SetSfxVolume(float value);
    void SetLanguage(string langCode);
    void SetVibration(bool enabled);
    void SetNotifications(bool enabled);
    void SetBatterySaver(bool enabled);
    bool TryVibrate();
    void Save();
}

public class SettingsService : ISettingsService, IInitializable
{
    private const int BatterySaverFps = 30;
    private const int DefaultFps = 60;

    private SettingsData settings = new SettingsData();
    private int qualityLevelBeforeSaver = -1;

    private string SavePath => Path.Combine(Application.persistentDataPath, "game_settings.json");

    public SettingsData Current => settings;
    public event Action OnSettingsChanged;

    public void Initialize()
    {
        Load();
        ApplyAll();
    }

    private void Load()
    {
        if (!File.Exists(SavePath))
        {
            settings = new SettingsData();
            return;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            settings = JsonUtility.FromJson<SettingsData>(json) ?? new SettingsData();
            Sanitize(settings);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SettingsService] Load failed, using defaults: {e.Message}");
            settings = new SettingsData();
        }
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(settings, true));
        }
        catch (Exception e)
        {
            Debug.LogError($"[SettingsService] Save error: {e.Message}");
        }
    }

    public void SetMasterVolume(float value)
    {
        settings.MasterVolume = Mathf.Clamp01(value);
        ApplyAudio();
        Notify(false);
    }

    public void SetMusicVolume(float value)
    {
        settings.MusicVolume = Mathf.Clamp01(value);
        ApplyAudio();
        Notify(false);
    }

    public void SetSfxVolume(float value)
    {
        settings.SfxVolume = Mathf.Clamp01(value);
        ApplyAudio();
        Notify(false);
    }

    public void SetLanguage(string langCode)
    {
        if (string.IsNullOrWhiteSpace(langCode) || settings.Language == langCode)
            return;

        settings.Language = langCode.Trim();
        ApplyLanguage();
        Notify(true);
    }

    public void SetVibration(bool enabled)
    {
        settings.VibrationEnabled = enabled;
        Notify(true);
    }

    public void SetNotifications(bool enabled)
    {
        settings.NotificationsEnabled = enabled;
        Notify(true);
    }

    public void SetBatterySaver(bool enabled)
    {
        settings.BatterySaverMode = enabled;
        ApplyPerformance();
        Notify(true);
    }

    public bool TryVibrate()
    {
        if (!settings.VibrationEnabled) return false;
        Handheld.Vibrate();
        return true;
    }

    private void ApplyAll()
    {
        ApplyAudio();
        ApplyPerformance();
        ApplyLanguage();
    }

    private void ApplyAudio()
    {
        AudioListener.volume = settings.MasterVolume;
    }

    private void ApplyPerformance()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = settings.BatterySaverMode ? BatterySaverFps : DefaultFps;

        if (settings.BatterySaverMode)
        {
            if (qualityLevelBeforeSaver < 0)
                qualityLevelBeforeSaver = QualitySettings.GetQualityLevel();

            QualitySettings.lodBias = 0.5f;
            QualitySettings.particleRaycastBudget = 16;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.globalTextureMipmapLimit = 1;
        }
        else
        {
            QualitySettings.lodBias = 1f;
            QualitySettings.particleRaycastBudget = 256;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.globalTextureMipmapLimit = 0;

            if (qualityLevelBeforeSaver >= 0)
            {
                QualitySettings.SetQualityLevel(qualityLevelBeforeSaver, true);
                qualityLevelBeforeSaver = -1;
            }
        }
    }

    private async void ApplyLanguage()
    {
        try
        {
            var init = LocalizationSettings.InitializationOperation;
            if (!init.IsDone)
                await init.Task;

            var locale = LocalizationSettings.AvailableLocales.GetLocale(settings.Language);
            if (locale != null)
                LocalizationSettings.SelectedLocale = locale;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SettingsService] Language apply failed: {e.Message}");
        }
    }

    private void Notify(bool persist)
    {
        if (persist) Save();
        OnSettingsChanged?.Invoke();
    }

    private static void Sanitize(SettingsData data)
    {
        data.MasterVolume = Mathf.Clamp01(data.MasterVolume);
        data.MusicVolume = Mathf.Clamp01(data.MusicVolume);
        data.SfxVolume = Mathf.Clamp01(data.SfxVolume);
        if (string.IsNullOrWhiteSpace(data.Language))
            data.Language = "uk";
    }
}
