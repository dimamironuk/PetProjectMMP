using System;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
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
    public int TargetFps = 60;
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
    void SetTargetFps(int fps);
    bool TryVibrate();
    void Save();
}

public class SettingsService : ISettingsService, IInitializable
{
    private const int DefaultFps = 60;
    private const string MasterVolumeParam = "MasterVolume";
    private static readonly int[] SupportedFps = { 30, 60, 90, 120, -1 };

    private readonly AudioMixer audioMixer;
    private SettingsData settings = new SettingsData();
    private int qualityLevelBeforeSaver = -1;
    private float lodBiasBeforeSaver;
    private int particleRaycastBudgetBeforeSaver;
    private ShadowQuality shadowsBeforeSaver;
    private int mipmapLimitBeforeSaver;
    private bool performanceSnapshotCaptured;

    private string SavePath => Path.Combine(Application.persistentDataPath, "game_settings.json");

    public SettingsData Current => settings;
    public event Action OnSettingsChanged;

    [Inject]
    public SettingsService([InjectOptional] AudioMixer audioMixer)
    {
        this.audioMixer = audioMixer;
    }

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
        Notify(true);
    }

    public void SetMusicVolume(float value)
    {
        SetMasterVolume(value);
    }

    public void SetSfxVolume(float value)
    {
        SetMasterVolume(value);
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
        if (settings.VibrationEnabled == enabled)
            return;

        settings.VibrationEnabled = enabled;
        Notify(true);
    }

    public void SetNotifications(bool enabled)
    {
        if (settings.NotificationsEnabled == enabled)
            return;

        settings.NotificationsEnabled = enabled;
        Notify(true);
    }

    public void SetBatterySaver(bool enabled)
    {
        if (settings.BatterySaverMode == enabled)
            return;

        settings.BatterySaverMode = enabled;
        ApplyPerformance();
        Notify(true);
    }

    public void SetTargetFps(int fps)
    {
        settings.TargetFps = IsSupportedFps(fps) ? fps : DefaultFps;
        ApplyPerformance();
        Notify(true);
    }

    public bool TryVibrate()
    {
        if (!settings.VibrationEnabled)
            return false;

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
        return true;
#else
        return false;
#endif
    }

    private void ApplyAll()
    {
        ApplyAudio();
        ApplyPerformance();
        ApplyLanguage();
    }

    private void ApplyAudio()
    {
        float volume = Mathf.Clamp01(settings.MasterVolume);
        float decibels = LinearToDecibels(volume);

        if (audioMixer != null)
        {
            bool applied = audioMixer.SetFloat(MasterVolumeParam, decibels);
            if (applied)
            {
                AudioListener.volume = 1f;
                return;
            }

            Debug.LogWarning($"[SettingsService] AudioMixer parameter '{MasterVolumeParam}' is not exposed. Using AudioListener.volume instead.");
        }

        AudioListener.volume = volume;
    }

    private static float LinearToDecibels(float value)
    {
        float clamped = Mathf.Clamp01(value);
        return clamped <= 0.0001f ? -80f : Mathf.Log10(clamped) * 20f;
    }

    private void ApplyPerformance()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = settings.TargetFps;

        if (settings.BatterySaverMode)
        {
            CapturePerformanceSnapshot();
            QualitySettings.lodBias = 0.5f;
            QualitySettings.particleRaycastBudget = 16;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.globalTextureMipmapLimit = 1;
        }
        else
        {
            RestorePerformanceSnapshot();
        }
    }

    private void CapturePerformanceSnapshot()
    {
        if (performanceSnapshotCaptured)
            return;

        qualityLevelBeforeSaver = QualitySettings.GetQualityLevel();
        lodBiasBeforeSaver = QualitySettings.lodBias;
        particleRaycastBudgetBeforeSaver = QualitySettings.particleRaycastBudget;
        shadowsBeforeSaver = QualitySettings.shadows;
        mipmapLimitBeforeSaver = QualitySettings.globalTextureMipmapLimit;
        performanceSnapshotCaptured = true;
    }

    private void RestorePerformanceSnapshot()
    {
        if (!performanceSnapshotCaptured)
            return;

        QualitySettings.lodBias = lodBiasBeforeSaver;
        QualitySettings.particleRaycastBudget = particleRaycastBudgetBeforeSaver;
        QualitySettings.shadows = shadowsBeforeSaver;
        QualitySettings.globalTextureMipmapLimit = mipmapLimitBeforeSaver;

        if (qualityLevelBeforeSaver >= 0)
            QualitySettings.SetQualityLevel(qualityLevelBeforeSaver, true);

        qualityLevelBeforeSaver = -1;
        performanceSnapshotCaptured = false;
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
        if (persist)
            Save();

        OnSettingsChanged?.Invoke();
    }

    private static bool IsSupportedFps(int fps)
    {
        for (int i = 0; i < SupportedFps.Length; i++)
        {
            if (SupportedFps[i] == fps)
                return true;
        }

        return false;
    }

    private static void Sanitize(SettingsData data)
    {
        data.MasterVolume = Mathf.Clamp01(data.MasterVolume);
        data.MusicVolume = Mathf.Clamp01(data.MusicVolume);
        data.SfxVolume = Mathf.Clamp01(data.SfxVolume);

        if (string.IsNullOrWhiteSpace(data.Language))
            data.Language = "uk";

        if (!IsSupportedFps(data.TargetFps))
            data.TargetFps = DefaultFps;
    }
}
