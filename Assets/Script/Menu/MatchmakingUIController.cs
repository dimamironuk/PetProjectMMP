using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

public class MatchmakingUIController : MonoBehaviour
{
    [SerializeField] private NetworkLauncher launcher;
    [SerializeField] private Button playButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text statusText;

    [SerializeField] private LocalizedString defaultSearchText;
    [SerializeField] private CanvasGroup statusBackground;
    [SerializeField] private float statusBgFadeDuration = 0.25f;

    [SerializeField] private CanvasGroup[] hideWhileSearching;
    [SerializeField] private float uiFadeDuration = 0.25f;
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField, Range(0f, 1f)] private float fadeAlpha = 0.6f;
    [SerializeField] private float fadeDuration = 0.35f;

    [SerializeField] private SearchIconAnimator searchIconAnimator;
    [SerializeField] private MenuNavigationController navigationController;

    [Header("Popup for errors (e.g. not enough characters)")]
    [SerializeField] private ShopToastUI errorToast;

    private bool isSearching;

    private NetworkLauncher subscribedLauncher;

    private void Awake()
    {
        InitializeVisuals();
        BindControls();
        OnSearchStateChanged(false);
    }

    private void OnEnable()
    {
        BindControls();
    }

    private void Start()
    {
        BindControls();

        if (EventSystem.current == null)
            Debug.LogError("[MatchmakingUIController] EventSystem is missing. Add an EventSystem to the menu scene.", this);

        if (playButton != null)
        {
            Canvas canvas = playButton.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
                Debug.LogError("[MatchmakingUIController] The Canvas containing Play Button has no GraphicRaycaster.", canvas);
        }
    }

    private void BindControls()
    {
        ResolveLauncher();

        if (playButton != null)
        {
            playButton.onClick.RemoveListener(OnPlayButtonClicked);
            playButton.onClick.AddListener(OnPlayButtonClicked);
        }
        else
        {
            Debug.LogError("[MatchmakingUIController] Play Button is not assigned in Inspector.", this);
        }

        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveListener(OnCancelButtonClicked);
            cancelButton.onClick.AddListener(OnCancelButtonClicked);
        }
    }

    private void ResolveLauncher()
    {
        NetworkLauncher candidate = NetworkLauncher.Instance;

        if (candidate == null)
            candidate = FindObjectOfType<NetworkLauncher>(true);

        if (candidate == null)
            candidate = launcher;

        launcher = candidate;

        if (subscribedLauncher == launcher)
            return;

        if (subscribedLauncher != null)
        {
            subscribedLauncher.StatusChanged -= OnStatusChanged;
            subscribedLauncher.SearchStateChanged -= OnSearchStateChanged;
        }

        subscribedLauncher = launcher;

        if (subscribedLauncher != null)
        {
            subscribedLauncher.StatusChanged += OnStatusChanged;
            subscribedLauncher.SearchStateChanged += OnSearchStateChanged;
            Debug.Log("[MatchmakingUIController] NetworkLauncher connected to menu UI.", this);
        }
        else
        {
            Debug.LogWarning("[MatchmakingUIController] NetworkLauncher was not found yet. It will be checked again when Play is pressed.", this);
        }
    }

    private void InitializeVisuals()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.interactable = false;
            fadeOverlay.blocksRaycasts = false;
        }

        if (statusBackground != null)
        {
            statusBackground.alpha = 0f;
            statusBackground.interactable = false;
            statusBackground.blocksRaycasts = false;
            statusBackground.gameObject.SetActive(false);
        }

        if (hideWhileSearching != null)
        {
            foreach (CanvasGroup group in hideWhileSearching)
            {
                if (group == null) continue;
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
            }
        }

        if (statusText != null)
            statusText.text = string.Empty;

        if (cancelButton != null)
            cancelButton.gameObject.SetActive(false);

        if (searchIconAnimator != null)
            searchIconAnimator.SetActive(false);
    }

    private void OnPlayButtonClicked()
    {
        Debug.Log("[MatchmakingUIController] PLAY button clicked.", this);
        ResolveLauncher();

        if (launcher == null)
        {
            ShowLocalStatus("NetworkLauncher not found. Make sure it exists in the Menu scene.");
            Debug.LogError("[MatchmakingUIController] Matchmaking cannot start because NetworkLauncher is missing.", this);
            return;
        }

        launcher.FindMatch();
    }

    private void OnCancelButtonClicked()
    {
        ResolveLauncher();

        if (launcher != null)
            launcher.CancelSearch();
    }

    private void ShowLocalStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;

        if (statusBackground != null)
        {
            statusBackground.gameObject.SetActive(true);
            statusBackground.DOKill();
            statusBackground.DOFade(1f, statusBgFadeDuration);
        }
    }

    private void OnDestroy()
    {
        if (subscribedLauncher != null)
        {
            subscribedLauncher.StatusChanged -= OnStatusChanged;
            subscribedLauncher.SearchStateChanged -= OnSearchStateChanged;
            subscribedLauncher = null;
        }

        if (playButton != null)
            playButton.onClick.RemoveListener(OnPlayButtonClicked);

        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(OnCancelButtonClicked);

        if (fadeOverlay != null) fadeOverlay.DOKill();
        if (statusBackground != null) statusBackground.DOKill();

        if (hideWhileSearching != null)
        {
            foreach (CanvasGroup group in hideWhileSearching)
                if (group != null) group.DOKill();
        }
    }

    private void OnStatusChanged(string text)
    {
        if (!isSearching && errorToast != null)
        {
            if (!string.IsNullOrWhiteSpace(text))
                errorToast.Show(text);
            return;
        }

        ShowLocalStatus(text);
    }

    private void OnSearchStateChanged(bool searching)
    {
        isSearching = searching;

        if (cancelButton != null)
            cancelButton.gameObject.SetActive(searching);

        if (statusText != null)
            statusText.text = searching ? GetSearchText() : string.Empty;

        if (searchIconAnimator != null)
            searchIconAnimator.SetActive(searching);

        if (navigationController != null)
            navigationController.SetSwipeEnabled(!searching);

        SetDim(searching);
        SetStatusBackground(searching);
        SetMainUiHidden(searching);
    }

    private string GetSearchText()
    {
        if (defaultSearchText.IsEmpty)
            return "Searching for opponent...";

        string localized = defaultSearchText.GetLocalizedString();
        return string.IsNullOrWhiteSpace(localized) ? "Searching for opponent..." : localized;
    }

    private void SetMainUiHidden(bool hidden)
    {
        if (hideWhileSearching == null)
            return;

        foreach (CanvasGroup group in hideWhileSearching)
        {
            if (group == null) continue;

            group.DOKill();
            group.interactable = !hidden;
            group.blocksRaycasts = !hidden;
            group.DOFade(hidden ? 0f : 1f, uiFadeDuration);
        }
    }

    private void SetStatusBackground(bool visible)
    {
        if (statusBackground == null) return;

        statusBackground.DOKill();
        statusBackground.interactable = false;
        statusBackground.blocksRaycasts = false;

        if (visible)
        {
            statusBackground.gameObject.SetActive(true);
            statusBackground.DOFade(1f, statusBgFadeDuration);
        }
        else
        {
            statusBackground.DOFade(0f, statusBgFadeDuration)
                .OnComplete(() =>
                {
                    if (statusBackground != null)
                        statusBackground.gameObject.SetActive(false);
                });
        }
    }

    private void SetDim(bool visible)
    {
        if (fadeOverlay == null) return;

        fadeOverlay.DOKill();
        fadeOverlay.interactable = false;
        fadeOverlay.blocksRaycasts = false;
        fadeOverlay.DOFade(visible ? fadeAlpha : 0f, fadeDuration);
    }
}
