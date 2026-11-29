using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class DeckBuilderUI : MonoBehaviour
{
    [Header("Top Navigation Tabs")]
    [SerializeField] private Button deckTabButton;
    [SerializeField] private Button resourcesTabButton;
    [SerializeField] private GameObject deckPanel;
    [SerializeField] private GameObject resourcesPanel;

    [Header("Top Deck UI")]
    [SerializeField] private TMP_Text deckNameText;
    [SerializeField] private List<Button> deckSelectButtons;
    [SerializeField] private Sprite activeDeckButtonSprite;
    [SerializeField] private Sprite inactiveDeckButtonSprite;
    [SerializeField] private Button leftDeckArrowButton;
    [SerializeField] private Button rightDeckArrowButton;
    [SerializeField] private List<DeckSlotUI> characterDeckSlots;
    [SerializeField] private List<DeckSlotUI> supportDeckSlots;

    [Header("Collection Grids (Owned vs Locked)")]
    [SerializeField] private Transform ownedCardsContentParent;
    [SerializeField] private Transform lockedCardsContentParent;
    [SerializeField] private TMP_Dropdown collectionSortDropdown;
    [SerializeField] private CardUIItem cardPrefab;

    [Header("Popups")]
    [SerializeField] private CardDetailsPopupUI detailsPopup;
    [SerializeField] private CardActionPopupUI actionPopup;

    private CardCatalog catalog;
    private CardInventoryService inventoryService;
    private DeckBuildingService deckBuildingService;
    private IPlayerDataService playerDataService;
    private DiContainer container;
    private bool hasInitialized;
    private bool hasValidatedReferences;
    private CollectionSortMode currentSortMode = CollectionSortMode.LevelHighToLow;
    private Action activeSelectionReset;

    private enum CollectionSortMode
    {
        LevelHighToLow,
        CostLowToHigh,
        RarityHighToLow,
        TypeAndName
    }

    [Inject]
    public void Construct(
        CardCatalog catalog,
        CardInventoryService inventoryService,
        DeckBuildingService deckBuildingService,
        IPlayerDataService playerDataService,
        DiContainer container)
    {
        this.catalog = catalog;
        this.inventoryService = inventoryService;
        this.deckBuildingService = deckBuildingService;
        this.playerDataService = playerDataService;
        this.container = container;
    }

    private void Awake()
    {
        EnsureInjected();
        TryResolveMissingPopups();
        ResolveMissingNavigationControls();
        ResolveMissingSortDropdown();
        ValidateInspectorReferences();
    }

    private void OnEnable()
    {
        if (deckBuildingService != null)
            deckBuildingService.OnDeckChanged += RefreshUI;

        if (playerDataService != null)
            playerDataService.DataChanged += OnPlayerDataChanged;

        if (inventoryService != null)
            inventoryService.OnInventoryChanged += RefreshUI;

        if (hasInitialized)
        {
            RefreshInventoryAndUI();
        }
    }

    private void OnDisable()
    {
        CloseActionPopup(true);

        if (deckBuildingService != null)
            deckBuildingService.OnDeckChanged -= RefreshUI;

        if (playerDataService != null)
            playerDataService.DataChanged -= OnPlayerDataChanged;

        if (inventoryService != null)
            inventoryService.OnInventoryChanged -= RefreshUI;
    }

    private void Start()
    {
        SetupTabs();
        SetupDeckButtons();
        SetupDeckArrowButtons();
        SetupCollectionSortDropdown();
        RefreshInventoryAndUI();
        hasInitialized = true;
    }

    private void EnsureInjected()
    {
        if (catalog == null || inventoryService == null || deckBuildingService == null || playerDataService == null || container == null)
        {
            SceneContext sceneContext = FindObjectOfType<SceneContext>();
            if (sceneContext != null && sceneContext.Container != null)
            {
                sceneContext.Container.Inject(this);
            }

            if ((inventoryService == null || deckBuildingService == null || playerDataService == null) && ProjectContext.HasInstance)
            {
                ProjectContext.Instance.Container.Inject(this);
            }
        }

        if (catalog == null || catalog.AllCards == null || catalog.AllCards.Count == 0)
        {
            catalog = CardCatalog.ResolveOrFallback(catalog, nameof(DeckBuilderUI));
        }
    }

    private void ValidateInspectorReferences()
    {
        if (hasValidatedReferences) return;
        hasValidatedReferences = true;

        if (deckNameText == null) Debug.LogWarning("[DeckBuilderUI] deckNameText is unassigned in Inspector.", this);
        if (deckSelectButtons == null || deckSelectButtons.Count == 0) Debug.LogWarning("[DeckBuilderUI] deckSelectButtons is empty in Inspector.", this);
        if (characterDeckSlots == null || characterDeckSlots.Count == 0) Debug.LogWarning("[DeckBuilderUI] characterDeckSlots is empty in Inspector.", this);
        if (supportDeckSlots == null || supportDeckSlots.Count == 0) Debug.LogWarning("[DeckBuilderUI] supportDeckSlots is empty in Inspector.", this);
        if (ownedCardsContentParent == null) Debug.LogWarning("[DeckBuilderUI] ownedCardsContentParent is unassigned in Inspector.", this);
        if (lockedCardsContentParent == null) Debug.LogWarning("[DeckBuilderUI] lockedCardsContentParent is unassigned in Inspector.", this);
        if (cardPrefab == null) Debug.LogWarning("[DeckBuilderUI] cardPrefab is unassigned in Inspector.", this);
        if (detailsPopup == null) Debug.LogWarning("[DeckBuilderUI] detailsPopup is unassigned in Inspector.", this);
        if (actionPopup == null) Debug.LogWarning("[DeckBuilderUI] actionPopup is unassigned in Inspector.", this);
        if (collectionSortDropdown == null) Debug.LogWarning("[DeckBuilderUI] collectionSortDropdown could not be resolved.", this);
    }

    private void TryResolveMissingPopups()
    {
        if (detailsPopup == null)
        {
            detailsPopup = GetComponentInChildren<CardDetailsPopupUI>(true);
            if (detailsPopup == null)
            {
                detailsPopup = FindObjectOfType<CardDetailsPopupUI>(true);
            }

            if (detailsPopup == null)
            {
                Transform infoWindow = FindDescendant("CardInfoPopupWindow");
                if (infoWindow != null)
                {
                    detailsPopup = infoWindow.GetComponent<CardDetailsPopupUI>();
                    if (detailsPopup == null)
                    {
                        Debug.LogWarning("[DeckBuilderUI] CardInfoPopupWindow is missing CardDetailsPopupUI component. Attaching fallback component.", this);
                        detailsPopup = infoWindow.gameObject.AddComponent<CardDetailsPopupUI>();
                        container?.Inject(detailsPopup);
                    }
                }
            }
        }

        if (actionPopup == null)
        {
            actionPopup = GetComponentInChildren<CardActionPopupUI>(true);
            if (actionPopup == null)
            {
                actionPopup = FindObjectOfType<CardActionPopupUI>(true);
            }
        }
    }

    private Transform FindDescendant(string targetName)
    {
        Transform[] transforms = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name == targetName)
            {
                return transforms[i];
            }
        }
        return null;
    }

    private void OnPlayerDataChanged()
    {
        if (!gameObject.activeInHierarchy) return;
        RefreshInventoryAndUI();
    }

    private void RefreshInventoryAndUI()
    {
        EnsureInjected();
        inventoryService?.RefreshInventory();
        RefreshUI();
    }

    private void SetupTabs()
    {
        if (deckTabButton != null)
        {
            EnsureButtonFeedback(deckTabButton);
            deckTabButton.onClick.RemoveAllListeners();
            deckTabButton.onClick.AddListener(() =>
            {
                AnimateButtonPress(deckTabButton);
                SwitchTab(true);
            });
        }

        if (resourcesTabButton != null)
        {
            EnsureButtonFeedback(resourcesTabButton);
            resourcesTabButton.onClick.RemoveAllListeners();
            resourcesTabButton.onClick.AddListener(() =>
            {
                AnimateButtonPress(resourcesTabButton);
                SwitchTab(false);
            });
        }

        SwitchTab(true);
    }

    private void SwitchTab(bool showDeck)
    {
        CloseActionPopup();
        detailsPopup?.Hide();

        if (deckPanel != null) deckPanel.SetActive(showDeck);
        if (resourcesPanel != null) resourcesPanel.SetActive(!showDeck);

        if (showDeck && hasInitialized)
        {
            RefreshUI();
        }
    }

    private void SetupDeckButtons()
    {
        if (deckSelectButtons == null) return;

        for (int i = 0; i < deckSelectButtons.Count; i++)
        {
            int index = i;
            if (deckSelectButtons[i] != null)
            {
                EnsureButtonFeedback(deckSelectButtons[i]);
                deckSelectButtons[i].onClick.RemoveAllListeners();
                deckSelectButtons[i].onClick.AddListener(() => OnDeckButtonClicked(index));
            }
        }
    }

    private void ResolveMissingNavigationControls()
    {
        Transform activeDeckCard = FindDescendant("ActiveDeckCard");
        Transform headerRow = FindChild(activeDeckCard, "HeaderRow") ?? activeDeckCard;

        if (leftDeckArrowButton == null)
            leftDeckArrowButton = FindButtonByNames(headerRow, "LeftArrow", "ArrowLeft", "PreviousDeckButton", "PrevDeckButton", "LeftButton");

        if (rightDeckArrowButton == null)
            rightDeckArrowButton = FindButtonByNames(headerRow, "RightArrow", "ArrowRight", "NextDeckButton", "RightButton");
    }

    private void SetupDeckArrowButtons()
    {
        if (leftDeckArrowButton != null)
        {
            EnsureButtonFeedback(leftDeckArrowButton);
            leftDeckArrowButton.onClick.RemoveAllListeners();
            leftDeckArrowButton.onClick.AddListener(SelectPreviousDeck);
        }

        if (rightDeckArrowButton != null)
        {
            EnsureButtonFeedback(rightDeckArrowButton);
            rightDeckArrowButton.onClick.RemoveAllListeners();
            rightDeckArrowButton.onClick.AddListener(SelectNextDeck);
        }
    }

    private void SelectPreviousDeck()
    {
        if (deckBuildingService == null) return;
        CloseActionPopup();
        detailsPopup?.Hide();
        AnimateButtonPress(leftDeckArrowButton);
        int nextIndex = (deckBuildingService.SelectedDeckIndex + DeckBuildingService.MAX_DECK_SLOTS - 1) % DeckBuildingService.MAX_DECK_SLOTS;
        deckBuildingService.SelectDeckSlot(nextIndex);
    }

    private void SelectNextDeck()
    {
        if (deckBuildingService == null) return;
        CloseActionPopup();
        detailsPopup?.Hide();
        AnimateButtonPress(rightDeckArrowButton);
        int nextIndex = (deckBuildingService.SelectedDeckIndex + 1) % DeckBuildingService.MAX_DECK_SLOTS;
        deckBuildingService.SelectDeckSlot(nextIndex);
    }

    private void OnDeckButtonClicked(int deckIndex)
    {
        CloseActionPopup();
        detailsPopup?.Hide();
        if (deckSelectButtons != null && deckIndex >= 0 && deckIndex < deckSelectButtons.Count)
            AnimateButtonPress(deckSelectButtons[deckIndex]);
        deckBuildingService?.SelectDeckSlot(deckIndex);
    }

    private void ResolveMissingSortDropdown()
    {
        if (collectionSortDropdown != null) return;

        Transform ownedHeader = FindDescendant("OwnedCardsHeader") ?? FindDescendant("Owned Cards Header") ?? FindDescendant("OwnedCardsTitle");
        if (ownedHeader == null && ownedCardsContentParent != null)
            ownedHeader = ownedCardsContentParent.parent;

        if (ownedHeader != null)
        {
            TMP_Dropdown[] headerDropdowns = ownedHeader.GetComponentsInChildren<TMP_Dropdown>(true);
            for (int i = 0; i < headerDropdowns.Length; i++)
            {
                string candidateName = headerDropdowns[i].gameObject.name;
                if (candidateName.IndexOf("sort", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    candidateName.IndexOf("order", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    collectionSortDropdown = headerDropdowns[i];
                    return;
                }
            }
            if (headerDropdowns.Length > 0)
            {
                collectionSortDropdown = headerDropdowns[0];
                return;
            }
        }

        TMP_Dropdown[] dropdowns = GetComponentsInChildren<TMP_Dropdown>(true);
        for (int i = 0; i < dropdowns.Length; i++)
        {
            string objectName = dropdowns[i].gameObject.name;
            if (objectName.IndexOf("sort", StringComparison.OrdinalIgnoreCase) >= 0 ||
                objectName.IndexOf("order", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                collectionSortDropdown = dropdowns[i];
                return;
            }
        }

        if (dropdowns.Length > 0)
            collectionSortDropdown = dropdowns[0];
    }

    private void SetupCollectionSortDropdown()
    {
        if (collectionSortDropdown == null) return;

        collectionSortDropdown.onValueChanged.RemoveListener(OnCollectionSortChanged);
        collectionSortDropdown.ClearOptions();
        collectionSortDropdown.AddOptions(new List<string>
        {
            "Level (High to Low)",
            "Cost (Low to High)",
            "Rarity (High to Low)",
            "Type / Name"
        });
        collectionSortDropdown.SetValueWithoutNotify((int)currentSortMode);
        collectionSortDropdown.RefreshShownValue();
        collectionSortDropdown.onValueChanged.AddListener(OnCollectionSortChanged);
    }

    private void OnCollectionSortChanged(int optionIndex)
    {
        currentSortMode = (CollectionSortMode)Mathf.Clamp(optionIndex, 0, 3);
        RefreshUI();
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name.Equals(childName, StringComparison.OrdinalIgnoreCase))
                return child;
        }
        return null;
    }

    private static Button FindButtonByNames(Transform parent, params string[] names)
    {
        if (parent == null) return null;
        Button[] buttons = parent.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            string objectName = buttons[i].gameObject.name;
            for (int j = 0; j < names.Length; j++)
            {
                if (objectName.Equals(names[j], StringComparison.OrdinalIgnoreCase))
                    return buttons[i];
            }

            string normalized = objectName.Replace("_", string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
            if (names.Length > 0 && (names[0].IndexOf("Right", StringComparison.OrdinalIgnoreCase) >= 0 || names[0].IndexOf("Next", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                if (normalized.Contains("right") || normalized.Contains("next"))
                    return buttons[i];
            }
            else if (normalized.Contains("left") || normalized.Contains("previous") || normalized.Contains("prev"))
            {
                return buttons[i];
            }
        }
        return null;
    }

    private static void EnsureButtonFeedback(Button button)
    {
        if (button != null && button.GetComponent<UIButtonTweenFeedback>() == null)
            button.gameObject.AddComponent<UIButtonTweenFeedback>();
    }

    private static void AnimateButtonPress(Button button)
    {
        if (button == null) return;

        UIButtonTweenFeedback feedback = button.GetComponent<UIButtonTweenFeedback>();
        if (feedback != null)
        {
            feedback.Pulse();
            return;
        }

        button.transform.DOKill();
        Vector3 baseScale = button.transform.localScale;
        button.transform.DOPunchScale(baseScale * 0.08f, 0.22f, 5, 0.65f).SetUpdate(true);
    }

    public void RefreshUI()
    {
        CloseActionPopup();
        RefreshDeckHeader();
        RefreshTopDeckSlots();
        ClearCollectionGrids();
        PopulateCollectionGrids();
        RebuildCollectionLayouts();
    }

    private void RefreshDeckHeader()
    {
        if (deckBuildingService == null || inventoryService?.SaveDataRef == null)
            return;

        int selectedIndex = deckBuildingService.SelectedDeckIndex;
        PlayerDeck selectedDeck = deckBuildingService.GetDeck(selectedIndex);
        string deckLabel = selectedDeck != null && !string.IsNullOrWhiteSpace(selectedDeck.DeckName)
            ? selectedDeck.DeckName
            : $"DECK {selectedIndex + 1}";

        if (deckNameText != null)
        {
            deckNameText.text = deckLabel;
            deckNameText.transform.DOKill();
            deckNameText.transform.localScale = Vector3.one;
            deckNameText.transform.DOPunchScale(Vector3.one * 0.045f, 0.24f, 5, 0.65f).SetUpdate(true);
        }

        if (deckSelectButtons == null)
            return;

        for (int i = 0; i < deckSelectButtons.Count; i++)
        {
            Button button = deckSelectButtons[i];
            if (button == null)
                continue;

            ApplyDeckButtonVisual(button, i == selectedIndex);
        }
    }

    private void ApplyDeckButtonVisual(Button button, bool isActive)
    {
        if (button == null)
            return;

        button.interactable = true;
        button.transition = Selectable.Transition.None;

        Image background = button.targetGraphic as Image;
        if (background == null)
            background = button.GetComponent<Image>();

        if (background == null)
            background = button.GetComponentInChildren<Image>(true);

        Sprite stateSprite = isActive ? activeDeckButtonSprite : inactiveDeckButtonSprite;
        if (background != null && stateSprite != null)
        {
            background.sprite = stateSprite;
            background.color = Color.white;
            background.enabled = true;
        }
        else if (background != null)
        {
            background.color = isActive
                ? new Color(1f, 0.88f, 0.72f, 1f)
                : new Color(0.72f, 0.62f, 0.53f, 1f);
        }

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        button.colors = colors;
    }

    private void RefreshTopDeckSlots()
    {
        if (deckBuildingService == null)
        {
            ClearDeckSlots();
            return;
        }

        if (catalog == null || catalog.AllCards == null || catalog.AllCards.Count == 0)
            catalog = CardCatalog.ResolveOrFallback(catalog, nameof(DeckBuilderUI));

        if (catalog == null)
        {
            ClearDeckSlots();
            return;
        }

        PlayerDeck currentDeck = deckBuildingService.CurrentDeck;
        if (currentDeck == null)
        {
            ClearDeckSlots();
            return;
        }

        if (characterDeckSlots != null)
        {
            for (int i = 0; i < characterDeckSlots.Count; i++)
            {
                if (characterDeckSlots[i] == null) continue;

                if (i < currentDeck.CharacterCardIds.Count)
                {
                    string savedId = currentDeck.CharacterCardIds[i];
                    CardData cardData = deckBuildingService.ResolveCard(savedId);
                    if (cardData == null)
                        Debug.LogWarning($"[DeckBuilderUI] Deck {deckBuildingService.SelectedDeckIndex + 1} character ID '{savedId}' is still saved but is not mapped to a card in CardCatalog.", this);
                    characterDeckSlots[i].Setup(cardData, OnSlotClicked);
                    characterDeckSlots[i].PlayUpdateAnimation();
                }
                else
                {
                    characterDeckSlots[i].Setup(null, OnSlotClicked);
                    characterDeckSlots[i].PlayUpdateAnimation();
                }
            }
        }

        if (supportDeckSlots != null)
        {
            for (int i = 0; i < supportDeckSlots.Count; i++)
            {
                if (supportDeckSlots[i] == null) continue;

                if (i < currentDeck.SupportCardIds.Count)
                {
                    string savedId = currentDeck.SupportCardIds[i];
                    CardData cardData = deckBuildingService.ResolveCard(savedId);
                    if (cardData == null)
                        Debug.LogWarning($"[DeckBuilderUI] Deck {deckBuildingService.SelectedDeckIndex + 1} support ID '{savedId}' is still saved but is not mapped to a card in CardCatalog.", this);
                    supportDeckSlots[i].Setup(cardData, OnSlotClicked);
                    supportDeckSlots[i].PlayUpdateAnimation();
                }
                else
                {
                    supportDeckSlots[i].Setup(null, OnSlotClicked);
                    supportDeckSlots[i].PlayUpdateAnimation();
                }
            }
        }
    }

    private void ClearDeckSlots()
    {
        if (characterDeckSlots != null)
        {
            for (int i = 0; i < characterDeckSlots.Count; i++)
            {
                if (characterDeckSlots[i] != null)
                    characterDeckSlots[i].Setup(null, OnSlotClicked);
            }
        }

        if (supportDeckSlots != null)
        {
            for (int i = 0; i < supportDeckSlots.Count; i++)
            {
                if (supportDeckSlots[i] != null)
                    supportDeckSlots[i].Setup(null, OnSlotClicked);
            }
        }
    }

    private void ClearCollectionGrids()
    {
        ClearGridImmediate(ownedCardsContentParent);
        ClearGridImmediate(lockedCardsContentParent);
    }

    private static void ClearGridImmediate(Transform parent)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;
            child.gameObject.SetActive(false);
            child.SetParent(null);
            Destroy(child.gameObject);
        }
    }

    private void PopulateCollectionGrids()
    {
        if (catalog == null || catalog.AllCards == null || catalog.AllCards.Count == 0)
            catalog = CardCatalog.ResolveOrFallback(catalog, nameof(DeckBuilderUI));

        if (catalog == null || catalog.AllCards == null || catalog.AllCards.Count == 0)
        {
            Debug.LogWarning("[DeckBuilderUI] No cards available in CardCatalog to populate grids.", this);
            return;
        }

        if (cardPrefab == null)
        {
            Debug.LogWarning("[DeckBuilderUI] Cannot spawn cards because cardPrefab is unassigned.", this);
            return;
        }

        List<CardData> ownedCards = new List<CardData>();
        List<CardData> lockedCards = new List<CardData>();

        foreach (CardData cardData in catalog.AllCards)
        {
            if (cardData == null) continue;
            string cardId = CardInventoryService.GetValidCardId(cardData);
            bool isOwned = inventoryService != null && inventoryService.HasCard(cardId);
            if (isOwned)
                ownedCards.Add(cardData);
            else
                lockedCards.Add(cardData);
        }

        SortCards(ownedCards);
        SortCards(lockedCards);
        SpawnCardItems(ownedCards, ownedCardsContentParent, true);
        SpawnCardItems(lockedCards, lockedCardsContentParent, false);
    }

    private void SortCards(List<CardData> cards)
    {
        cards.Sort((left, right) =>
        {
            int comparison = 0;

            switch (currentSortMode)
            {
                case CollectionSortMode.LevelHighToLow:
                    comparison = GetCardLevel(right).CompareTo(GetCardLevel(left));
                    break;
                case CollectionSortMode.CostLowToHigh:
                    comparison = left.Cost.Total.CompareTo(right.Cost.Total);
                    break;
                case CollectionSortMode.RarityHighToLow:
                    comparison = right.Rarity.CompareTo(left.Rarity);
                    break;
                case CollectionSortMode.TypeAndName:
                    comparison = GetCardTypeOrder(left).CompareTo(GetCardTypeOrder(right));
                    break;
            }

            if (comparison != 0) return comparison;
            string leftName = string.IsNullOrWhiteSpace(left.CardName) ? left.name : left.CardName;
            string rightName = string.IsNullOrWhiteSpace(right.CardName) ? right.name : right.CardName;
            return StringComparer.OrdinalIgnoreCase.Compare(leftName, rightName);
        });
    }

    private int GetCardLevel(CardData cardData)
    {
        if (cardData == null || inventoryService == null) return 0;
        string cardId = CardInventoryService.GetValidCardId(cardData);
        UserCardState state = inventoryService.GetCardState(cardId);
        return state != null ? Mathf.Max(1, state.Level) : 0;
    }

    private static int GetCardTypeOrder(CardData cardData)
    {
        if (cardData is CharacterCardData) return 0;
        if (cardData is ActionCardData) return 1;
        if (cardData is PassiveCardData) return 2;
        return 3;
    }

    private void SpawnCardItems(List<CardData> cards, Transform targetParent, bool owned)
    {
        if (targetParent == null) return;

        for (int i = 0; i < cards.Count; i++)
        {
            CardData cardData = cards[i];
            if (cardData == null) continue;

            string cardId = CardInventoryService.GetValidCardId(cardData);
            UserCardState state = owned ? inventoryService?.GetCardState(cardId) : null;
            CardUIItem cardItem = container != null
                ? container.InstantiatePrefabForComponent<CardUIItem>(cardPrefab, targetParent)
                : Instantiate(cardPrefab, targetParent);

            if (cardItem == null) continue;

            EnsureSpawnedItemLayout(cardItem);
            int level = state != null ? Mathf.Max(1, state.Level) : 1;
            cardItem.Setup(cardData, state, level * 5, OnCardClicked);
            cardItem.PlaySpawnAnimation(Mathf.Min(i * 0.012f, 0.16f));
        }
    }

    private static void EnsureSpawnedItemLayout(CardUIItem cardItem)
    {
        cardItem.gameObject.SetActive(true);
        cardItem.transform.localScale = Vector3.one;
        cardItem.transform.localRotation = Quaternion.identity;

        if (cardItem.transform is RectTransform rectTransform)
        {
            Vector3 localPos = rectTransform.localPosition;
            localPos.z = 0f;
            rectTransform.localPosition = localPos;

            if (rectTransform.sizeDelta.x <= 0f || rectTransform.sizeDelta.y <= 0f)
            {
                rectTransform.sizeDelta = new Vector2(180f, 270f);
            }
        }
    }

    private void RebuildCollectionLayouts()
    {
        RebuildRectHierarchy(ownedCardsContentParent as RectTransform);
        RebuildRectHierarchy(lockedCardsContentParent as RectTransform);

        if (ownedCardsContentParent != null && ownedCardsContentParent.parent != null && ownedCardsContentParent.parent.parent is RectTransform contentRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }
    }

    private static void RebuildRectHierarchy(RectTransform target)
    {
        if (target == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(target);
        if (target.parent is RectTransform parentRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
        }
    }

    public void OpenCardDetails(CardData cardData)
    {
        if (cardData == null) return;

        TryResolveMissingPopups();
        if (detailsPopup == null)
        {
            Debug.LogWarning("[DeckBuilderUI] Cannot open card details because detailsPopup is unassigned.", this);
            return;
        }

        detailsPopup.Show(cardData, RefreshInventoryAndUI);
    }

    private void OnCardClicked(CardUIItem cardItem)
    {
        if (cardItem == null || cardItem.CardData == null) return;
        ShowActionPopup(cardItem.CardData, cardItem.PopupAnchor, cardItem.SetSelected);
    }

    private void OnSlotClicked(DeckSlotUI slot)
    {
        if (slot == null || slot.CardData == null) return;
        ShowActionPopup(slot.CardData, slot.PopupAnchor, slot.SetSelected);
    }

    private void ShowActionPopup(CardData cardData, RectTransform anchor, Action<bool> selectionChanged)
    {
        CloseActionPopup();
        TryResolveMissingPopups();
        if (actionPopup == null)
        {
            OpenCardDetails(cardData);
            return;
        }

        string cardId = CardInventoryService.GetValidCardId(cardData);
        bool isOwned = inventoryService != null && inventoryService.HasCard(cardId);
        bool isEquipped = deckBuildingService != null && deckBuildingService.IsCardInCurrentDeck(cardData);
        bool canUse = isEquipped || (isOwned && CanUseCard(cardData));

        activeSelectionReset = () => selectionChanged?.Invoke(false);
        Action<bool> selectionHandler = selected =>
        {
            selectionChanged?.Invoke(selected);
            if (!selected)
                activeSelectionReset = null;
        };

        actionPopup.Show(
            () => OpenCardDetails(cardData),
            () => HandleUseAction(cardData, isEquipped),
            canUse,
            anchor,
            isEquipped,
            selectionHandler);
    }

    private void CloseActionPopup(bool immediate = false)
    {
        if (actionPopup != null)
        {
            if (immediate)
                actionPopup.HideImmediate();
            else
                actionPopup.Hide();
        }

        Action reset = activeSelectionReset;
        activeSelectionReset = null;
        reset?.Invoke();
    }

    private bool CanUseCard(CardData cardData)
    {
        return deckBuildingService != null && deckBuildingService.CanAddCardToCurrentDeck(cardData);
    }

    private void HandleUseAction(CardData cardData, bool wasEquipped)
    {
        if (deckBuildingService == null || cardData == null) return;

        if (wasEquipped)
            deckBuildingService.TryRemoveCardFromCurrentDeck(cardData);
        else
            deckBuildingService.TryAddCardToCurrentDeck(cardData);
    }
}
