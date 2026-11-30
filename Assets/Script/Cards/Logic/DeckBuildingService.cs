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
        EnsureDeckSlots();
    }

    public int SelectedDeckIndex
    {
        get
        {
            UserInventorySaveData saveData = inventoryService?.SaveDataRef;
            if (saveData == null) return 0;
            EnsureDeckSlots();
            return Mathf.Clamp(saveData.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
        }
    }

    public PlayerDeck CurrentDeck
    {
        get
        {
            UserInventorySaveData saveData = inventoryService?.SaveDataRef;
            if (saveData == null) return null;
            EnsureDeckSlots();
            int index = Mathf.Clamp(saveData.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
            return GetOrCreateDeck(saveData, index);
        }
    }

    public PlayerDeck GetDeck(int index)
    {
        UserInventorySaveData saveData = inventoryService?.SaveDataRef;
        if (saveData == null || index < 0 || index >= MAX_DECK_SLOTS) return null;
        EnsureDeckSlots();
        return GetOrCreateDeck(saveData, index);
    }

    public void SelectDeckSlot(int deckIndex)
    {
        UserInventorySaveData saveData = inventoryService?.SaveDataRef;
        if (saveData == null || deckIndex < 0 || deckIndex >= MAX_DECK_SLOTS) return;

        EnsureDeckSlots();
        saveData.SelectedDeckIndex = deckIndex;
        playerDataService?.Save();
        OnDeckChanged?.Invoke();
    }

    public List<CharacterCardData> GetCharacterCards(PlayerDeck deck = null)
    {
        deck ??= CurrentDeck;
        List<CharacterCardData> result = new List<CharacterCardData>();
        if (deck?.CharacterCardIds == null) return result;

        HashSet<CharacterCardData> seen = new HashSet<CharacterCardData>();
        for (int i = 0; i < deck.CharacterCardIds.Count; i++)
        {
            CharacterCardData card = ResolveStoredCard(deck.CharacterCardIds[i]) as CharacterCardData;
            if (card != null && seen.Add(card))
                result.Add(card);
        }

        return result;
    }

    public List<CardData> GetSupportCards(PlayerDeck deck = null)
    {
        deck ??= CurrentDeck;
        List<CardData> result = new List<CardData>();
        if (deck?.SupportCardIds == null) return result;

        for (int i = 0; i < deck.SupportCardIds.Count; i++)
        {
            CardData card = ResolveStoredCard(deck.SupportCardIds[i]);
            if (card != null && !(card is CharacterCardData))
                result.Add(card);
        }

        return result;
    }

    public int GetEquippedCharacterCount(PlayerDeck deck = null)
    {
        return GetCharacterCards(deck).Count;
    }

    public int GetEquippedSupportCount(PlayerDeck deck = null)
    {
        return GetSupportCards(deck).Count;
    }

    public bool CanAddCardToCurrentDeck(CardData card)
    {
        if (card == null) return false;
        if (IsCardInCurrentDeck(card)) return true;

        return card is CharacterCardData
            ? GetEquippedCharacterCount() < MAX_CHARACTERS
            : GetEquippedSupportCount() < MAX_SUPPORT_CARDS;
    }

    public bool IsCardInCurrentDeck(CardData card)
    {
        if (card == null) return false;
        PlayerDeck deck = CurrentDeck;
        if (deck == null) return false;

        if (card is CharacterCardData character)
        {
            List<CharacterCardData> characters = GetCharacterCards(deck);
            return characters.Contains(character);
        }

        List<CardData> supportCards = GetSupportCards(deck);
        return supportCards.Contains(card);
    }

    public bool AddCardToDeck(CardData card)
    {
        return TryAddCardToCurrentDeck(card);
    }

    public bool TryAddCardToCurrentDeck(CardData card)
    {
        if (card == null) return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null) return false;
        EnsureDeckLists(deck);

        string idToAdd = CardInventoryService.GetValidCardId(card);
        if (string.IsNullOrWhiteSpace(idToAdd)) return false;

        if (card is CharacterCardData character)
        {
            List<CharacterCardData> existingCharacters = GetCharacterCards(deck);
            if (existingCharacters.Contains(character) || existingCharacters.Count >= MAX_CHARACTERS)
                return false;

            deck.CharacterCardIds.Add(idToAdd);
        }
        else
        {
            if (GetSupportCards(deck).Count >= MAX_SUPPORT_CARDS)
                return false;

            deck.SupportCardIds.Add(idToAdd);
        }

        SaveAndNotify();
        return true;
    }

    public bool TryRemoveCardFromCurrentDeck(CardData card)
    {
        if (card == null) return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null) return false;
        EnsureDeckLists(deck);

        bool removed = RemoveResolvedCard(deck.CharacterCardIds, card);
        if (!removed)
            removed = RemoveResolvedCard(deck.SupportCardIds, card);

        if (removed)
            SaveAndNotify();

        return removed;
    }

    public CardData ResolveCard(string storedId)
    {
        return ResolveStoredCard(storedId);
    }

    public CardData ResolveStoredCard(string storedId)
    {
        if (string.IsNullOrWhiteSpace(storedId) || catalog == null) return null;

        CardData direct = catalog.GetById(storedId);
        if (direct != null) return direct;

        string normalizedStoredId = NormalizeId(storedId);
        if (normalizedStoredId.Length == 0) return null;

        CardData match = null;
        IReadOnlyList<CardData> cards = catalog.AllCards;
        for (int i = 0; i < cards.Count; i++)
        {
            CardData candidate = cards[i];
            if (candidate == null) continue;

            if (IdMatches(normalizedStoredId, candidate.CardId) ||
                IdMatches(normalizedStoredId, candidate.name) ||
                IdMatches(normalizedStoredId, candidate.CardName))
            {
                if (match != null && match != candidate)
                    return null;
                match = candidate;
            }
        }

        return match;
    }

    private static bool IdMatches(string normalizedStoredId, string candidateId)
    {
        string normalizedCandidate = NormalizeId(candidateId);
        if (normalizedCandidate.Length == 0) return false;
        if (normalizedStoredId == normalizedCandidate) return true;

        string storedWithoutPrefix = StripLegacyPrefix(normalizedStoredId);
        string candidateWithoutPrefix = StripLegacyPrefix(normalizedCandidate);
        return storedWithoutPrefix.Length >= 5 && storedWithoutPrefix == candidateWithoutPrefix;
    }

    private static string NormalizeId(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        string source = value.Trim();
        if (source.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
            source = source.Substring(0, source.Length - 6);

        System.Text.StringBuilder builder = new System.Text.StringBuilder(source.Length);
        for (int i = 0; i < source.Length; i++)
        {
            char c = source[i];
            if (char.IsLetterOrDigit(c))
                builder.Append(char.ToLowerInvariant(c));
        }
        return builder.ToString();
    }

    private static string StripLegacyPrefix(string value)
    {
        string[] prefixes =
        {
            "charactercard", "character", "char", "actioncard", "action", "passivecard", "passive", "card"
        };

        for (int i = 0; i < prefixes.Length; i++)
        {
            if (value.StartsWith(prefixes[i], StringComparison.Ordinal) && value.Length - prefixes[i].Length >= 5)
                return value.Substring(prefixes[i].Length);
        }

        return value;
    }

    private bool RemoveResolvedCard(List<string> ids, CardData card)
    {
        if (ids == null) return false;

        string canonicalId = CardInventoryService.GetValidCardId(card);
        for (int i = 0; i < ids.Count; i++)
        {
            string storedId = ids[i];
            CardData resolved = ResolveStoredCard(storedId);
            bool matches = resolved == card ||
                string.Equals(storedId, canonicalId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(storedId, card.name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(storedId, card.CardName, StringComparison.OrdinalIgnoreCase);

            if (!matches) continue;
            ids.RemoveAt(i);
            return true;
        }

        return false;
    }

    private void EnsureDeckSlots()
    {
        UserInventorySaveData saveData = inventoryService?.SaveDataRef;
        if (saveData == null) return;

        if (saveData.Decks == null)
            saveData.Decks = new List<PlayerDeck>();

        while (saveData.Decks.Count < MAX_DECK_SLOTS)
            saveData.Decks.Add(new PlayerDeck { DeckName = $"DECK {saveData.Decks.Count + 1}" });

        for (int i = 0; i < saveData.Decks.Count; i++)
        {
            if (saveData.Decks[i] == null)
                saveData.Decks[i] = new PlayerDeck { DeckName = $"DECK {i + 1}" };
            EnsureDeckLists(saveData.Decks[i]);
        }

        saveData.SelectedDeckIndex = Mathf.Clamp(saveData.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
    }

    private static PlayerDeck GetOrCreateDeck(UserInventorySaveData saveData, int index)
    {
        if (saveData.Decks[index] == null)
            saveData.Decks[index] = new PlayerDeck { DeckName = $"DECK {index + 1}" };
        EnsureDeckLists(saveData.Decks[index]);
        return saveData.Decks[index];
    }

    private static void EnsureDeckLists(PlayerDeck deck)
    {
        if (deck.CharacterCardIds == null)
            deck.CharacterCardIds = new List<string>();
        if (deck.SupportCardIds == null)
            deck.SupportCardIds = new List<string>();
    }

    private void SaveAndNotify()
    {
        playerDataService?.Save();
        OnDeckChanged?.Invoke();
    }
}
