using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CardInventoryService
{
    private CardCatalog catalog;
    private readonly Dictionary<string, UserCardState> userCardsMap = new();

    [Inject] public IPlayerDataService PlayerDataService { get; private set; }

    public UserInventorySaveData SaveDataRef => PlayerDataService?.Data;
    public CardCatalog Catalog => catalog;
    public IReadOnlyDictionary<string, UserCardState> OwnedCardsMap => userCardsMap;

    public event Action OnInventoryChanged;

    public CardInventoryService([InjectOptional] CardCatalog catalog)
    {
        this.catalog = catalog;
    }

    [Inject]
    public void Initialize()
    {
        RefreshInventory();
    }

    public void RefreshInventory()
    {
        userCardsMap.Clear();

        if (catalog == null || catalog.AllCards == null || catalog.AllCards.Count == 0)
        {
            catalog = CardCatalog.ResolveOrFallback(catalog, nameof(CardInventoryService));
        }

        if (catalog == null || catalog.AllCards == null || catalog.AllCards.Count == 0)
        {
            Debug.LogWarning("[CardInventoryService] Cannot refresh inventory because CardCatalog is missing or contains no cards.");
            return;
        }

        var saveData = SaveDataRef;
        if (saveData == null)
        {
            Debug.LogWarning("[CardInventoryService] Cannot refresh inventory because PlayerDataService save data is null.");
            return;
        }

        if (saveData.OwnedCards == null)
        {
            saveData.OwnedCards = new List<UserCardState>();
        }

        bool saveRequired = false;

        foreach (var card in catalog.AllCards)
        {
            if (card == null) continue;

            string id = GetValidCardId(card);
            if (string.IsNullOrEmpty(id)) continue;

            UserCardState existingState = FindMatchingState(saveData.OwnedCards, card, id);
            if (existingState == null)
            {
                if (!card.StartsUnlocked) continue;

                existingState = new UserCardState
                {
                    CardId = id,
                    Level = 1,
                    Copies = 1
                };
                saveData.OwnedCards.Add(existingState);
                saveRequired = true;
            }

            if (existingState.CardId != id)
            {
                existingState.CardId = id;
                saveRequired = true;
            }

            int normalizedLevel = Mathf.Max(1, existingState.Level);
            if (existingState.Level != normalizedLevel)
            {
                existingState.Level = normalizedLevel;
                saveRequired = true;
            }

            userCardsMap[id] = existingState;
        }

        if (saveRequired)
            PlayerDataService?.Save();

        OnInventoryChanged?.Invoke();
    }

    private static UserCardState FindMatchingState(List<UserCardState> ownedCards, CardData card, string canonicalId)
    {
        for (int i = 0; i < ownedCards.Count; i++)
        {
            UserCardState state = ownedCards[i];
            if (state == null || string.IsNullOrEmpty(state.CardId)) continue;

            if (state.CardId == canonicalId ||
                state.CardId == card.CardId ||
                state.CardId == card.name ||
                (!string.IsNullOrEmpty(card.CardName) && state.CardId == card.CardName))
            {
                return state;
            }
        }

        return null;
    }

    public static string GetValidCardId(CardData card)
    {
        if (card == null) return string.Empty;
        if (!string.IsNullOrEmpty(card.CardId)) return card.CardId;
        if (!string.IsNullOrEmpty(card.CardName)) return card.CardName;
        return card.name;
    }

    public UserCardState GetCardState(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return null;
        return userCardsMap.TryGetValue(cardId, out var state) ? state : null;
    }

    public bool HasCard(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return false;
        return userCardsMap.ContainsKey(cardId);
    }

    public void UnlockOrAddCopies(string cardId, int copiesToAdd)
    {
        if (string.IsNullOrEmpty(cardId)) return;

        var saveData = SaveDataRef;

        if (userCardsMap.TryGetValue(cardId, out var state))
        {
            state.Copies += copiesToAdd;
        }
        else
        {
            var newState = new UserCardState { CardId = cardId, Level = 1, Copies = copiesToAdd };
            userCardsMap[cardId] = newState;
            if (saveData != null)
            {
                saveData.OwnedCards ??= new List<UserCardState>();
                saveData.OwnedCards.Add(newState);
            }
        }

        PlayerDataService?.Save();
        OnInventoryChanged?.Invoke();
    }

    public void NotifyInventoryChanged()
    {
        PlayerDataService?.Save();
        OnInventoryChanged?.Invoke();
    }
}
