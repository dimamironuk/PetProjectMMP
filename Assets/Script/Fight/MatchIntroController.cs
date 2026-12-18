using DG.Tweening;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchIntroController : MonoBehaviour
{
    [SerializeField] private GameObject introOverlay;
    [SerializeField] private RectTransform centerPanel;
    [SerializeField] private CanvasGroup overlayCanvasGroup;
    [SerializeField] private CanvasGroup dimCanvasGroup;
    [SerializeField] private TMP_Text versusText;
    [SerializeField] private TMP_Text opponentNameText;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text opponentTrophyText;
    [SerializeField] private TMP_Text playerTrophyText;
    [SerializeField] private Image playerAvatarImage;
    [SerializeField] private Image opponentAvatarImage;
    [SerializeField] private RectTransform opponentBar;
    [SerializeField] private RectTransform playerBar;
    [SerializeField] private RectTransform upperDivider;
    [SerializeField] private RectTransform lowerDivider;
    [SerializeField] private GameObject glowObject;
    [SerializeField] private CanvasGroup glowCanvasGroup;
    [SerializeField] private RectTransform glowTransform;
    [SerializeField] private float fadeInDuration = 0.42f;
    [SerializeField] private float barEntranceDuration = 0.72f;
    [SerializeField] private float centerEntranceDuration = 0.68f;
    [SerializeField] private float holdDuration = 2.1f;
    [SerializeField] private float fadeOutDuration = 0.48f;
    [SerializeField] private float barSlideDistance = 460f;
    [SerializeField] private float centerStartScale = 0.84f;
    [SerializeField] private float barStartScale = 0.86f;
    [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.82f;
    [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.8f;

    private MatchNetworkController matchController;
    private Sequence introSequence;
    private Vector2 opponentBarRestPosition;
    private Vector2 playerBarRestPosition;
    private Vector3 centerRestScale = Vector3.one;
    private Vector3 versusRestScale = Vector3.one;
    private Vector3 opponentBarRestScale = Vector3.one;
    private Vector3 playerBarRestScale = Vector3.one;
    private Vector3 upperDividerRestScale = Vector3.one;
    private Vector3 lowerDividerRestScale = Vector3.one;
    private Vector3 glowRestScale = Vector3.one;
    private bool hasPlayed;

    private void Awake()
    {
        if (introOverlay == null)
            introOverlay = gameObject;

        AutoBindReferences();
        CacheRestingTransforms();
        PrepareHiddenState();
    }

    private void Update()
    {
        if (hasPlayed)
            return;

        if (matchController == null)
            matchController = FindObjectOfType<MatchNetworkController>();

        if (matchController == null || !matchController.IsNetworkReady)
            return;

        if (matchController.CurrentState != MatchState.MatchIntro)
            return;

        hasPlayed = true;
        PopulatePlayerDetails();
        PlayIntro();
    }

    private void OnDestroy()
    {
        introSequence?.Kill();
        if (overlayCanvasGroup != null) overlayCanvasGroup.DOKill();
        if (dimCanvasGroup != null) dimCanvasGroup.DOKill();
        if (centerPanel != null) centerPanel.DOKill();
        if (versusText != null) versusText.transform.DOKill();
        if (opponentBar != null) opponentBar.DOKill();
        if (playerBar != null) playerBar.DOKill();
        if (upperDivider != null) upperDivider.DOKill();
        if (lowerDivider != null) lowerDivider.DOKill();
        if (glowCanvasGroup != null) glowCanvasGroup.DOKill();
        if (glowTransform != null) glowTransform.DOKill();
    }

    private void AutoBindReferences()
    {
        Transform root = introOverlay != null ? introOverlay.transform : transform;

        if (centerPanel == null)
            centerPanel = FindRect(root, "CenterPanel");

        if (overlayCanvasGroup == null && introOverlay != null)
            overlayCanvasGroup = GetOrAddCanvasGroup(introOverlay);

        if (dimCanvasGroup == null)
        {
            Transform dim = FindTransform(root, "DimBackground");
            if (dim != null)
                dimCanvasGroup = GetOrAddCanvasGroup(dim.gameObject);
        }

        if (versusText == null)
            versusText = FindText(root, "ResultTitleText", "VersusText", "VSText");

        Transform topBar = FindTransform(root, "TopPlayerBar", "OpponentBar");
        Transform bottomBar = FindTransform(root, "BottomPlayerBar", "PlayerBar");

        if (opponentBar == null)
            opponentBar = topBar as RectTransform;
        if (playerBar == null)
            playerBar = bottomBar as RectTransform;

        if (opponentNameText == null)
            opponentNameText = FindText(topBar != null ? topBar : root, "OpponentNameText", "PlayerNameText", "NameText");

        if (playerNameText == null)
            playerNameText = FindText(bottomBar != null ? bottomBar : root, "PlayerNameText", "LocalPlayerNameText", "NameText");

        if (opponentTrophyText == null && topBar != null)
            opponentTrophyText = FindText(topBar, "OpponentTrophyText", "TrophyText", "TrophyCountText", "TrophyDeltaText");

        if (playerTrophyText == null && bottomBar != null)
            playerTrophyText = FindText(bottomBar, "PlayerTrophyText", "TrophyText", "TrophyCountText", "TrophyDeltaText");

        if (upperDivider == null)
            upperDivider = FindRect(root, "divUp", "UpperDivider");

        if (lowerDivider == null)
            lowerDivider = FindRect(root, "divDown", "LowerDivider");

        if (glowObject == null)
        {
            Transform glow = FindTransform(root, "WinLight", "VersusGlow", "CenterGlow");
            if (glow != null)
                glowObject = glow.gameObject;
        }

        if (glowObject != null)
        {
            if (glowCanvasGroup == null)
                glowCanvasGroup = GetOrAddCanvasGroup(glowObject);
            if (glowTransform == null)
                glowTransform = glowObject.transform as RectTransform;
        }
    }

    private void CacheRestingTransforms()
    {
        if (centerPanel != null)
            centerRestScale = centerPanel.localScale;
        if (versusText != null)
            versusRestScale = versusText.transform.localScale;
        if (opponentBar != null)
        {
            opponentBarRestPosition = opponentBar.anchoredPosition;
            opponentBarRestScale = opponentBar.localScale;
        }
        if (playerBar != null)
        {
            playerBarRestPosition = playerBar.anchoredPosition;
            playerBarRestScale = playerBar.localScale;
        }
        if (upperDivider != null)
            upperDividerRestScale = upperDivider.localScale;
        if (lowerDivider != null)
            lowerDividerRestScale = lowerDivider.localScale;
        if (glowTransform != null)
            glowRestScale = glowTransform.localScale;
    }

    private void PrepareHiddenState()
    {
        if (overlayCanvasGroup != null)
        {
            overlayCanvasGroup.alpha = 0f;
            overlayCanvasGroup.interactable = false;
            overlayCanvasGroup.blocksRaycasts = false;
        }

        if (dimCanvasGroup != null)
            dimCanvasGroup.alpha = 0f;

        if (glowCanvasGroup != null)
            glowCanvasGroup.alpha = 0f;

        if (glowObject != null)
            glowObject.SetActive(false);

        if (versusText != null)
            versusText.text = "VS";
    }

    private void PopulatePlayerDetails()
    {
        string localName = "PLAYER";
        string opponentName = "OPPONENT";
        int localTrophies = 0;
        int opponentTrophies = 0;

        NetworkPlayerState[] states = FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None);
        for (int i = 0; i < states.Length; i++)
        {
            NetworkPlayerState state = states[i];
            if (state == null || state.Object == null || !state.Object.IsValid)
                continue;

            string nickname = state.Nickname.ToString();
            if (string.IsNullOrWhiteSpace(nickname))
                nickname = state.HasInputAuthority ? "PLAYER" : "OPPONENT";

            if (state.HasInputAuthority)
            {
                localName = nickname;
                localTrophies = state.Trophies;
            }
            else
            {
                opponentName = nickname;
                opponentTrophies = state.Trophies;
            }
        }

        if (playerNameText != null)
            playerNameText.text = localName;
        if (opponentNameText != null)
            opponentNameText.text = opponentName;
        if (playerTrophyText != null)
            playerTrophyText.text = localTrophies.ToString("N0");
        if (opponentTrophyText != null)
            opponentTrophyText.text = opponentTrophies.ToString("N0");

        Transform avatarRoot = introOverlay != null ? introOverlay.transform : transform;
        if (playerAvatarImage == null) playerAvatarImage = FindAvatar(avatarRoot, "PlayerAvatar");
        if (opponentAvatarImage == null) opponentAvatarImage = FindAvatar(avatarRoot, "OpponentAvatar");
        ApplyAvatars(playerAvatarImage, opponentAvatarImage);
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

    private void PlayIntro()
    {
        if (introOverlay != null && !introOverlay.activeSelf)
            introOverlay.SetActive(true);

        if (overlayCanvasGroup == null && introOverlay != null)
            overlayCanvasGroup = GetOrAddCanvasGroup(introOverlay);

        if (overlayCanvasGroup == null)
            return;

        overlayCanvasGroup.DOKill();
        overlayCanvasGroup.alpha = 0f;
        overlayCanvasGroup.interactable = true;
        overlayCanvasGroup.blocksRaycasts = true;

        if (dimCanvasGroup != null)
        {
            dimCanvasGroup.DOKill();
            dimCanvasGroup.alpha = 0f;
        }

        if (centerPanel != null)
        {
            centerPanel.DOKill();
            centerPanel.localScale = centerRestScale * centerStartScale;
        }

        if (opponentBar != null)
        {
            opponentBar.DOKill();
            opponentBar.anchoredPosition = opponentBarRestPosition + Vector2.right * barSlideDistance;
            opponentBar.localScale = opponentBarRestScale * barStartScale;
        }

        if (playerBar != null)
        {
            playerBar.DOKill();
            playerBar.anchoredPosition = playerBarRestPosition + Vector2.left * barSlideDistance;
            playerBar.localScale = playerBarRestScale * barStartScale;
        }

        if (versusText != null)
        {
            versusText.transform.DOKill();
            versusText.transform.localScale = versusRestScale * 0.25f;
            versusText.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        }

        if (upperDivider != null)
        {
            upperDivider.DOKill();
            upperDivider.localScale = new Vector3(0f, upperDividerRestScale.y, upperDividerRestScale.z);
        }

        if (lowerDivider != null)
        {
            lowerDivider.DOKill();
            lowerDivider.localScale = new Vector3(0f, lowerDividerRestScale.y, lowerDividerRestScale.z);
        }

        if (glowObject != null)
            glowObject.SetActive(true);

        if (glowCanvasGroup != null)
        {
            glowCanvasGroup.DOKill();
            glowCanvasGroup.alpha = 0f;
        }

        if (glowTransform != null)
        {
            glowTransform.DOKill();
            glowTransform.localScale = glowRestScale * 0.72f;
        }

        introSequence?.Kill();
        introSequence = DOTween.Sequence().SetUpdate(true);
        introSequence.Join(overlayCanvasGroup.DOFade(1f, fadeInDuration));

        if (dimCanvasGroup != null)
            introSequence.Join(dimCanvasGroup.DOFade(dimAlpha, fadeInDuration));

        if (centerPanel != null)
        {
            introSequence.Join(
                centerPanel.DOScale(centerRestScale, centerEntranceDuration)
                    .SetEase(Ease.OutBack)
            );
        }

        if (opponentBar != null)
        {
            introSequence.Insert(
                0.12f,
                opponentBar.DOAnchorPos(opponentBarRestPosition, barEntranceDuration)
                    .SetEase(Ease.OutBack)
            );
            introSequence.Insert(
                0.12f,
                opponentBar.DOScale(opponentBarRestScale, barEntranceDuration)
                    .SetEase(Ease.OutBack)
            );
        }

        if (playerBar != null)
        {
            introSequence.Insert(
                0.2f,
                playerBar.DOAnchorPos(playerBarRestPosition, barEntranceDuration)
                    .SetEase(Ease.OutBack)
            );
            introSequence.Insert(
                0.2f,
                playerBar.DOScale(playerBarRestScale, barEntranceDuration)
                    .SetEase(Ease.OutBack)
            );
        }

        if (versusText != null)
        {
            introSequence.Insert(
                0.38f,
                versusText.transform.DOScale(versusRestScale, 0.48f)
                    .SetEase(Ease.OutBack)
            );
            introSequence.Insert(
                0.38f,
                versusText.transform.DOLocalRotate(Vector3.zero, 0.48f)
                    .SetEase(Ease.OutElastic)
            );
        }

        if (upperDivider != null)
            introSequence.Insert(0.32f, upperDivider.DOScaleX(upperDividerRestScale.x, 0.5f).SetEase(Ease.OutCubic));
        if (lowerDivider != null)
            introSequence.Insert(0.42f, lowerDivider.DOScaleX(lowerDividerRestScale.x, 0.5f).SetEase(Ease.OutCubic));

        if (glowCanvasGroup != null)
        {
            introSequence.Insert(
                0.28f,
                glowCanvasGroup.DOFade(glowAlpha, 0.42f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(4, LoopType.Yoyo)
            );
        }

        if (glowTransform != null)
        {
            introSequence.Insert(
                0.28f,
                glowTransform.DOScale(glowRestScale, 0.55f)
                    .SetEase(Ease.OutBack)
            );
        }

        introSequence.AppendInterval(holdDuration);
        introSequence.Append(overlayCanvasGroup.DOFade(0f, fadeOutDuration));
        if (dimCanvasGroup != null)
            introSequence.Join(dimCanvasGroup.DOFade(0f, fadeOutDuration));

        introSequence.OnComplete(() =>
        {
            overlayCanvasGroup.alpha = 0f;
            overlayCanvasGroup.interactable = false;
            overlayCanvasGroup.blocksRaycasts = false;
            if (dimCanvasGroup != null)
                dimCanvasGroup.alpha = 0f;
            if (glowCanvasGroup != null)
                glowCanvasGroup.alpha = 0f;
            if (glowObject != null)
                glowObject.SetActive(false);
        });
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject target)
    {
        if (target == null)
            return null;
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.AddComponent<CanvasGroup>();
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
}
