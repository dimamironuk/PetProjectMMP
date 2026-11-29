using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

public class CardDetailsPopupUI : MonoBehaviour, IPointerClickHandler
{
    [Header("Animation")]
    [SerializeField] private Image dimBackground;
    [SerializeField] private RectTransform popupFrame;
    [SerializeField] private float openDuration = 0.28f;
    [SerializeField] private float closeDuration = 0.18f;
    [SerializeField, Range(0f, 1f)] private float dimTargetAlpha = 0.72f;

    [Header("Card Overview")]
    [SerializeField] private Image cardIcon;
    [SerializeField] private TMP_Text cardNameText;
    [SerializeField] private Image rarityBannerImage;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text cardDescriptionText;

    [Header("Stats Display")]
    [SerializeField] private GameObject attackRoot;
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private GameObject hpRoot;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private GameObject synergyRoot;
    [SerializeField] private TMP_Text synergyText;

    [Header("Level Progress")]
    [SerializeField] private TMP_Text currentLevelText;
    [SerializeField] private TMP_Text nextLevelText;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private Slider levelSlider;
    [SerializeField] private TMP_Text copiesProgressText;

    [Header("Upgrade Cost (Token & Gold)")]
    [SerializeField] private Image tokenCostIcon;
    [SerializeField] private TMP_Text tokenCostText;
    [SerializeField] private Image goldCostIcon;
    [SerializeField] private TMP_Text goldCostText;
    [SerializeField] private Color affordableTextColor = new Color(0.35f, 0.08f, 0.08f, 1f);
    [SerializeField] private Color insufficientTextColor = new Color(0.75f, 0.12f, 0.12f, 1f);

    [Header("Buttons")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button closeButton;

    private CardInventoryService inventoryService;
    private IPlayerDataService playerDataService;

    private CardData currentCard;
    private UserCardState currentState;
    private Action onUpgradeCallback;
    private Sequence activeSequence;
    private bool isClosing;
    private bool hasBeenShown;
    private bool hasValidatedReferences;

    [Inject]
    public void Construct(CardInventoryService inventoryService, IPlayerDataService playerDataService)
    {
        this.inventoryService = inventoryService;
        this.playerDataService = playerDataService;
    }

    private void Awake()
    {
        EnsureInjected();
        ValidateInspectorReferences();
        TryAutoBindMissingReferences();
        BindButtons();
        HideImmediate();
    }

    private void Start()
    {
        if (!hasBeenShown && gameObject.activeSelf)
        {
            HideImmediate();
        }
    }

    private void OnDestroy()
    {
        activeSequence?.Kill();
    }

    private void EnsureInjected()
    {
        if (inventoryService != null && playerDataService != null) return;

        SceneContext sceneContext = FindObjectOfType<SceneContext>();
        if (sceneContext != null && sceneContext.Container != null)
        {
            sceneContext.Container.Inject(this);
        }

        if ((inventoryService == null || playerDataService == null) && ProjectContext.HasInstance)
        {
            ProjectContext.Instance.Container.Inject(this);
        }
    }

    private void ValidateInspectorReferences()
    {
        if (hasValidatedReferences) return;
        hasValidatedReferences = true;

        if (dimBackground == null) Debug.LogWarning("[CardDetailsPopupUI] dimBackground is unassigned in Inspector.", this);
        if (popupFrame == null) Debug.LogWarning("[CardDetailsPopupUI] popupFrame is unassigned in Inspector.", this);
        if (cardIcon == null) Debug.LogWarning("[CardDetailsPopupUI] cardIcon is unassigned in Inspector.", this);
        if (cardNameText == null) Debug.LogWarning("[CardDetailsPopupUI] cardNameText is unassigned in Inspector.", this);
        if (cardDescriptionText == null) Debug.LogWarning("[CardDetailsPopupUI] cardDescriptionText is unassigned in Inspector.", this);
        if (attackText == null) Debug.LogWarning("[CardDetailsPopupUI] attackText is unassigned in Inspector.", this);
        if (hpText == null) Debug.LogWarning("[CardDetailsPopupUI] hpText is unassigned in Inspector.", this);
        if (synergyText == null) Debug.LogWarning("[CardDetailsPopupUI] synergyText is unassigned in Inspector.", this);
        if (currentLevelText == null) Debug.LogWarning("[CardDetailsPopupUI] currentLevelText is unassigned in Inspector.", this);
        if (nextLevelText == null) Debug.LogWarning("[CardDetailsPopupUI] nextLevelText is unassigned in Inspector.", this);
        if (progressFillImage == null && levelSlider == null) Debug.LogWarning("[CardDetailsPopupUI] Both progressFillImage and levelSlider are unassigned in Inspector.", this);
        if (copiesProgressText == null) Debug.LogWarning("[CardDetailsPopupUI] copiesProgressText is unassigned in Inspector.", this);
        if (tokenCostText == null) Debug.LogWarning("[CardDetailsPopupUI] tokenCostText is unassigned in Inspector.", this);
        if (goldCostText == null) Debug.LogWarning("[CardDetailsPopupUI] goldCostText is unassigned in Inspector.", this);
        if (upgradeButton == null) Debug.LogWarning("[CardDetailsPopupUI] upgradeButton is unassigned in Inspector.", this);
        if (closeButton == null) Debug.LogWarning("[CardDetailsPopupUI] closeButton is unassigned in Inspector.", this);
    }

    private void TryAutoBindMissingReferences()
    {
        if (dimBackground == null) dimBackground = FindChildComponent<Image>("DimBackground");
        if (popupFrame == null) popupFrame = FindChildComponent<RectTransform>("PopupFrame");
        if (closeButton == null) closeButton = FindChildComponent<Button>("CloseButton");
        if (upgradeButton == null) upgradeButton = FindChildComponent<Button>("UpgradeButton");
        if (cardIcon == null) cardIcon = FindChildComponent<Image>("CardPreview");
        if (cardNameText == null) cardNameText = FindChildComponent<TMP_Text>("CardNameText");
        if (rarityBannerImage == null) rarityBannerImage = FindChildComponent<Image>("RarityBanner");
        if (rarityText == null && rarityBannerImage != null) rarityText = rarityBannerImage.GetComponentInChildren<TMP_Text>(true);
        if (cardDescriptionText == null) cardDescriptionText = FindChildComponent<TMP_Text>("DescriptionText");

        Transform attackBar = FindChildTransform("AttackBar");
        if (attackRoot == null && attackBar != null) attackRoot = attackBar.gameObject;
        if (attackText == null && attackBar != null) attackText = attackBar.GetComponentInChildren<TMP_Text>(true);

        Transform hpBar = FindChildTransform("HpBar");
        if (hpRoot == null && hpBar != null) hpRoot = hpBar.gameObject;
        if (hpText == null && hpBar != null) hpText = hpBar.GetComponentInChildren<TMP_Text>(true);

        Transform synergyBar = FindChildTransform("SynergyBar");
        if (synergyRoot == null && synergyBar != null) synergyRoot = synergyBar.gameObject;
        if (synergyText == null && synergyBar != null) synergyText = synergyBar.GetComponentInChildren<TMP_Text>(true);

        if (currentLevelText == null) currentLevelText = FindChildComponent<TMP_Text>("CurrentLevelText");
        if (nextLevelText == null) nextLevelText = FindChildComponent<TMP_Text>("NextLevelText");

        Transform progressBar = FindChildTransform("LevelProgressBar");
        if (progressBar != null)
        {
            if (progressFillImage == null) progressFillImage = progressBar.GetComponent<Image>();
            if (levelSlider == null) levelSlider = progressBar.GetComponent<Slider>();
            if (copiesProgressText == null) copiesProgressText = progressBar.GetComponentInChildren<TMP_Text>(true);
        }

        Transform tokenCostRoot = FindChildTransform("ResourceCost_1");
        if (tokenCostRoot != null)
        {
            if (tokenCostIcon == null) tokenCostIcon = tokenCostRoot.GetComponent<Image>();
            if (tokenCostText == null) tokenCostText = tokenCostRoot.GetComponentInChildren<TMP_Text>(true);
        }

        Transform goldCostRoot = FindChildTransform("ResourceCost_2");
        if (goldCostRoot != null)
        {
            if (goldCostIcon == null) goldCostIcon = goldCostRoot.GetComponent<Image>();
            if (goldCostText == null) goldCostText = goldCostRoot.GetComponentInChildren<TMP_Text>(true);
        }

        if (popupFrame != null && popupFrame.GetComponent<CanvasGroup>() == null)
            popupFrame.gameObject.AddComponent<CanvasGroup>();
    }

    private Transform FindChildTransform(string objectName)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != null && children[i] != transform && children[i].name == objectName)
            {
                return children[i];
            }
        }
        return null;
    }

    private T FindChildComponent<T>(string objectName) where T : Component
    {
        Transform target = FindChildTransform(objectName);
        return target != null ? target.GetComponent<T>() : null;
    }

    private void BindButtons()
    {
        if (closeButton != null)
        {
            if (closeButton.GetComponent<UIButtonTweenFeedback>() == null)
                closeButton.gameObject.AddComponent<UIButtonTweenFeedback>();
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Hide);
            closeButton.interactable = true;
        }

        if (upgradeButton != null)
        {
            if (upgradeButton.GetComponent<UIButtonTweenFeedback>() == null)
                upgradeButton.gameObject.AddComponent<UIButtonTweenFeedback>();
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(OnUpgradeClicked);
        }
    }

    public void Show(CardData cardData, Action onUpgrade = null)
    {
        if (cardData == null)
        {
            Debug.LogWarning("[CardDetailsPopupUI] Show called with null CardData.", this);
            return;
        }

        EnsureInjected();
        TryAutoBindMissingReferences();
        BindButtons();

        hasBeenShown = true;
        isClosing = false;
        currentCard = cardData;
        onUpgradeCallback = onUpgrade;

        string cardId = CardInventoryService.GetValidCardId(cardData);
        currentState = inventoryService?.GetCardState(cardId);
        if (currentState == null && inventoryService != null)
        {
            inventoryService.RefreshInventory();
            currentState = inventoryService.GetCardState(cardId);
        }

        SetupOverview(cardData);
        SetupStats(cardData);
        SetupUpgradeProgress();

        gameObject.SetActive(true);
        SetRaycastBlocking(true);
        PlayOpenAnimation();
    }

    public void Hide()
    {
        if (!gameObject.activeSelf || isClosing) return;
        isClosing = true;

        SetRaycastBlocking(false);

        activeSequence?.Kill();
        activeSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (dimBackground != null)
        {
            activeSequence.Join(dimBackground.DOFade(0f, closeDuration).SetEase(Ease.InQuad));
        }

        if (popupFrame != null)
        {
            activeSequence.Join(popupFrame.DOScale(0.8f, closeDuration).SetEase(Ease.InBack));
            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
            {
                activeSequence.Join(frameGroup.DOFade(0f, closeDuration));
            }
        }

        activeSequence.OnComplete(() =>
        {
            isClosing = false;
            gameObject.SetActive(false);
        });
    }

    public void HideImmediate()
    {
        activeSequence?.Kill();
        activeSequence = null;
        isClosing = false;

        if (dimBackground != null)
        {
            dimBackground.DOKill();
            Color c = dimBackground.color;
            c.a = dimTargetAlpha;
            dimBackground.color = c;
        }

        if (popupFrame != null)
        {
            popupFrame.DOKill();
            popupFrame.localScale = Vector3.one;
            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
            {
                frameGroup.alpha = 1f;
            }
        }

        SetRaycastBlocking(false);
        gameObject.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || isClosing) return;

        if (popupFrame == null || !RectTransformUtility.RectangleContainsScreenPoint(popupFrame, eventData.position, eventData.pressEventCamera))
        {
            Hide();
        }
    }

    private void SetRaycastBlocking(bool active)
    {
        if (dimBackground != null)
        {
            dimBackground.raycastTarget = active;
        }

        if (popupFrame != null && popupFrame.TryGetComponent(out Image frameImage))
        {
            frameImage.raycastTarget = active;
        }

        if (TryGetComponent(out CanvasGroup rootGroup))
        {
            rootGroup.interactable = active;
            rootGroup.blocksRaycasts = active;
        }

        if (popupFrame != null && popupFrame.TryGetComponent(out CanvasGroup frameGroup))
        {
            frameGroup.interactable = active;
            frameGroup.blocksRaycasts = active;
        }
    }

    private void PlayOpenAnimation()
    {
        activeSequence?.Kill();
        activeSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (dimBackground != null)
        {
            dimBackground.DOKill();
            Color c = dimBackground.color;
            c.a = 0f;
            dimBackground.color = c;
            activeSequence.Join(dimBackground.DOFade(dimTargetAlpha, openDuration * 0.85f).SetEase(Ease.OutQuad));
        }

        if (popupFrame != null)
        {
            popupFrame.DOKill();
            popupFrame.localScale = Vector3.one * 0.75f;
            activeSequence.Join(popupFrame.DOScale(Vector3.one, openDuration).SetEase(Ease.OutBack));

            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
            {
                frameGroup.alpha = 0f;
                activeSequence.Join(frameGroup.DOFade(1f, openDuration * 0.7f));
            }
        }
    }

    private void SetupOverview(CardData cardData)
    {
        string displayName = string.IsNullOrWhiteSpace(cardData.CardName) ? cardData.name : cardData.CardName;

        if (cardNameText != null)
            cardNameText.text = displayName;

        if (cardDescriptionText != null)
            cardDescriptionText.text = BuildCardDescription(cardData, displayName);

        if (cardIcon != null)
        {
            cardIcon.sprite = cardData.Icon;
            cardIcon.enabled = cardData.Icon != null;
            cardIcon.color = currentState != null ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
        }

        if (rarityText != null)
            rarityText.text = cardData.Rarity.ToString().ToUpperInvariant();

        if (rarityBannerImage != null)
            rarityBannerImage.gameObject.SetActive(true);
    }

    private static string BuildCardDescription(CardData cardData, string displayName)
    {
        if (!string.IsNullOrWhiteSpace(cardData.Description))
            return cardData.Description;

        if (cardData is CharacterCardData character)
        {
            if (character.Abilities != null && character.Abilities.Count > 0 && character.Abilities[0] != null)
            {
                AbilityData primaryAbility = character.Abilities[0];
                if (!string.IsNullOrWhiteSpace(primaryAbility.Description))
                    return primaryAbility.Description;

                string elementName = character.Element != null ? character.Element.elementName : "Neutral";
                string abilityName = string.IsNullOrWhiteSpace(primaryAbility.AbilityName) ? primaryAbility.name : primaryAbility.AbilityName;
                return $"{elementName} unit with {abilityName} (Cost: {cardData.Cost.Total}).";
            }

            return character.Element != null
                ? $"{character.Element.elementName} character card (Cost: {cardData.Cost.Total})."
                : $"{displayName} character card (Cost: {cardData.Cost.Total}).";
        }

        if (cardData is ActionCardData actionCard)
        {
            int effectsCount = actionCard.Effects != null ? actionCard.Effects.Count : 0;
            return $"Action card targeting {actionCard.TargetType} with {effectsCount} effect(s) (Cost: {cardData.Cost.Total}).";
        }

        if (cardData is PassiveCardData passiveCard)
        {
            int effectsCount = passiveCard.Effects != null ? passiveCard.Effects.Count : 0;
            return $"Passive card lasting {passiveCard.DurationRounds} round(s) with {effectsCount} effect(s).";
        }

        return $"{displayName} (Cost: {cardData.Cost.Total}).";
    }

    private void SetupStats(CardData cardData)
    {
        int level = currentState != null ? Mathf.Max(1, currentState.Level) : 1;

        if (cardData is CharacterCardData character)
        {
            if (hpRoot != null) hpRoot.SetActive(true);
            if (hpText != null)
            {
                int scaledHp = character.MaxHp + (level - 1) * 10;
                hpText.text = scaledHp.ToString();
            }

            if (attackRoot != null) attackRoot.SetActive(true);
            if (attackText != null)
                attackText.text = FormatDamage(character.GetAttackDamageAtLevel(level));

            if (synergyRoot != null) synergyRoot.SetActive(character.Element != null);
            if (synergyText != null)
                synergyText.text = character.Element != null ? character.Element.elementName : "None";
        }
        else if (cardData is ActionCardData actionCard)
        {
            if (hpRoot != null) hpRoot.SetActive(false);

            SetAttackStat(actionCard.HasDamageEffect, actionCard.GetDamageAtLevel(level));

            if (synergyRoot != null) synergyRoot.SetActive(true);
            if (synergyText != null)
            {
                synergyText.text = actionCard.Cost.element != null
                    ? actionCard.Cost.element.elementName
                    : actionCard.TargetType.ToString();
            }
        }
        else if (cardData is PassiveCardData passiveCard)
        {
            if (hpRoot != null) hpRoot.SetActive(false);
            SetAttackStat(false, 0f);

            if (synergyRoot != null) synergyRoot.SetActive(true);
            if (synergyText != null) synergyText.text = $"{passiveCard.DurationRounds} Rounds";
        }
        else
        {
            if (hpRoot != null) hpRoot.SetActive(false);
            SetAttackStat(false, 0f);
            if (synergyRoot != null) synergyRoot.SetActive(false);
        }
    }

    private void SetAttackStat(bool hasDamageEffect, float damage)
    {
        if (attackRoot != null)
            attackRoot.SetActive(hasDamageEffect);

        if (attackText != null)
            attackText.text = hasDamageEffect ? FormatDamage(damage) : string.Empty;
    }

    private static string FormatDamage(float damage)
    {
        return Mathf.Max(0f, damage).ToString("0.##");
    }

    private void SetupUpgradeProgress()
    {
        bool isUnlocked = currentState != null;
        int level = isUnlocked ? Mathf.Max(1, currentState.Level) : 1;
        int currentTokens = isUnlocked ? currentState.Copies : 0;
        int currentGold = GetAvailableGold();

        int requiredTokens = GetRequiredTokens(currentCard, level);
        int requiredGold = GetRequiredGold(currentCard, level);

        if (currentLevelText != null) currentLevelText.text = $"LV. {level}";
        if (nextLevelText != null) nextLevelText.text = $"LV. {level + 1}";

        float progress = requiredTokens > 0 ? Mathf.Clamp01((float)currentTokens / requiredTokens) : 0f;
        if (progressFillImage != null) progressFillImage.fillAmount = progress;
        if (levelSlider != null) levelSlider.value = progress;
        if (copiesProgressText != null) copiesProgressText.text = $"{currentTokens}/{requiredTokens}";

        ElementData tokenElement = GetCardTokenElement(currentCard);
        if (tokenCostIcon != null && tokenElement != null && tokenElement.elementIcon != null)
        {
            tokenCostIcon.sprite = tokenElement.elementIcon;
        }

        bool hasEnoughTokens = isUnlocked && currentTokens >= requiredTokens;
        bool hasEnoughGold = isUnlocked && currentGold >= requiredGold;

        if (tokenCostText != null)
        {
            tokenCostText.text = requiredTokens.ToString();
            tokenCostText.color = hasEnoughTokens ? affordableTextColor : insufficientTextColor;
        }

        if (goldCostText != null)
        {
            goldCostText.text = requiredGold.ToString();
            goldCostText.color = hasEnoughGold ? affordableTextColor : insufficientTextColor;
        }

        if (upgradeButton != null)
        {
            upgradeButton.interactable = hasEnoughTokens && hasEnoughGold;
        }
    }

    private int GetAvailableGold()
    {
        if (playerDataService != null && playerDataService.Coins > 0)
            return playerDataService.Coins;

        return inventoryService?.SaveDataRef?.Gold ?? 0;
    }

    private void OnUpgradeClicked()
    {
        if (currentState == null || currentCard == null || inventoryService?.SaveDataRef == null) return;

        int level = Mathf.Max(1, currentState.Level);
        int requiredTokens = GetRequiredTokens(currentCard, level);
        int requiredGold = GetRequiredGold(currentCard, level);
        int availableGold = GetAvailableGold();

        if (currentState.Copies < requiredTokens || availableGold < requiredGold)
            return;

        currentState.Copies -= requiredTokens;
        if (playerDataService != null && playerDataService.Coins >= requiredGold)
        {
            playerDataService.AddCoins(-requiredGold);
        }
        else
        {
            inventoryService.SaveDataRef.Gold = Mathf.Max(0, inventoryService.SaveDataRef.Gold - requiredGold);
        }

        currentState.Level = level + 1;

        inventoryService.NotifyInventoryChanged();

        SetupStats(currentCard);
        SetupUpgradeProgress();

        if (popupFrame != null)
        {
            popupFrame.DOKill(true);
            popupFrame.DOPunchScale(Vector3.one * 0.04f, 0.25f, 6, 0.5f).SetUpdate(true);
        }

        onUpgradeCallback?.Invoke();
    }

    private static int GetRequiredTokens(CardData cardData, int level)
    {
        if (cardData != null && cardData.Cost.elementAmount > 0)
            return cardData.Cost.elementAmount * level;

        return level * 5;
    }

    private static int GetRequiredGold(CardData cardData, int level)
    {
        if (cardData != null && cardData.Cost.genericAmount > 0)
            return cardData.Cost.genericAmount * level;

        return level * 100;
    }

    private static ElementData GetCardTokenElement(CardData cardData)
    {
        if (cardData != null && cardData.Cost.element != null)
            return cardData.Cost.element;

        if (cardData is CharacterCardData character)
            return character.Element;

        return null;
    }
}
