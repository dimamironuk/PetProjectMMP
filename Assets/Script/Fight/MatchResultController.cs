using System.Collections;
using DG.Tweening;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

public class MatchResultController : MonoBehaviour
{
    [SerializeField] private GameObject resultOverlay;
    [SerializeField] private RectTransform resultContent;
    [SerializeField] private CanvasGroup resultCanvasGroup;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultSubtitleText;
    [SerializeField] private TMP_Text localPlayerNameText;
    [SerializeField] private TMP_Text opponentPlayerNameText;
    [SerializeField] private TMP_Text trophyDeltaText;
    [SerializeField] private TMP_Text coinDeltaText;
    [SerializeField] private Image playerAvatarImage;
    [SerializeField] private Image opponentAvatarImage;
    [SerializeField] private GameObject victoryGlow;
    [SerializeField] private CanvasGroup victoryGlowCanvasGroup;
    [SerializeField] private RectTransform victoryGlowTransform;
    [SerializeField] private Button newMatchButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private TMP_Text newMatchButtonText;
    [SerializeField] private TMP_Text menuButtonText;
    [SerializeField] private int menuSceneBuildIndex;
    [SerializeField] private int trophiesForWin = 25;
    [SerializeField] private int trophiesForLoss = -15;
    [SerializeField] private int coinsForWin = 150;
    [SerializeField] private int coinsForLoss = 50;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float entranceDuration = 0.65f;
    [SerializeField] private float entranceScale = 0.82f;
    [SerializeField] private float victoryGlowAlpha = 0.9f;
    [SerializeField] private float victoryGlowPulseScale = 1.08f;
    [SerializeField] private float victoryGlowPulseDuration = 1.1f;

    [InjectOptional] private IPlayerDataService playerData;

    private bool processed;
    private bool transitioning;
    private Sequence entranceSequence;
    private Tween glowFadeTween;
    private Tween glowScaleTween;
    private Vector3 contentInitialScale = Vector3.one;
    private Vector3 titleInitialScale = Vector3.one;
    private Vector3 glowInitialScale = Vector3.one;

    private void Awake()
    {
        AutoBindReferences();

        if (resultOverlay != null)
        {
            resultOverlay.SetActive(false);
            if (resultCanvasGroup == null)
                resultCanvasGroup = GetOrAddCanvasGroup(resultOverlay);
        }

        if (resultContent != null)
            contentInitialScale = resultContent.localScale;
        if (resultTitleText != null)
            titleInitialScale = resultTitleText.transform.localScale;
        if (victoryGlowTransform != null)
            glowInitialScale = victoryGlowTransform.localScale;

        if (newMatchButton != null)
            newMatchButton.onClick.AddListener(OnNewMatchClicked);
        if (menuButton != null)
            menuButton.onClick.AddListener(OnMenuClicked);

        SetButtonLabel(newMatchButton, newMatchButtonText, "NEW MATCH");
        SetButtonLabel(menuButton, menuButtonText, "MENU");
    }

    private void OnDestroy()
    {
        if (newMatchButton != null)
            newMatchButton.onClick.RemoveListener(OnNewMatchClicked);
        if (menuButton != null)
            menuButton.onClick.RemoveListener(OnMenuClicked);

        entranceSequence?.Kill();
        glowFadeTween?.Kill();
        glowScaleTween?.Kill();
        if (resultCanvasGroup != null) resultCanvasGroup.DOKill();
        if (victoryGlowCanvasGroup != null) victoryGlowCanvasGroup.DOKill();
        if (resultContent != null) resultContent.DOKill();
        if (victoryGlowTransform != null) victoryGlowTransform.DOKill();
        if (resultTitleText != null) resultTitleText.transform.DOKill();
    }

    public void ProcessMatchEnd(bool isWinner)
    {
        if (processed)
            return;

        processed = true;
        int requestedTrophyDelta = isWinner ? trophiesForWin : trophiesForLoss;
        int requestedCoinDelta = isWinner ? coinsForWin : coinsForLoss;
        int trophyDelta = playerData != null
            ? Mathf.Max(0, playerData.Trophies + requestedTrophyDelta) - playerData.Trophies
            : requestedTrophyDelta;
        int coinDelta = playerData != null
            ? Mathf.Max(0, playerData.Coins + requestedCoinDelta) - playerData.Coins
            : requestedCoinDelta;

        ResolvePlayerNames(out string localName, out string opponentName);

        if (resultTitleText != null)
            resultTitleText.text = isWinner ? "VICTORY!" : "LOSS!";
        if (resultTitleText != null) resultTitleText.gameObject.SetActive(true);
        if (resultSubtitleText != null)
            resultSubtitleText.text = isWinner ? $"{localName} defeated {opponentName}" : $"{opponentName} defeated {localName}";
        if (localPlayerNameText != null)
            localPlayerNameText.text = localName;
        if (opponentPlayerNameText != null)
            opponentPlayerNameText.text = opponentName;
        if (trophyDeltaText != null)
            trophyDeltaText.text = FormatDelta(trophyDelta);
        if (coinDeltaText != null)
            coinDeltaText.text = FormatDelta(coinDelta);

        Transform avatarRoot = resultOverlay != null ? resultOverlay.transform : transform;
        if (playerAvatarImage == null) playerAvatarImage = FindAvatar(avatarRoot, "PlayerAvatar");
        if (opponentAvatarImage == null) opponentAvatarImage = FindAvatar(avatarRoot, "OpponentAvatar");
        ApplyAvatars(playerAvatarImage, opponentAvatarImage);

        if (isWinner)
            PlayerProfileStore.AddWin();

        if (playerData != null)
        {
            playerData.AddTrophies(trophyDelta, _ => { }, error => Debug.LogError($"[MatchResult] Trophy update failed: {error}"));
            playerData.AddCoins(coinDelta);
        }

        ShowResult(isWinner);
    }

    private void ShowResult(bool isWinner)
    {
        if (resultOverlay == null)
            return;

        resultOverlay.SetActive(true);
        if (resultCanvasGroup == null)
            resultCanvasGroup = GetOrAddCanvasGroup(resultOverlay);

        entranceSequence?.Kill();
        resultCanvasGroup.DOKill();
        resultCanvasGroup.alpha = 0f;
        resultCanvasGroup.interactable = true;
        resultCanvasGroup.blocksRaycasts = true;

        if (resultContent != null)
        {
            resultContent.DOKill();
            resultContent.localScale = contentInitialScale * entranceScale;
        }

        if (resultTitleText != null)
        {
            resultTitleText.transform.DOKill();
            resultTitleText.transform.localScale = titleInitialScale * 0.72f;
        }

        entranceSequence = DOTween.Sequence().SetUpdate(true);
        entranceSequence.Join(resultCanvasGroup.DOFade(1f, fadeDuration));
        if (resultContent != null)
            entranceSequence.Join(resultContent.DOScale(contentInitialScale, entranceDuration).SetEase(Ease.OutBack));
        if (resultTitleText != null)
            entranceSequence.Insert(0.12f, resultTitleText.transform.DOScale(titleInitialScale, 0.42f).SetEase(Ease.OutBack));

        SetVictoryGlow(isWinner);
    }

    private void SetVictoryGlow(bool isWinner)
    {
        glowFadeTween?.Kill();
        glowScaleTween?.Kill();

        if (victoryGlow == null)
            return;

        victoryGlow.SetActive(isWinner);
        if (!isWinner)
            return;

        if (victoryGlowCanvasGroup == null)
            victoryGlowCanvasGroup = GetOrAddCanvasGroup(victoryGlow);

        victoryGlowCanvasGroup.DOKill();
        victoryGlowCanvasGroup.alpha = 0f;
        glowFadeTween = victoryGlowCanvasGroup.DOFade(victoryGlowAlpha, 0.7f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);

        if (victoryGlowTransform != null)
        {
            victoryGlowTransform.DOKill();
            victoryGlowTransform.localScale = glowInitialScale;
            glowScaleTween = victoryGlowTransform.DOScale(glowInitialScale * victoryGlowPulseScale, victoryGlowPulseDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }
    }

    private static void ApplyAvatars(Image playerAvatar, Image opponentAvatar)
    {
        int localAvatar = PlayerProfileStore.AvatarIndex;
        int opponentAvatarIndex = PlayerProfileStore.NoAvatar;

        NetworkPlayerState[] states = FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None);
        for (int i = 0; i < states.Length; i++)
        {
            NetworkPlayerState state = states[i];
            if (state == null || state.Object == null || !state.Object.IsValid) continue;

            if (state.HasInputAuthority) localAvatar = state.AvatarIndex;
            else opponentAvatarIndex = state.AvatarIndex;
        }

        SetAvatar(playerAvatar, localAvatar);
        SetAvatar(opponentAvatar, opponentAvatarIndex);
    }

    private static void SetAvatar(Image image, int index)
    {
        if (image == null) return;
        Sprite sprite = PlayerProfileStore.GetAvatarSprite(index);
        image.sprite = sprite;
        image.enabled = sprite != null;
        image.preserveAspect = true;
    }

    private static Image FindAvatar(Transform root, string name)
    {
        if (root == null) return null;
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == name) return all[i].GetComponent<Image>();
        return null;
    }

    private void ResolvePlayerNames(out string localName, out string opponentName)
    {
        localName = playerData != null && !string.IsNullOrWhiteSpace(playerData.Nickname) ? playerData.Nickname : "PLAYER";
        opponentName = "OPPONENT";

        NetworkPlayerState[] states = FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None);
        for (int i = 0; i < states.Length; i++)
        {
            NetworkPlayerState state = states[i];
            if (state == null || state.Object == null || !state.Object.IsValid)
                continue;

            string nickname = state.Nickname.ToString();
            if (string.IsNullOrWhiteSpace(nickname))
                continue;

            if (state.HasInputAuthority)
                localName = nickname;
            else
                opponentName = nickname;
        }
    }

    private void OnNewMatchClicked()
    {
        BeginMenuTransition(true);
    }

    private void OnMenuClicked()
    {
        BeginMenuTransition(false);
    }

    private void BeginMenuTransition(bool startSearching)
    {
        if (transitioning)
            return;

        transitioning = true;
        if (newMatchButton != null) newMatchButton.interactable = false;
        if (menuButton != null) menuButton.interactable = false;

        NetworkLauncher launcher = NetworkLauncher.Instance;
        if (launcher == null)
            launcher = FindObjectOfType<NetworkLauncher>();

        if (launcher != null)
        {
            launcher.ReturnToMenu(menuSceneBuildIndex, startSearching);
            return;
        }

        StartCoroutine(ReturnToMenuFallback());
    }

    private IEnumerator ReturnToMenuFallback()
    {
        NetworkRunner runner = FindObjectOfType<NetworkRunner>();
        if (runner != null)
        {
            var shutdownTask = runner.Shutdown();
            while (!shutdownTask.IsCompleted)
                yield return null;
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(menuSceneBuildIndex);
        if (operation != null)
        {
            while (!operation.isDone)
                yield return null;
        }
    }

    private void AutoBindReferences()
    {
        if (resultOverlay == null)
        {
            GameObject found = GameObject.Find("MatchResultWindow");
            if (found != null)
                resultOverlay = found;
        }

        Transform root = resultOverlay != null ? resultOverlay.transform : transform;
        Transform topBar = FindTransform(root, "TopPlayerBar", "OpponentBar");
        Transform bottomBar = FindTransform(root, "BottomPlayerBar", "PlayerBar");
        Transform rewardPanel = FindTransform(root, "RewardPanel");
        Transform buttonsRow = FindTransform(root, "ButtonsRow");

        if (resultContent == null)
            resultContent = FindRect(root, "CenterPanel", "ResultContent", "ResultPanel");
        if (resultCanvasGroup == null && resultOverlay != null)
            resultCanvasGroup = GetOrAddCanvasGroup(resultOverlay);
        if (resultTitleText == null)
            resultTitleText = FindText(root, "ResultTitleText", "ResultTitle", "OutcomeText", "ResultOutcomeText", "VictoryDefeatText", "MatchOutcomeText", "TitleText");
        if (resultTitleText == null)
            resultTitleText = FindOutcomeText(root);
        if (resultSubtitleText == null)
            resultSubtitleText = FindText(root, "ResultSubtitleText", "SubtitleText", "ResultDescriptionText");
        if (localPlayerNameText == null)
            localPlayerNameText = FindText(bottomBar != null ? bottomBar : root, "PlayerNameText", "LocalPlayerNameText", "YourNameText");
        if (opponentPlayerNameText == null)
            opponentPlayerNameText = FindText(topBar != null ? topBar : root, "OpponentNameText", "OpponentPlayerNameText", "EnemyNameText");
        if (trophyDeltaText == null)
            trophyDeltaText = FindText(bottomBar != null ? bottomBar : root, "TrophyDeltaText", "TrophiesDeltaText", "TrophyText");
        if (coinDeltaText == null)
            coinDeltaText = FindText(rewardPanel != null ? rewardPanel : root, "TextCoin", "CoinDeltaText", "CoinsDeltaText", "CoinText");
        if (newMatchButton == null)
            newMatchButton = FindButton(buttonsRow != null ? buttonsRow : root, "B_PlayAgain", "NewMatchButton", "PlayAgainButton", "PlayAgain");
        if (menuButton == null)
            menuButton = FindButton(buttonsRow != null ? buttonsRow : root, "B_Ok", "MenuButton", "ReturnToMenuButton", "OkButton", "Ok");

        if (newMatchButtonText == null && newMatchButton != null)
            newMatchButtonText = newMatchButton.GetComponentInChildren<TMP_Text>(true);
        if (menuButtonText == null && menuButton != null)
            menuButtonText = menuButton.GetComponentInChildren<TMP_Text>(true);

        if (victoryGlow == null)
        {
            Transform glow = FindTransform(root, "WinLight", "VictoryGlow", "WinGlow", "VictoryLight");
            if (glow != null)
                victoryGlow = glow.gameObject;
        }

        if (victoryGlow != null)
        {
            if (victoryGlowCanvasGroup == null)
                victoryGlowCanvasGroup = GetOrAddCanvasGroup(victoryGlow);
            if (victoryGlowTransform == null)
                victoryGlowTransform = victoryGlow.transform as RectTransform;

            if (resultTitleText != null && resultTitleText.transform.IsChildOf(victoryGlow.transform))
            {
                Transform safeParent = resultContent != null ? resultContent : (resultOverlay != null ? resultOverlay.transform : transform);
                resultTitleText.transform.SetParent(safeParent, true);
            }
        }

        if (resultTitleText == null)
            Debug.LogWarning("[MatchResultController] Outcome title TMP is not assigned. Name the title object ResultTitleText or assign it in Inspector.", this);
    }

    private static TMP_Text FindOutcomeText(Transform root)
    {
        if (root == null) return null;
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;
            string value = texts[i].text != null ? texts[i].text.Trim() : string.Empty;
            string objectName = texts[i].gameObject.name;
            if (value.IndexOf("VICTORY", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("DEFEAT", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("LOSS", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                objectName.IndexOf("Outcome", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                objectName.IndexOf("Victory", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                objectName.IndexOf("Defeat", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return texts[i];
        }
        return null;
    }

    private static Transform FindTransform(Transform root, params string[] names)
    {
        if (root == null)
            return null;
        Transform[] items = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < items.Length; i++)
        {
            for (int j = 0; j < names.Length; j++)
            {
                if (string.Equals(items[i].name, names[j], System.StringComparison.OrdinalIgnoreCase))
                    return items[i];
            }
        }
        return null;
    }

    private static RectTransform FindRect(Transform root, params string[] names)
    {
        return FindTransform(root, names) as RectTransform;
    }

    private static TMP_Text FindText(Transform root, params string[] names)
    {
        if (root == null)
            return null;
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            for (int j = 0; j < names.Length; j++)
            {
                if (string.Equals(texts[i].name, names[j], System.StringComparison.OrdinalIgnoreCase))
                    return texts[i];
            }
        }
        return null;
    }

    private static Button FindButton(Transform root, params string[] names)
    {
        if (root == null)
            return null;
        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            for (int j = 0; j < names.Length; j++)
            {
                if (string.Equals(buttons[i].name, names[j], System.StringComparison.OrdinalIgnoreCase))
                    return buttons[i];
            }
        }
        return null;
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject target)
    {
        if (target == null)
            return null;
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.AddComponent<CanvasGroup>();
    }

    private static void SetButtonLabel(Button button, TMP_Text explicitText, string value)
    {
        if (explicitText != null)
        {
            explicitText.text = value;
            return;
        }
        if (button == null)
            return;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = value;
    }

    private static string FormatDelta(int value)
    {
        return value > 0 ? $"+{value}" : value.ToString();
    }
}
