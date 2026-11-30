using System;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

public interface IPlayerDataService
{
    string Nickname { get; }
    int Trophies { get; }
    int Coins { get; }
    int Tickets { get; }
    UserInventorySaveData Data { get; }

    event Action DataChanged;

    void Save();
    void SetProfile(string nickname, int trophies);
    void SetCurrencies(int coins, int tickets);
    void SetData(string nickname, int trophies, int coins, int tickets);
    void AddTrophies(int amount, Action<int> onSuccess = null, Action<string> onError = null);
    void AddCoins(int amount);
    void AddTickets(int amount);
    int GetElementResource(ElementData element);
    int GetElementResourceMax(ElementData element);
    void AddElementResource(ElementData element, int amount);
    bool CanPurchaseElementResource(ElementData element, int amount, int coinCost);
    bool TryPurchaseElementResource(ElementData element, int amount, int coinCost);
    bool TrySpendUpgradeResources(ElementData element, int elementAmount, int coinAmount);
    void Reset();
}

public class PlayerDataService : IPlayerDataService
{
    private const string SaveKey = "player_inventory_data";
    private const string CoinsKey = "player.coins";
    private const string TicketsKey = "player.tickets";
    private const string DefaultNickname = "Player";

    private string nickname = DefaultNickname;
    private int trophies;
    private int coins;
    private int tickets;

    public string Nickname => nickname;
    public int Trophies => trophies;
    public int Coins => coins;
    public int Tickets => tickets;
    public UserInventorySaveData Data { get; private set; }

    public event Action DataChanged;

    public PlayerDataService()
    {
        coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
        tickets = Mathf.Max(0, PlayerPrefs.GetInt(TicketsKey, 0));

        LoadSaveData();
    }

    public void Save()
    {
        if (Data == null) return;
        EnsureInventoryInitialized();
        string json = JsonUtility.ToJson(Data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    private void LoadSaveData()
    {
        if (PlayerPrefs.HasKey(SaveKey))
        {
            string json = PlayerPrefs.GetString(SaveKey);
            Data = JsonUtility.FromJson<UserInventorySaveData>(json) ?? new UserInventorySaveData();
        }
        else
        {
            Data = new UserInventorySaveData();
        }

        EnsureInventoryInitialized();
    }

    private void EnsureInventoryInitialized()
    {
        if (Data == null)
        {
            Data = new UserInventorySaveData();
        }

        if (Data.OwnedCards == null)
        {
            Data.OwnedCards = new List<UserCardState>();
        }

        if (Data.Decks == null)
        {
            Data.Decks = new List<PlayerDeck>();
        }

        if (Data.ElementResources == null)
        {
            Data.ElementResources = new List<ElementResourceState>();
        }

        while (Data.Decks.Count < DeckBuildingService.MAX_DECK_SLOTS)
        {
            Data.Decks.Add(new PlayerDeck { DeckName = $"DECK {Data.Decks.Count + 1}" });
        }

        for (int i = 0; i < Data.Decks.Count; i++)
        {
            if (Data.Decks[i] == null)
            {
                Data.Decks[i] = new PlayerDeck { DeckName = $"DECK {i + 1}" };
            }

            if (Data.Decks[i].CharacterCardIds == null)
            {
                Data.Decks[i].CharacterCardIds = new List<string>();
            }

            if (Data.Decks[i].SupportCardIds == null)
            {
                Data.Decks[i].SupportCardIds = new List<string>();
            }
        }

        Data.SelectedDeckIndex = Mathf.Clamp(Data.SelectedDeckIndex, 0, Data.Decks.Count - 1);
    }

    public void SetProfile(string newNickname, int newTrophies)
    {
        bool changed = false;

        if (!string.IsNullOrWhiteSpace(newNickname) && nickname != newNickname)
        {
            nickname = newNickname.Trim();
            changed = true;
        }

        newTrophies = Mathf.Max(0, newTrophies);
        if (trophies != newTrophies)
        {
            trophies = newTrophies;
            changed = true;
        }

        if (changed) DataChanged?.Invoke();
    }

    public void SetCurrencies(int newCoins, int newTickets)
    {
        newCoins = Mathf.Max(0, newCoins);
        newTickets = Mathf.Max(0, newTickets);

        if (coins == newCoins && tickets == newTickets) return;

        coins = newCoins;
        tickets = newTickets;
        PersistCurrencies();
        DataChanged?.Invoke();
    }

    public void SetData(string newNickname, int newTrophies, int newCoins, int newTickets)
    {
        SetProfile(newNickname, newTrophies);
        SetCurrencies(newCoins, newTickets);
    }

    public void AddTrophies(int amount, Action<int> onSuccess = null, Action<string> onError = null)
    {
        int previous = trophies;
        trophies = Mathf.Max(0, trophies + amount);
        DataChanged?.Invoke();

        if (!PlayFabClientAPI.IsClientLoggedIn())
        {
            onSuccess?.Invoke(trophies);
            return;
        }

        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
            {
                new StatisticUpdate { StatisticName = PlayerStats.Trophies, Value = trophies }
            }
        };

        PlayFabClientAPI.UpdatePlayerStatistics(request,
            _ => onSuccess?.Invoke(trophies),
            error =>
            {
                trophies = previous;
                DataChanged?.Invoke();
                Debug.LogError($"[PlayFab] Trophy update failed: {error.GenerateErrorReport()}");
                onError?.Invoke(error.ErrorMessage);
            });
    }

    public void AddCoins(int amount)
    {
        int next = Mathf.Max(0, coins + amount);
        if (next == coins) return;
        coins = next;
        PersistCurrencies();
        DataChanged?.Invoke();
    }

    public void AddTickets(int amount)
    {
        int next = Mathf.Max(0, tickets + amount);
        if (next == tickets) return;
        tickets = next;
        PersistCurrencies();
        DataChanged?.Invoke();
    }

    public int GetElementResource(ElementData element)
    {
        if (element == null || Data == null) return 0;
        EnsureInventoryInitialized();

        int index = FindElementResourceIndex(element);
        if (index < 0) return 0;

        ElementResourceState resource = Data.ElementResources[index];
        if (resource == null) return 0;

        return Mathf.Clamp(resource.Amount, 0, GetElementResourceMax(element));
    }

    public int GetElementResourceMax(ElementData element)
    {
        return element != null ? Mathf.Max(1, element.maxInventoryAmount) : 0;
    }

    public void AddElementResource(ElementData element, int amount)
    {
        if (element == null || amount == 0) return;
        EnsureInventoryInitialized();

        int index = FindElementResourceIndex(element);
        int currentAmount = index >= 0 && Data.ElementResources[index] != null
            ? Mathf.Clamp(Data.ElementResources[index].Amount, 0, GetElementResourceMax(element))
            : 0;
        int maxAmount = GetElementResourceMax(element);
        long requestedAmount = (long)currentAmount + amount;
        int nextAmount = (int)Math.Max(0L, Math.Min(maxAmount, requestedAmount));

        if (nextAmount == currentAmount) return;

        if (index < 0)
        {
            if (nextAmount <= 0) return;

            Data.ElementResources.Add(new ElementResourceState
            {
                ElementId = GetElementResourceId(element),
                Amount = nextAmount
            });
        }
        else
        {
            Data.ElementResources[index].Amount = nextAmount;
        }

        Save();
        DataChanged?.Invoke();
    }

    public bool CanPurchaseElementResource(ElementData element, int amount, int coinCost)
    {
        if (element == null || amount <= 0 || coinCost <= 0) return false;

        int currentAmount = GetElementResource(element);
        int maxAmount = GetElementResourceMax(element);
        return coins >= coinCost && (long)currentAmount + amount <= maxAmount;
    }

    public bool TryPurchaseElementResource(ElementData element, int amount, int coinCost)
    {
        if (!CanPurchaseElementResource(element, amount, coinCost)) return false;
        EnsureInventoryInitialized();

        int index = FindElementResourceIndex(element);
        if (index < 0)
        {
            Data.ElementResources.Add(new ElementResourceState
            {
                ElementId = GetElementResourceId(element),
                Amount = amount
            });
        }
        else
        {
            ElementResourceState resource = Data.ElementResources[index];
            resource.Amount = (int)Math.Max(0L, Math.Min(GetElementResourceMax(element), (long)resource.Amount + amount));
        }

        coins -= coinCost;
        PersistCurrencies();
        Save();
        DataChanged?.Invoke();
        return true;
    }

    public bool TrySpendUpgradeResources(ElementData element, int elementAmount, int coinAmount)
    {
        if (elementAmount < 0 || coinAmount < 0) return false;
        if (coins < coinAmount) return false;

        int resourceIndex = -1;
        if (elementAmount > 0)
        {
            if (element == null) return false;
            EnsureInventoryInitialized();
            resourceIndex = FindElementResourceIndex(element);
            if (resourceIndex < 0) return false;

            ElementResourceState resource = Data.ElementResources[resourceIndex];
            if (resource == null || resource.Amount < elementAmount) return false;
        }

        if (elementAmount > 0)
            Data.ElementResources[resourceIndex].Amount -= elementAmount;

        if (coinAmount > 0)
        {
            coins -= coinAmount;
            PersistCurrencies();
        }

        Save();
        DataChanged?.Invoke();
        return true;
    }

    private int FindElementResourceIndex(ElementData element)
    {
        if (element == null || Data?.ElementResources == null) return -1;

        string elementId = GetElementResourceId(element);
        string assetName = element.name;
        string displayName = element.elementName;

        for (int i = 0; i < Data.ElementResources.Count; i++)
        {
            ElementResourceState resource = Data.ElementResources[i];
            if (resource == null || string.IsNullOrWhiteSpace(resource.ElementId)) continue;

            if (string.Equals(resource.ElementId, elementId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(resource.ElementId, assetName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(resource.ElementId, displayName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static string GetElementResourceId(ElementData element)
    {
        if (element == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(element.elementName)) return element.elementName.Trim();
        return element.name;
    }

    public void Reset()
    {
        nickname = DefaultNickname;
        trophies = 0;
        coins = 0;
        tickets = 0;
        PlayerPrefs.DeleteKey(SaveKey);
        Data = new UserInventorySaveData();
        EnsureInventoryInitialized();
        PersistCurrencies();
        DataChanged?.Invoke();
    }

    private void PersistCurrencies()
    {
        PlayerPrefs.SetInt(CoinsKey, coins);
        PlayerPrefs.SetInt(TicketsKey, tickets);
        PlayerPrefs.Save();
    }
}
