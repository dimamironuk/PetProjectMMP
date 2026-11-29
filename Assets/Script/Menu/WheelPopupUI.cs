using System;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class WheelPopupUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup popupCanvasGroup;
    [SerializeField] private RectTransform popupContent;
    [SerializeField] private Button spinButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button openWheelButton;
    [SerializeField] private TMP_Text spinButtonText;
    [SerializeField] private TMP_Text cooldownText;
    [SerializeField] private WheelRewardPopupUI rewardPopup;

    [Header("Wheel Rewards")]
    [SerializeField] private FortuneWheelReward[] sectorRewards =
    {
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 5 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 50 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 10 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 100 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 3 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 25 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 20 },
        new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 150 }
    };
    [SerializeField] private Image[] sectorRewardIcons = new Image[8];
    [SerializeField] private TMP_Text[] sectorRewardAmounts = new TMP_Text[8];

    [Header("Cooldown")]
    [SerializeField, Min(1)] private int cooldownHours = 24;
    [SerializeField] private string cooldownPlayerPrefsKey = "fortune_wheel.last_spin_utc_ticks";
    [SerializeField] private string pendingRewardPlayerPrefsKey = "fortune_wheel.pending_reward_index";

    [Header("Animation")]
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float hiddenScale = 0.75f;

    [Header("Components")]
    [SerializeField] private FortuneWheelSpinner spinner;

    private IPlayerDataService playerDataService;
    private Tween fadeTween;
    private Tween scaleTween;
    private float nextAvailabilityRefresh;

    private const long TicksPerHour = TimeSpan.TicksPerHour;

    [Inject]
    public void Construct(IPlayerDataService service)
    {
        playerDataService = service;
    }

    private void Awake()
    {
        if (spinButton != null)
            spinButton.onClick.AddListener(OnSpinClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePopup);

        if (openWheelButton != null)
            openWheelButton.onClick.AddListener(OpenPopup);

        EnsureRewardConfiguration();
        InitHiddenState();
    }

    private void Start()
    {
        RefreshSectorVisuals();
        RefreshAvailability();
        RecoverPendingReward();
    }

    private void OnEnable()
    {
        RefreshSectorVisuals();
        RefreshAvailability();
        RecoverPendingReward();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextAvailabilityRefresh)
            return;

        nextAvailabilityRefresh = Time.unscaledTime + 1f;
        RefreshAvailability();
    }

    public void OpenPopup()
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        EnsureRewardConfiguration();
        RefreshSectorVisuals();
        RecoverPendingReward();
        RefreshAvailability();

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.DOKill(false);
            popupCanvasGroup.blocksRaycasts = true;
            popupCanvasGroup.interactable = true;
            popupCanvasGroup.alpha = 0f;
            fadeTween = popupCanvasGroup.DOFade(1f, fadeDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }

        if (popupContent != null)
        {
            popupContent.DOKill(false);
            popupContent.localScale = Vector3.one * hiddenScale;
            scaleTween = popupContent.DOScale(1f, fadeDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }

    public void ClosePopup()
    {
        if (spinner != null && spinner.IsSpinning)
            return;

        if (rewardPopup != null)
            rewardPopup.HideImmediate();

        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.DOKill(false);
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
            fadeTween = popupCanvasGroup.DOFade(0f, fadeDuration).SetEase(Ease.InCubic).SetUpdate(true).SetLink(gameObject);
        }

        if (popupContent != null)
        {
            popupContent.DOKill(false);
            scaleTween = popupContent.DOScale(hiddenScale, fadeDuration).SetEase(Ease.InBack).SetUpdate(true).SetLink(gameObject);
        }

    }

    private void OnSpinClicked()
    {
        if (spinner == null || spinner.IsSpinning || playerDataService == null || !CanSpinNow())
            return;

        EnsureRewardConfiguration();

        int sectorCount = Mathf.Min(spinner.TotalSectors, sectorRewards.Length);
        if (sectorCount <= 0)
            return;

        int targetSector = UnityEngine.Random.Range(0, sectorCount);
        long previousSpinTicks = GetLastSpinTicks();
        long spinStartTicks = DateTime.UtcNow.Ticks;

        PlayerPrefs.SetString(cooldownPlayerPrefsKey, spinStartTicks.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(pendingRewardPlayerPrefsKey, targetSector);
        PlayerPrefs.Save();

        RefreshAvailability();

        if (spinButton != null)
        {
            spinButton.interactable = false;
            spinButton.transform.DOKill(false);
            spinButton.transform.DOPunchScale(Vector3.one * 0.09f, 0.28f, 8, 0.7f).SetUpdate(true).SetLink(spinButton.gameObject);
        }

        if (closeButton != null)
            closeButton.interactable = false;

        if (rewardPopup != null)
            rewardPopup.HideImmediate();

        bool started = spinner.SpinToSector(targetSector, OnSpinCompleted);
        if (!started)
        {
            if (previousSpinTicks <= 0)
                PlayerPrefs.DeleteKey(cooldownPlayerPrefsKey);
            else
                PlayerPrefs.SetString(cooldownPlayerPrefsKey, previousSpinTicks.ToString(CultureInfo.InvariantCulture));

            PlayerPrefs.DeleteKey(pendingRewardPlayerPrefsKey);
            PlayerPrefs.Save();
            RefreshAvailability();
            if (closeButton != null)
                closeButton.interactable = true;
        }
    }

    private void OnSpinCompleted()
    {
        CompletePendingReward(true);

        if (closeButton != null)
            closeButton.interactable = true;

        RefreshAvailability();
    }

    private void CompletePendingReward(bool showPopup)
    {
        if (playerDataService == null || !PlayerPrefs.HasKey(pendingRewardPlayerPrefsKey))
            return;

        int rewardIndex = PlayerPrefs.GetInt(pendingRewardPlayerPrefsKey, -1);
        if (rewardIndex < 0 || sectorRewards == null || rewardIndex >= sectorRewards.Length)
        {
            PlayerPrefs.DeleteKey(pendingRewardPlayerPrefsKey);
            PlayerPrefs.Save();
            return;
        }

        FortuneWheelReward reward = sectorRewards[rewardIndex];
        if (reward == null)
        {
            PlayerPrefs.DeleteKey(pendingRewardPlayerPrefsKey);
            PlayerPrefs.Save();
            return;
        }

        PlayerPrefs.DeleteKey(pendingRewardPlayerPrefsKey);
        PlayerPrefs.Save();

        int amount = Mathf.Max(0, reward.amount);
        if (reward.rewardType == FortuneWheelRewardType.Tickets)
            playerDataService.AddTickets(amount);
        else
            playerDataService.AddCoins(amount);

        if (showPopup && rewardPopup != null)
            rewardPopup.Show(reward);
    }

    private void RecoverPendingReward()
    {
        if (!PlayerPrefs.HasKey(pendingRewardPlayerPrefsKey) || playerDataService == null)
            return;

        CompletePendingReward(true);
        RefreshAvailability();
    }

    private void RefreshSectorVisuals()
    {
        if (sectorRewards == null)
            return;

        for (int i = 0; i < sectorRewards.Length; i++)
        {
            FortuneWheelReward reward = sectorRewards[i];
            if (reward == null)
                continue;

            if (sectorRewardIcons != null && i < sectorRewardIcons.Length && sectorRewardIcons[i] != null && reward.icon != null)
            {
                sectorRewardIcons[i].sprite = reward.icon;
                sectorRewardIcons[i].enabled = true;
            }

            if (sectorRewardAmounts != null && i < sectorRewardAmounts.Length && sectorRewardAmounts[i] != null)
                sectorRewardAmounts[i].text = $"+{Mathf.Max(0, reward.amount):N0}";
        }
    }

    private void EnsureRewardConfiguration()
    {
        if (sectorRewards == null || sectorRewards.Length == 0)
        {
            sectorRewards = CreateDefaultRewards();
            return;
        }

        if (sectorRewards.Length < 8)
        {
            FortuneWheelReward[] defaults = CreateDefaultRewards();
            FortuneWheelReward[] expanded = new FortuneWheelReward[8];
            for (int i = 0; i < expanded.Length; i++)
                expanded[i] = i < sectorRewards.Length && sectorRewards[i] != null ? sectorRewards[i] : defaults[i];
            sectorRewards = expanded;
        }

        for (int i = 0; i < sectorRewards.Length; i++)
        {
            if (sectorRewards[i] == null)
                sectorRewards[i] = CreateDefaultRewards()[i % 8];
            sectorRewards[i].amount = Mathf.Max(1, sectorRewards[i].amount);
        }
    }

    private FortuneWheelReward[] CreateDefaultRewards()
    {
        return new[]
        {
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 5 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 50 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 10 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 100 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 3 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 25 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Tickets, amount = 20 },
            new FortuneWheelReward { rewardType = FortuneWheelRewardType.Coins, amount = 150 }
        };
    }

    private bool CanSpinNow()
    {
        long lastSpinTicks = GetLastSpinTicks();
        if (lastSpinTicks <= 0)
            return true;

        long nextSpinTicks = lastSpinTicks + cooldownHours * TicksPerHour;
        return DateTime.UtcNow.Ticks >= nextSpinTicks;
    }

    private long GetLastSpinTicks()
    {
        string stored = PlayerPrefs.GetString(cooldownPlayerPrefsKey, "0");
        return long.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks) ? Math.Max(0, ticks) : 0;
    }

    private void RefreshAvailability()
    {
        bool spinning = spinner != null && spinner.IsSpinning;
        bool canSpin = CanSpinNow() && !spinning;

        if (spinButton != null)
            spinButton.interactable = canSpin;

        if (spinButtonText != null)
            spinButtonText.text = "SPIN";

        if (cooldownText != null)
        {
            if (spinning)
                cooldownText.text = "GOOD LUCK!";
            else if (canSpin)
                cooldownText.text = "FREE SPIN AVAILABLE";
            else
                cooldownText.text = $"NEXT SPIN IN {GetRemainingTimeText()}";
        }

        if (closeButton != null && !spinning)
            closeButton.interactable = true;
    }

    private string GetRemainingTimeText()
    {
        long nextSpinTicks = GetLastSpinTicks() + cooldownHours * TicksPerHour;
        long remainingTicks = Math.Max(0, nextSpinTicks - DateTime.UtcNow.Ticks);
        TimeSpan remaining = TimeSpan.FromTicks(remainingTicks);
        int hours = (int)Math.Floor(remaining.TotalHours);
        return $"{hours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
    }

    private void InitHiddenState()
    {
        if (popupCanvasGroup != null)
        {
            popupCanvasGroup.alpha = 0f;
            popupCanvasGroup.interactable = false;
            popupCanvasGroup.blocksRaycasts = false;
        }

        if (popupContent != null)
            popupContent.localScale = Vector3.one * hiddenScale;

    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            RefreshAvailability();
    }

    private void OnDisable()
    {
        fadeTween?.Kill(false);
        scaleTween?.Kill(false);

        if (popupCanvasGroup != null)
            popupCanvasGroup.DOKill(false);

        if (popupContent != null)
            popupContent.DOKill(false);
    }

    private void OnDestroy()
    {
        if (spinButton != null)
            spinButton.onClick.RemoveListener(OnSpinClicked);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePopup);

        if (openWheelButton != null)
            openWheelButton.onClick.RemoveListener(OpenPopup);

        fadeTween?.Kill(false);
        scaleTween?.Kill(false);
    }
}
