using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "CardCatalog", menuName = "CyberCardGame/Data/Card Catalog")]
public class CardCatalog : ScriptableObject
{
    [SerializeField] private List<CardData> cards = new();

    public IReadOnlyList<CardData> AllCards => cards ??= new List<CardData>();
    public IReadOnlyList<CardData> Cards => AllCards;

    public int IndexOf(CardData data) => AllCards is List<CardData> list ? list.IndexOf(data) : -1;

    public CardData Get(int index)
        => index >= 0 && index < AllCards.Count ? AllCards[index] : null;

    public CharacterCardData GetCharacter(int index)
        => Get(index) as CharacterCardData;

    public CardData GetById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return AllCards.FirstOrDefault(c => c != null &&
            (GetCardId(c) == id || c.name == id || c.CardName == id));
    }

    public CharacterCardData GetCharacterById(string id)
        => GetById(id) as CharacterCardData;

    public static string GetCardId(CardData card)
    {
        if (card == null) return string.Empty;
        if (!string.IsNullOrEmpty(card.CardId)) return card.CardId;
        if (!string.IsNullOrEmpty(card.CardName)) return card.CardName;
        return card.name;
    }

    public void EnsureLoaded()
    {
        cards ??= new List<CardData>();
        cards.RemoveAll(c => c == null);
        if (cards.Count > 0) return;

        PopulateFromLoadedAssets();
    }

    public void PopulateFromLoadedAssets()
    {
        cards ??= new List<CardData>();
        HashSet<CardData> unique = new HashSet<CardData>(cards.Where(c => c != null));

        CardData[] resourceCards = Resources.LoadAll<CardData>(string.Empty);
        if (resourceCards != null)
        {
            for (int i = 0; i < resourceCards.Length; i++)
            {
                if (resourceCards[i] != null) unique.Add(resourceCards[i]);
            }
        }

        if (unique.Count == 0)
        {
            CardData[] loadedCards = Resources.FindObjectsOfTypeAll<CardData>();
            if (loadedCards != null)
            {
                for (int i = 0; i < loadedCards.Length; i++)
                {
                    if (loadedCards[i] != null) unique.Add(loadedCards[i]);
                }
            }
        }

        cards = unique.OrderBy(c => c.name).ToList();
    }

    public static CardCatalog ResolveOrFallback(CardCatalog assigned, string callerName)
    {
        if (assigned != null)
        {
            assigned.EnsureLoaded();
            if (assigned.AllCards.Count == 0)
            {
                Debug.LogWarning($"[{callerName}] CardCatalog '{assigned.name}' has no cards assigned.");
            }
            return assigned;
        }

        Debug.LogWarning($"[{callerName}] CardCatalog reference is unassigned. Resolving fallback catalog.");

        CardCatalog[] resourceCatalogs = Resources.LoadAll<CardCatalog>(string.Empty);
        CardCatalog candidate = PickBestCatalog(resourceCatalogs);
        if (candidate != null)
        {
            candidate.EnsureLoaded();
            return candidate;
        }

        CardCatalog[] loadedCatalogs = Resources.FindObjectsOfTypeAll<CardCatalog>();
        candidate = PickBestCatalog(loadedCatalogs);
        if (candidate != null)
        {
            candidate.EnsureLoaded();
            return candidate;
        }

        CardCatalog runtimeCatalog = CreateInstance<CardCatalog>();
        runtimeCatalog.hideFlags = HideFlags.DontSave;
        runtimeCatalog.PopulateFromLoadedAssets();

        if (runtimeCatalog.AllCards.Count == 0)
        {
            Debug.LogWarning($"[{callerName}] Fallback CardCatalog could not find any CardData assets.");
        }

        return runtimeCatalog;
    }

    private static CardCatalog PickBestCatalog(CardCatalog[] candidates)
    {
        if (candidates == null || candidates.Length == 0) return null;

        CardCatalog firstNonNull = null;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] == null) continue;
            if (firstNonNull == null) firstNonNull = candidates[i];
            if (candidates[i].cards != null && candidates[i].cards.Count > 0) return candidates[i];
        }

        return firstNonNull;
    }
}
