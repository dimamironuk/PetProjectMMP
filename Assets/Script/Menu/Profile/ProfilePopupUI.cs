using System.Collections.Generic;
using DG.Tweening;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ProfilePopupUI : MonoBehaviour
{
    [Header("Open profile (nickname plate in main menu)")]
    [SerializeField] private Button openButton;

    [Header("Profile window")]
    [SerializeField] private CanvasGroup profileRoot;
    [SerializeField] private RectTransform profileWindow;
    [SerializeField] private Image avatarImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text trophiesText;
    [SerializeField] private TMP_Text winsText;
    [SerializeField] private TMP_Text cardsText;
    [SerializeField] private Button avatarEditButton;
    [SerializeField] private Button nameEditButton;
    [SerializeField] private Button trophiesButton;
    [SerializeField] private Button winsButton;
    [SerializeField] private Button cardsButton;
    [SerializeField] private Button profileCloseButton;
    [SerializeField] private Button profileDimButton;

    [Header("Change avatar window")]
    [SerializeField] private CanvasGroup avatarRoot;
    [SerializeField] private RectTransform avatarWindow;
    [SerializeField] private Button[] avatarOptions;
    [SerializeField] private Button saveAvatarButton;
    [SerializeField] private Button avatarCloseButton;
    [SerializeField] private Button avatarDimButton;

    [Header("Change name window")]
    [SerializeField] private CanvasGroup nameRoot;
    [SerializeField] private RectTransform nameWindow;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button saveNameButton;
    [SerializeField] private Button nameCloseButton;
    [SerializeField] private Button nameDimButton;

    [Header("Small info popup and messages")]
    [SerializeField] private CanvasGroup tooltip;
    [SerializeField] private TMP_Text tooltipText;
    [SerializeField] private float tooltipDuration = 2f;
    [SerializeField] private ShopToastUI toast;

    [Header("Rules")]
    [SerializeField, Min(0)] private int renameCost = 100;
    [SerializeField, Min(1)] private int minNameLength = 3;
    [SerializeField, Min(1)] private int maxNameLength = 16;

    private IPlayerDataService playerDataService;
    private int selectedAvatar = PlayerProfileStore.NoAvatar;
    private bool renameInProgress;
    private Sequence tooltipSequence;

    [Inject]
    public void Construct(IPlayerDataService service)
    {
        playerDataService = service;
    }

    private void Awake()
    {
        Listen(openButton, OpenProfile);

        Listen(avatarEditButton, OpenAvatarWindow);
        Listen(nameEditButton, OpenNameWindow);
        Listen(trophiesButton, () => ShowTooltip(trophiesButton, "Trophies: " + Trophies()));
        Listen(winsButton, () => ShowTooltip(winsButton, "Wins: " + PlayerProfileStore.Wins));
        Listen(cardsButton, () => ShowTooltip(cardsButton, "Owned cards: " + OwnedCards()));
        Listen(profileCloseButton, () => Close(profileRoot, profileWindow));
        Listen(profileDimButton, () => Close(profileRoot, profileWindow));

        if (avatarOptions != null)
        {
            for (int i = 0; i < avatarOptions.Length; i++)
            {
                int index = i;
                Listen(avatarOptions[i], () => SelectAvatar(index));
            }
        }
        Listen(saveAvatarButton, SaveAvatar);
        Listen(avatarCloseButton, () => BackToProfile(avatarRoot, avatarWindow));
        Listen(avatarDimButton, () => BackToProfile(avatarRoot, avatarWindow));

        Listen(saveNameButton, SaveName);
        Listen(nameCloseButton, () => BackToProfile(nameRoot, nameWindow));
        Listen(nameDimButton, () => BackToProfile(nameRoot, nameWindow));

        if (nameInput != null)
            nameInput.characterLimit = maxNameLength;

        HideInstant(profileRoot);
        HideInstant(avatarRoot);
        HideInstant(nameRoot);
        if (tooltip != null) { tooltip.alpha = 0f; tooltip.blocksRaycasts = false; }
    }

    private void OnEnable()
    {
        PlayerProfileStore.Changed += RefreshProfile;
    }

    private void OnDisable()
    {
        PlayerProfileStore.Changed -= RefreshProfile;
    }

    private void OnDestroy()
    {
        tooltipSequence?.Kill();
    }

    public void OpenProfile()
    {
        RefreshProfile();
        Open(profileRoot, profileWindow);
    }

    private void RefreshProfile()
    {
        if (avatarImage != null)
            avatarImage.sprite = PlayerProfileStore.GetAvatarSprite(PlayerProfileStore.AvatarIndex);
        if (nameText != null)
            nameText.text = playerDataService != null ? playerDataService.Nickname : "Player";
        if (trophiesText != null) trophiesText.text = Trophies().ToString();
        if (winsText != null) winsText.text = PlayerProfileStore.Wins.ToString();
        if (cardsText != null) cardsText.text = OwnedCards().ToString();
    }

    private int Trophies() => playerDataService != null ? playerDataService.Trophies : 0;

    private int OwnedCards()
    {
        if (playerDataService == null || playerDataService.Data == null || playerDataService.Data.OwnedCards == null)
            return 0;

        HashSet<string> unique = new HashSet<string>();
        foreach (UserCardState card in playerDataService.Data.OwnedCards)
            if (card != null && !string.IsNullOrEmpty(card.CardId)) unique.Add(card.CardId);
        return unique.Count;
    }

    private void ShowTooltip(Button source, string message)
    {
        if (tooltip == null || tooltipText == null) return;

        tooltipText.text = message;
        RectTransform tip = tooltip.transform as RectTransform;
        RectTransform target = source != null ? source.transform as RectTransform : null;
        if (tip != null && target != null)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 topCenter = (corners[1] + corners[2]) * 0.5f;
            tip.position = topCenter;
            tip.anchoredPosition += new Vector2(0f, 14f);
        }

        tooltipSequence?.Kill();
        tooltip.alpha = 0f;
        tooltip.transform.localScale = Vector3.one * 0.85f;
        tooltipSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .Append(tooltip.DOFade(1f, 0.15f))
            .Join(tooltip.transform.DOScale(1f, 0.15f).SetEase(Ease.OutBack))
            .AppendInterval(tooltipDuration)
            .Append(tooltip.DOFade(0f, 0.25f));
    }

    private void OpenAvatarWindow()
    {
        selectedAvatar = PlayerProfileStore.AvatarIndex;
        RefreshAvatarOptions();
        Close(profileRoot, profileWindow);
        Open(avatarRoot, avatarWindow);
    }

    private void SelectAvatar(int index)
    {
        selectedAvatar = index;
        RefreshAvatarOptions();
    }

    private void RefreshAvatarOptions()
    {
        if (avatarOptions == null) return;

        for (int i = 0; i < avatarOptions.Length; i++)
        {
            if (avatarOptions[i] == null) continue;

            bool selected = i == selectedAvatar;
            Transform option = avatarOptions[i].transform;
            option.DOKill();
            option.DOScale(selected ? 1.12f : 0.92f, 0.15f).SetUpdate(true);

            Image image = avatarOptions[i].targetGraphic as Image;
            if (image != null)
                image.color = selected || selectedAvatar == PlayerProfileStore.NoAvatar
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.55f);
        }
    }

    private void SaveAvatar()
    {
        if (selectedAvatar == PlayerProfileStore.NoAvatar)
        {
            ShowToast("Choose an avatar first");
            return;
        }

        PlayerProfileStore.AvatarIndex = selectedAvatar;
        RefreshProfile();
        BackToProfile(avatarRoot, avatarWindow);
        ShowToast("Avatar changed!");
    }

    private void OpenNameWindow()
    {
        if (nameInput != null)
            nameInput.text = playerDataService != null ? playerDataService.Nickname : string.Empty;
        if (priceText != null)
            priceText.text = "x" + renameCost;
        Close(profileRoot, profileWindow);
        Open(nameRoot, nameWindow);
    }

    private void SaveName()
    {
        if (renameInProgress) return;

        string newName = nameInput != null ? nameInput.text.Trim() : string.Empty;
        string currentName = playerDataService != null ? playerDataService.Nickname : string.Empty;

        if (newName.Length < minNameLength || newName.Length > maxNameLength)
        {
            ShowToast($"Name must be {minNameLength}-{maxNameLength} characters");
            return;
        }

        if (newName == currentName)
        {
            ShowToast("This is already your name");
            return;
        }

        if (playerDataService == null || playerDataService.Tickets < renameCost)
        {
            ShowToast("Not enough crystals");
            return;
        }

        if (!PlayFabClientAPI.IsClientLoggedIn())
        {
            ApplyNewName(newName);
            return;
        }

        renameInProgress = true;
        if (saveNameButton != null) saveNameButton.interactable = false;

        PlayFabClientAPI.UpdateUserTitleDisplayName(
            new UpdateUserTitleDisplayNameRequest { DisplayName = newName },
            _ =>
            {
                renameInProgress = false;
                if (saveNameButton != null) saveNameButton.interactable = true;
                ApplyNewName(newName);
            },
            error =>
            {
                renameInProgress = false;
                if (saveNameButton != null) saveNameButton.interactable = true;

                string message = error.Error == PlayFabErrorCode.NameNotAvailable ? "This name is already taken"
                    : error.Error == PlayFabErrorCode.ProfaneDisplayName ? "This name is not allowed"
                    : "Could not change the name. Try again";
                ShowToast(message);
                Debug.LogWarning("[Profile] Rename failed: " + error.GenerateErrorReport(), this);
            });
    }

    private void ApplyNewName(string newName)
    {
        playerDataService.AddTickets(-renameCost);
        playerDataService.SetProfile(newName, playerDataService.Trophies);
        RefreshProfile();
        BackToProfile(nameRoot, nameWindow);
        ShowToast("Name changed!");
    }

    private void BackToProfile(CanvasGroup root, RectTransform window)
    {
        Close(root, window);
        RefreshProfile();
        Open(profileRoot, profileWindow);
    }

    private void ShowToast(string message)
    {
        if (toast != null) toast.Show(message);
        else Debug.Log("[Profile] " + message, this);
    }

    private static void Listen(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private void Open(CanvasGroup root, RectTransform window)
    {
        if (root == null) return;

        root.gameObject.SetActive(true);
        root.transform.SetAsLastSibling();
        if (tooltip != null) tooltip.transform.SetAsLastSibling();
        if (toast != null) toast.transform.SetAsLastSibling();
        root.DOKill();
        root.alpha = 0f;
        root.interactable = true;
        root.blocksRaycasts = true;
        root.DOFade(1f, 0.2f).SetUpdate(true);

        if (window != null)
        {
            window.DOKill();
            window.localScale = Vector3.one * 0.85f;
            window.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private static void Close(CanvasGroup root, RectTransform window)
    {
        if (root == null || !root.gameObject.activeSelf) return;

        root.DOKill();
        root.interactable = false;
        root.blocksRaycasts = false;
        root.DOFade(0f, 0.15f).SetUpdate(true).OnComplete(() => root.gameObject.SetActive(false));

        if (window != null)
        {
            window.DOKill();
            window.DOScale(0.9f, 0.15f).SetUpdate(true);
        }
    }

    private static void HideInstant(CanvasGroup root)
    {
        if (root == null) return;
        root.alpha = 0f;
        root.interactable = false;
        root.blocksRaycasts = false;
        root.gameObject.SetActive(false);
    }
}
