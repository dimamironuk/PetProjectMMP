using System;
using System.Collections.Generic;
using UnityEngine;

public class DeckBuildingService
{
    public const int MAX_CHARACTERS = 3;
    public const int MAX_SUPPORT_CARDS = 5;
    public const int MAX_DECK_SLOTS = 4;

    private readonly CardCatalog catalog;
    private readonly CardInventoryService inventoryService;
    private readonly IPlayerDataService playerDataService;

    public event Action OnDeckChanged;

    public DeckBuildingService(CardCatalog catalog, CardInventoryService inventoryService, IPlayerDataService playerDataService)
    {
        this.catalog = catalog;
        this.inventoryService = inventoryService;
        this.playerDataService = playerDataService;
        this.catalog?.EnsureLoaded();
        EnsureDeckSlots();
    }

    public int SelectedDeckIndex
    {
        get
        {
            EnsureDeckSlots();
            UserInventorySaveData data = inventoryService?.SaveDataRef;
            return data == null ? 0 : Mathf.Clamp(data.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
        }
    }

    public PlayerDeck CurrentDeck => GetDeck(SelectedDeckIndex);

    public PlayerDeck GetDeck(int index)
    {
        if (index < 0 || index >= MAX_DECK_SLOTS)
            return null;

        EnsureDeckSlots();
        UserInventorySaveData data = inventoryService?.SaveDataRef;
        if (data?.Decks == null || index >= data.Decks.Count)
            return null;

        PlayerDeck deck = data.Decks[index];
        if (deck == null)
        {
            deck = CreateDeck(index);
            data.Decks[index] = deck;
            playerDataService?.Save();
        }

        EnsureDeckLists(deck);
        return deck;
    }

    public void SelectDeckSlot(int deckIndex)
    {
        if (deckIndex < 0 || deckIndex >= MAX_DECK_SLOTS)
            return;

        EnsureDeckSlots();
        UserInventorySaveData data = inventoryService?.SaveDataRef;
        if (data?.Decks == null || deckIndex >= data.Decks.Count)
            return;

        bool changed = data.SelectedDeckIndex != deckIndex;
        data.SelectedDeckIndex = deckIndex;

        if (changed)
            playerDataService?.Save();

        OnDeckChanged?.Invoke();
    }

    public bool IsCardInCurrentDeck(CardData card)
    {
        if (card == null)
            return false;

        PlayerDeck deck = CurrentDeck;
        return deck != null &&
               (ContainsMatchingCard(deck.CharacterCardIds, card) || ContainsMatchingCard(deck.SupportCardIds, card));
    }

    public bool AddCardToDeck(CardData card)
    {
        return TryAddCardToCurrentDeck(card);
    }

    public bool TryAddCardToCurrentDeck(CardData card)
    {
        if (card == null)
            return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null)
            return false;

        EnsureDeckLists(deck);
        string cardId = CardInventoryService.GetValidCardId(card);
        if (string.IsNullOrWhiteSpace(cardId))
            return false;

        if (card is CharacterCardData)
        {
            if (deck.CharacterCardIds.Count >= MAX_CHARACTERS || ContainsMatchingCard(deck.CharacterCardIds, card))
                return false;

            deck.CharacterCardIds.Add(cardId);
        }
        else
        {
            if (deck.SupportCardIds.Count >= MAX_SUPPORT_CARDS)
                return false;

            deck.SupportCardIds.Add(cardId);
        }

        SaveAndNotify();
        return true;
    }

    public bool TryRemoveCardFromCurrentDeck(CardData card)
    {
        if (card == null)
            return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null)
            return false;

        bool removed = RemoveMatchingCard(deck.CharacterCardIds, card);
        if (!removed)
            removed = RemoveMatchingCard(deck.SupportCardIds, card);

        if (removed)
            SaveAndNotify();

        return removed;
    }

    public bool CanAddCardToCurrentDeck(CardData card)
    {
        if (card == null)
            return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null)
            return false;

        EnsureDeckLists(deck);

        if (card is CharacterCardData)
            return deck.CharacterCardIds.Count < MAX_CHARACTERS && !ContainsMatchingCard(deck.CharacterCardIds, card);

        return deck.SupportCardIds.Count < MAX_SUPPORT_CARDS;
    }

    public void RefreshDecks()
    {
        EnsureDeckSlots();
        OnDeckChanged?.Invoke();
    }

    public CardData ResolveCard(string savedId)
    {
        if (string.IsNullOrWhiteSpace(savedId) || catalog?.AllCards == null)
            return null;

        string normalizedSavedId = NormalizeIdentifier(savedId);
        CardData exactAssetMatch = null;

        for (int i = 0; i < catalog.AllCards.Count; i++)
        {
            CardData card = catalog.AllCards[i];
            if (card == null)
                continue;

            if (normalizedSavedId != NormalizeIdentifier(card.name) &&
                normalizedSavedId != NormalizeIdentifier(card.CardId))
                continue;

            if (exactAssetMatch != null && exactAssetMatch != card)
                return null;

            exactAssetMatch = card;
        }

        if (exactAssetMatch != null)
            return exactAssetMatch;

        CardData exactDisplayNameMatch = null;

        for (int i = 0; i < catalog.AllCards.Count; i++)
        {
            CardData card = catalog.AllCards[i];
            if (card == null)
                continue;

            string displayName = NormalizeIdentifier(card.CardName);
            if (string.IsNullOrEmpty(displayName) || normalizedSavedId != displayName)
                continue;

            if (exactDisplayNameMatch != null && exactDisplayNameMatch != card)
                return null;

            exactDisplayNameMatch = card;
        }

        if (exactDisplayNameMatch != null)
            return exactDisplayNameMatch;

        CardData legacyNameMatch = null;

        for (int i = 0; i < catalog.AllCards.Count; i++)
        {
            CardData card = catalog.AllCards[i];
            if (card == null)
                continue;

            string displayName = NormalizeIdentifier(card.CardName);
            if (displayName.Length < 4 ||
                (!normalizedSavedId.EndsWith(displayName, StringComparison.Ordinal) &&
                 !normalizedSavedId.Contains(displayName)))
                continue;

            if (legacyNameMatch != null && legacyNameMatch != card)
                return null;

            legacyNameMatch = card;
        }

        return legacyNameMatch;
    }

    private void EnsureDeckSlots()
    {
        UserInventorySaveData data = inventoryService?.SaveDataRef;
        if (data == null)
            return;

        bool changed = false;

        if (data.Decks == null)
        {
            data.Decks = new List<PlayerDeck>();
            changed = true;
        }

        while (data.Decks.Count < MAX_DECK_SLOTS)
        {
            data.Decks.Add(CreateDeck(data.Decks.Count));
            changed = true;
        }

        for (int i = 0; i < data.Decks.Count; i++)
        {
            if (data.Decks[i] == null)
            {
                data.Decks[i] = CreateDeck(i);
                changed = true;
            }

            changed |= EnsureDeckLists(data.Decks[i]);

            if (string.IsNullOrWhiteSpace(data.Decks[i].DeckName))
            {
                data.Decks[i].DeckName = $"DECK {i + 1}";
                changed = true;
            }
        }

        int selectedIndex = Mathf.Clamp(data.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
        if (data.SelectedDeckIndex != selectedIndex)
        {
            data.SelectedDeckIndex = selectedIndex;
            changed = true;
        }

        if (changed)
            playerDataService?.Save();
    }

    private static PlayerDeck CreateDeck(int index)
    {
        return new PlayerDeck
        {
            DeckName = $"DECK {index + 1}",
            CharacterCardIds = new List<string>(),
            SupportCardIds = new List<string>()
        };
    }

    private static bool EnsureDeckLists(PlayerDeck deck)
    {
        if (deck == null)
            return false;

        bool changed = false;

        if (deck.CharacterCardIds == null)
        {
            deck.CharacterCardIds = new List<string>();
            changed = true;
        }

        if (deck.SupportCardIds == null)
        {
            deck.SupportCardIds = new List<string>();
            changed = true;
        }

        return changed;
    }

    private static string NormalizeIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        char[] buffer = new char[value.Length];
        int count = 0;

        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsLetterOrDigit(c))
                buffer[count++] = char.ToLowerInvariant(c);
        }

        return new string(buffer, 0, count);
    }

    private bool ContainsMatchingCard(List<string> ids, CardData card)
    {
        if (ids == null || card == null)
            return false;

        for (int i = 0; i < ids.Count; i++)
        {
            if (MatchesCardId(ids[i], card))
                return true;
        }

        return false;
    }

    private bool RemoveMatchingCard(List<string> ids, CardData card)
    {
        if (ids == null || card == null)
            return false;

        for (int i = 0; i < ids.Count; i++)
        {
            if (!MatchesCardId(ids[i], card))
                continue;

            ids.RemoveAt(i);
            return true;
        }

        return false;
    }

    private bool MatchesCardId(string savedId, CardData card)
    {
        return ResolveCard(savedId) == card;
    }

    private void SaveAndNotify()
    {
        playerDataService?.Save();
        OnDeckChanged?.Invoke();
    }
}
