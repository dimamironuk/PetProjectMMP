using DG.Tweening;
using TMPro;
using UnityEngine;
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

    private void Awake()
    {
        if (NetworkLauncher.Instance != null)
            launcher = NetworkLauncher.Instance;

        if (launcher == null)
            launcher = FindObjectOfType<NetworkLauncher>();

        if (playButton != null && launcher != null) playButton.onClick.AddListener(launcher.FindMatch);
        if (cancelButton != null && launcher != null) cancelButton.onClick.AddListener(launcher.CancelSearch);

        if (launcher != null)
        {
            launcher.StatusChanged += OnStatusChanged;
            launcher.SearchStateChanged += OnSearchStateChanged;
        }

        InitUI();
    }

    private void InitUI()
    {
        if (fadeOverlay != null) fadeOverlay.alpha = 0f;

        if (statusBackground != null)
        {
            statusBackground.alpha = 0f;
            statusBackground.gameObject.SetActive(false);
        }

        foreach (var group in hideWhileSearching)
        {
            if (group == null) continue;
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        if (statusText != null) statusText.text = string.Empty;
        OnSearchStateChanged(false);
    }

    private void OnDestroy()
    {
        if (launcher != null)
        {
            launcher.StatusChanged -= OnStatusChanged;
            launcher.SearchStateChanged -= OnSearchStateChanged;
        }

        if (fadeOverlay != null) fadeOverlay.DOKill();
        if (statusBackground != null) statusBackground.DOKill();
        foreach (var group in hideWhileSearching)
            if (group != null) group.DOKill();
    }

    private void OnStatusChanged(string text)
    {
        if (statusText != null) statusText.text = text;
    }

    private void OnSearchStateChanged(bool searching)
    {
        if (cancelButton != null) cancelButton.gameObject.SetActive(searching);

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
        => defaultSearchText.IsEmpty ? string.Empty : defaultSearchText.GetLocalizedString();

    private void SetMainUiHidden(bool hidden)
    {
        foreach (var group in hideWhileSearching)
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

        if (visible)
        {
            statusBackground.gameObject.SetActive(true);
            statusBackground.DOFade(1f, statusBgFadeDuration);
        }
        else
        {
            statusBackground.DOFade(0f, statusBgFadeDuration)
                             .OnComplete(() => statusBackground.gameObject.SetActive(false));
        }
    }

    private void SetDim(bool visible)
    {
        if (fadeOverlay == null) return;
        fadeOverlay.DOKill();
        fadeOverlay.DOFade(visible ? fadeAlpha : 0f, fadeDuration);
    }
}