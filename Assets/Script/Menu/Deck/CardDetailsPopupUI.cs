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

    [Header("Upgrade Cost (Element Resource & Coins)")]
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

    private void OnEnable()
    {
        if (playerDataService != null)
            playerDataService.DataChanged += HandlePlayerDataChanged;
    }

    private void OnDisable()
    {
        if (playerDataService != null)
            playerDataService.DataChanged -= HandlePlayerDataChanged;
    }

    private void HandlePlayerDataChanged()
    {
        if (gameObject.activeInHierarchy && currentCard != null)
        {
            SetupOverview(currentCard);
            SetupStats(currentCard);
            SetupUpgradeProgress();
        }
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
        FitTextBlock();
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

    private float nameMaxFontSize;

    [Header("Text block (name + rarity + description)")]
    [SerializeField] private float maxTextBlockLift = 60f;
    private bool textBlockCaptured;
    private RectTransform rarityRect;
    private Vector2 nameBasePosition;
    private Vector2 rarityBasePosition;
    private Vector2 descriptionBasePosition;
    private Vector2 descriptionBaseSize;

    private void FitTextBlock()
    {
        if (cardDescriptionText == null) return;

        RectTransform nameRect = cardNameText != null ? cardNameText.rectTransform : null;
        RectTransform descriptionRect = cardDescriptionText.rectTransform;
        if (!textBlockCaptured)
        {
            rarityRect = rarityBannerImage != null ? rarityBannerImage.rectTransform : null;
            if (nameRect != null) nameBasePosition = nameRect.anchoredPosition;
            if (rarityRect != null) rarityBasePosition = rarityRect.anchoredPosition;
            descriptionBasePosition = descriptionRect.anchoredPosition;
            descriptionBaseSize = descriptionRect.sizeDelta;
            textBlockCaptured = true;
        }

        float lift = 0f;
        const float liftStep = 10f;
        while (true)
        {
            if (nameRect != null) nameRect.anchoredPosition = nameBasePosition + new Vector2(0f, lift);
            if (rarityRect != null) rarityRect.anchoredPosition = rarityBasePosition + new Vector2(0f, lift);
            descriptionRect.anchoredPosition = descriptionBasePosition + new Vector2(0f, lift);
            descriptionRect.sizeDelta = descriptionBaseSize + new Vector2(0f, lift);

            Canvas.ForceUpdateCanvases();
            cardDescriptionText.ForceMeshUpdate();
            bool fits = cardDescriptionText.textBounds.size.y <= descriptionRect.rect.height + 1f;
            if (fits || lift >= maxTextBlockLift || !cardDescriptionText.gameObject.activeInHierarchy) break;
            lift = Mathf.Min(maxTextBlockLift, lift + liftStep);
        }
    }
    [SerializeField] private float descriptionMinFontSize = 18f;
    [SerializeField] private float descriptionMaxFontSize = 30f;

    private void SetupOverview(CardData cardData)
    {
        string displayName = string.IsNullOrWhiteSpace(cardData.CardName) ? cardData.name : cardData.CardName;

        if (cardNameText != null)
        {
            if (nameMaxFontSize <= 0f) nameMaxFontSize = cardNameText.fontSize;
            cardNameText.enableWordWrapping = false;
            cardNameText.enableAutoSizing = true;
            cardNameText.fontSizeMax = nameMaxFontSize;
            cardNameText.fontSizeMin = Mathf.Min(18f, nameMaxFontSize);
            cardNameText.text = displayName;
        }

        if (cardDescriptionText != null)
        {
            int level = currentState != null ? Mathf.Max(1, currentState.Level) : 1;
            cardDescriptionText.enableWordWrapping = true;
            cardDescriptionText.enableAutoSizing = true;
            cardDescriptionText.fontSizeMin = descriptionMinFontSize;
            cardDescriptionText.fontSizeMax = descriptionMaxFontSize;
            cardDescriptionText.text = BuildCardDescription(cardData, displayName, level);
        }

        FitTextBlock();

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

    private static string BuildCardDescription(CardData cardData, string displayName, int level)
    {
        if (cardData is CharacterCardData character)
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder();

            string characterDescription = CompactText(character.Description, 105);
            if (!string.IsNullOrWhiteSpace(characterDescription))
                builder.Append(characterDescription);

            AbilityData ability = character.Ability;
            if (ability != null)
            {
                if (builder.Length > 0)
                    builder.Append("\n\n");

                builder.Append("<b>")
                    .Append(ability.AbilityName.ToUpperInvariant())
                    .Append("</b>");

                string abilityDescription = CompactText(ability.Description, 140);
                if (string.IsNullOrWhiteSpace(abilityDescription))
                    abilityDescription = CompactEffectSummary(ability, level);

                if (!string.IsNullOrWhiteSpace(abilityDescription))
                    builder.Append("\n").Append(abilityDescription);
            }

            if (builder.Length == 0)
                builder.Append(displayName).Append(" character card.");

            return builder.ToString();
        }

        if (cardData is ActionCardData actionCard)
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder();

            if (!string.IsNullOrWhiteSpace(cardData.Description))
                builder.Append(cardData.Description.Trim());
            else
                builder.Append(actionCard.GetEffectSummaryAtLevel(level));

            if (builder.Length == 0)
                builder.Append("Action card has no configured effects.");

            return builder.ToString();
        }

        if (!string.IsNullOrWhiteSpace(cardData.Description))
            return cardData.Description;

        if (cardData is PassiveCardData passiveCard)
        {
            int effectsCount = passiveCard.Effects != null ? passiveCard.Effects.Count : 0;
            return $"Passive card lasting {passiveCard.DurationRounds} round(s) with {effectsCount} effect(s).";
        }

        return $"{displayName} (Cost: {cardData.Cost.Total}).";
    }

    private static string GetActionTargetDescription(CardTargetType targetType)
    {
        switch (targetType)
        {
            case CardTargetType.SingleAlly: return "One ally";
            case CardTargetType.AllAllies: return "All allies";
            case CardTargetType.SingleEnemy: return "One enemy";
            case CardTargetType.AllEnemies: return "All enemies";
            case CardTargetType.NoTarget: return "No target";
            case CardTargetType.Self: return "Your active character";
            case CardTargetType.ActiveAlly: return "Your active character";
            default: return targetType.ToString();
        }
    }

    private static string CompactEffectSummary(AbilityData ability, int level)
    {
        if (ability == null || ability.Effects == null || ability.Effects.Count == 0)
            return string.Empty;

        System.Text.StringBuilder builder = new System.Text.StringBuilder();

        for (int i = 0; i < ability.Effects.Count; i++)
        {
            CardEffectData effect = ability.Effects[i];
            if (effect == null)
                continue;

            string summary = effect.GetDescriptionAtLevel(level);
            if (string.IsNullOrWhiteSpace(summary))
                continue;

            if (builder.Length > 0)
                builder.Append("  •  ");

            builder.Append(summary.Trim());
        }

        return builder.ToString();
    }

    private static string CompactText(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string compact = System.Text.RegularExpressions.Regex.Replace(value.Trim(), @"\s+", " ");

        if (compact.Length <= maxLength)
            return compact;

        int cutIndex = compact.LastIndexOf(' ', maxLength - 1);
        if (cutIndex < maxLength / 2)
            cutIndex = maxLength - 1;

        return compact.Substring(0, cutIndex).TrimEnd(',', ';', ':', ' ') + "…";
    }

    private void SetupStats(CardData cardData)
    {
        int level = currentState != null ? Mathf.Max(1, currentState.Level) : 1;

        if (cardData is CharacterCardData character)
        {
            if (hpRoot != null) hpRoot.SetActive(true);
            if (hpText != null)
            {
                int scaledHp = character.GetMaxHpAtLevel(level);
                hpText.text = scaledHp.ToString();
            }

            if (attackRoot != null) attackRoot.SetActive(true);
            if (attackText != null)
                attackText.text = FormatCharacterDamage(character.Ability, level);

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
        StackStatBars();
    }

    private float statBarsTopY = float.NaN;
    private float statBarsStep;

    private void StackStatBars()
    {
        RectTransform[] bars =
        {
            attackRoot != null ? attackRoot.transform as RectTransform : null,
            hpRoot != null ? hpRoot.transform as RectTransform : null,
            synergyRoot != null ? synergyRoot.transform as RectTransform : null
        };

        if (float.IsNaN(statBarsTopY))
        {
            if (bars[0] == null || bars[1] == null) return;
            statBarsTopY = bars[0].anchoredPosition.y;
            statBarsStep = bars[1].anchoredPosition.y - bars[0].anchoredPosition.y;
        }

        int index = 0;
        for (int i = 0; i < bars.Length; i++)
        {
            if (bars[i] == null || !bars[i].gameObject.activeSelf) continue;
            Vector2 position = bars[i].anchoredPosition;
            position.y = statBarsTopY + statBarsStep * index;
            bars[i].anchoredPosition = position;
            index++;
        }
    }

    private void SetAttackStat(bool hasDamageEffect, float damage)
    {
        if (attackRoot != null)
            attackRoot.SetActive(hasDamageEffect);

        if (attackText != null)
            attackText.text = hasDamageEffect ? FormatDamage(damage) : string.Empty;
    }

    private static string FormatCharacterDamage(AbilityData ability, int level)
    {
        if (ability == null || ability.Effects == null) return "0";

        float immediate = 0f;
        float later = 0f;
        for (int i = 0; i < ability.Effects.Count; i++)
        {
            CardEffectData effect = ability.Effects[i];
            if (effect is DamageOverTimeEffect dot)
            {
                float perRound = dot.ScalePower(dot.DamagePerRound, level);
                immediate += perRound;
                later += perRound * Mathf.Max(0, dot.DurationRounds - 1);
            }
            else if (effect != null && effect.IsDamageEffect)
            {
                immediate += effect.GetDamageAmountAtLevel(level);
            }
        }

        return later > 0f ? FormatDamage(immediate) + "+" + FormatDamage(later) : FormatDamage(immediate);
    }

    private static string FormatDamage(float damage)
    {
        return Mathf.Max(0f, damage).ToString("0.##");
    }

    private void SetupUpgradeProgress()
    {
        bool isUnlocked = currentState != null;
        int level = isUnlocked ? Mathf.Max(1, currentState.Level) : 1;
        ElementData tokenElement = GetCardTokenElement(currentCard);
        int currentTokens = tokenElement != null && playerDataService != null
            ? playerDataService.GetElementResource(tokenElement)
            : 0;
        int currentCoins = playerDataService != null ? playerDataService.Coins : 0;

        int requiredTokens = GetRequiredTokens(currentCard, level);
        int requiredCoins = GetRequiredCoins(currentCard, level);

        if (currentLevelText != null) currentLevelText.text = $"LV. {level}";
        if (nextLevelText != null) nextLevelText.text = $"LV. {level + 1}";

        float progress = requiredTokens > 0
            ? Mathf.Clamp01((float)currentTokens / requiredTokens)
            : (isUnlocked ? 1f : 0f);

        if (progressFillImage != null) progressFillImage.fillAmount = progress;
        if (levelSlider != null) levelSlider.value = progress;
        if (copiesProgressText != null) copiesProgressText.text = $"{currentTokens}/{requiredTokens}";

        if (tokenCostIcon != null)
        {
            tokenCostIcon.sprite = tokenElement != null ? tokenElement.elementIcon : null;
            tokenCostIcon.enabled = tokenElement != null && tokenElement.elementIcon != null;
        }

        bool hasEnoughTokens = requiredTokens == 0 || (isUnlocked && currentTokens >= requiredTokens);
        bool hasEnoughCoins = isUnlocked && currentCoins >= requiredCoins;

        if (tokenCostText != null)
        {
            tokenCostText.text = requiredTokens.ToString();
            tokenCostText.color = hasEnoughTokens ? affordableTextColor : insufficientTextColor;
        }

        if (goldCostText != null)
        {
            goldCostText.text = requiredCoins.ToString();
            goldCostText.color = hasEnoughCoins ? affordableTextColor : insufficientTextColor;
        }

        if (upgradeButton != null)
            upgradeButton.interactable = isUnlocked && hasEnoughTokens && hasEnoughCoins;
    }

    private void OnUpgradeClicked()
    {
        if (currentState == null || currentCard == null || inventoryService?.SaveDataRef == null || playerDataService == null)
            return;

        int level = Mathf.Max(1, currentState.Level);
        ElementData tokenElement = GetCardTokenElement(currentCard);
        int requiredTokens = GetRequiredTokens(currentCard, level);
        int requiredCoins = GetRequiredCoins(currentCard, level);

        if (!playerDataService.TrySpendUpgradeResources(tokenElement, requiredTokens, requiredCoins))
        {
            Debug.LogWarning($"[CardDetailsPopupUI] Upgrade failed for {currentCard.CardName}. Required tokens: {requiredTokens}, available: {(tokenElement != null ? playerDataService.GetElementResource(tokenElement) : 0)}, required coins: {requiredCoins}, available coins: {playerDataService.Coins}.", this);
            SetupUpgradeProgress();
            return;
        }

        currentState.Level = level + 1;
        inventoryService.NotifyInventoryChanged();

        SetupOverview(currentCard);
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
        if (GetCardTokenElement(cardData) == null) return 0;

        int baseAmount = cardData != null && cardData.Cost.elementAmount > 0
            ? cardData.Cost.elementAmount
            : 1;

        return Mathf.Max(1, baseAmount) * Mathf.Max(1, level);
    }

    private static int GetRequiredCoins(CardData cardData, int level)
    {
        if (cardData != null && cardData.Cost.genericAmount > 0)
            return cardData.Cost.genericAmount * Mathf.Max(1, level);

        return Mathf.Max(1, level) * 100;
    }

    private static ElementData GetCardTokenElement(CardData cardData)
    {
        if (cardData is CharacterCardData character)
            return character.Element;

        return cardData != null ? cardData.Cost.element : null;
    }
}
