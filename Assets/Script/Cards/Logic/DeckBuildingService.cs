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
            var saveData = inventoryService?.SaveDataRef;
            if (saveData == null) return 0;
            return Mathf.Clamp(saveData.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
        }
    }

    public PlayerDeck CurrentDeck
    {
        get
        {
            var saveData = inventoryService?.SaveDataRef;
            if (saveData == null || saveData.Decks == null || saveData.Decks.Count == 0) return null;

            int index = Mathf.Clamp(saveData.SelectedDeckIndex, 0, saveData.Decks.Count - 1);
            var deck = saveData.Decks[index];

            if (deck != null)
            {
                if (deck.CharacterCardIds == null) deck.CharacterCardIds = new List<string>();
                if (deck.SupportCardIds == null) deck.SupportCardIds = new List<string>();
            }

            return deck;
        }
    }

    public PlayerDeck GetDeck(int index)
    {
        var saveData = inventoryService?.SaveDataRef;
        if (saveData == null || saveData.Decks == null) return null;
        if (index < 0 || index >= saveData.Decks.Count) return null;
        return saveData.Decks[index];
    }

    public void SelectDeckSlot(int deckIndex)
    {
        var saveData = inventoryService?.SaveDataRef;
        if (saveData == null || saveData.Decks == null) return;

        if (deckIndex >= 0 && deckIndex < saveData.Decks.Count)
        {
            saveData.SelectedDeckIndex = deckIndex;
            playerDataService?.Save();
            OnDeckChanged?.Invoke();
        }
    }

    public bool IsCardInCurrentDeck(CardData card)
    {
        if (card == null) return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null) return false;

        string id = !string.IsNullOrEmpty(card.CardId) ? card.CardId : card.name;
        return deck.CharacterCardIds.Contains(id) || deck.SupportCardIds.Contains(id);
    }

    public bool AddCardToDeck(CardData card) => TryAddCardToCurrentDeck(card);

    public bool TryAddCardToCurrentDeck(CardData card)
    {
        if (card == null) return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null) return false;

        string idToAdd = !string.IsNullOrEmpty(card.CardId) ? card.CardId : card.name;

        if (card is CharacterCardData)
        {
            if (deck.CharacterCardIds.Count >= MAX_CHARACTERS) return false;
            if (deck.CharacterCardIds.Contains(idToAdd)) return false;

            deck.CharacterCardIds.Add(idToAdd);
        }
        else
        {
            if (deck.SupportCardIds.Count >= MAX_SUPPORT_CARDS) return false;
            deck.SupportCardIds.Add(idToAdd);
        }

        playerDataService?.Save();
        OnDeckChanged?.Invoke();
        return true;
    }

    public bool TryRemoveCardFromCurrentDeck(CardData card)
    {
        if (card == null) return false;

        PlayerDeck deck = CurrentDeck;
        if (deck == null) return false;

        string idToRemove = !string.IsNullOrEmpty(card.CardId) ? card.CardId : card.name;

        bool removed = deck.CharacterCardIds.Remove(idToRemove) || deck.SupportCardIds.Remove(idToRemove);
        if (removed)
        {
            playerDataService?.Save();
            OnDeckChanged?.Invoke();
        }

        return removed;
    }

    private void EnsureDeckSlots()
    {
        var saveData = inventoryService?.SaveDataRef;
        if (saveData == null) return;

        if (saveData.Decks == null)
            saveData.Decks = new List<PlayerDeck>();

        while (saveData.Decks.Count < MAX_DECK_SLOTS)
        {
            saveData.Decks.Add(new PlayerDeck { DeckName = $"DECK {saveData.Decks.Count + 1}" });
        }

        saveData.SelectedDeckIndex = Mathf.Clamp(saveData.SelectedDeckIndex, 0, MAX_DECK_SLOTS - 1);
    }
}
