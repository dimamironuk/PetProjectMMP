using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TokenPool : ITokenPool
{
    private readonly TokenSettings settings;
    private readonly List<ElementData> tokens = new();
    private readonly List<ElementData> pendingRoll = new();
    private System.Random rng = new();

    public TokenPool(TokenSettings settings)
    {
        this.settings = settings;
    }

    public int Count => tokens.Count;
    public IReadOnlyList<ElementData> Tokens => tokens;
    public IReadOnlyList<ElementData> PendingRoll => pendingRoll;
    public event Action Changed;

    public void Initialize(int seed) => rng = new System.Random(seed);

    public List<ElementData> GenerateInitialRoll()
    {
        pendingRoll.Clear();
        if (settings == null || settings.Elements == null || settings.Elements.Count == 0) return pendingRoll;

        int amount = Mathf.Max(0, settings.TokensPerRound);

        for (int i = 0; i < amount; i++)
            pendingRoll.Add(settings.Elements[rng.Next(settings.Elements.Count)]);

        return pendingRoll;
    }

    public List<ElementData> RerollSelected(List<int> indicesToReroll)
    {
        if (settings == null || settings.Elements == null || settings.Elements.Count == 0 || indicesToReroll == null)
            return pendingRoll;

        foreach (int index in indicesToReroll)
        {
            if (index >= 0 && index < pendingRoll.Count)
                pendingRoll[index] = settings.Elements[rng.Next(settings.Elements.Count)];
        }

        return pendingRoll;
    }

    public void ConfirmRoll()
    {
        int limit = settings != null ? settings.MaxTokens : int.MaxValue;
        for (int i = 0; i < pendingRoll.Count; i++)
        {
            if (tokens.Count >= limit)
            {
                ElementData surplus = FindMostCommon();
                if (surplus == null) break;
                tokens.Remove(surplus);
            }

            tokens.Add(pendingRoll[i]);
        }

        pendingRoll.Clear();
        SortTokens();
        Changed?.Invoke();
    }

    public void StartRound()
    {
        if (settings != null && !settings.CarryOver) tokens.Clear();
        Changed?.Invoke();
    }

    public int CountOf(ElementData element)
    {
        int count = 0;
        foreach (var token in tokens)
        {
            if (token == element) count++;
        }

        return count;
    }

    public bool CanPay(CardCost cost)
    {
        if (cost.elementAmount < 0 || cost.genericAmount < 0) return false;
        if (cost.Total > tokens.Count) return false;
        if (cost.elementAmount <= 0) return true;
        return cost.element != null && CountOf(cost.element) >= cost.elementAmount;
    }

    public bool TryPay(CardCost cost)
    {
        if (!CanPay(cost)) return false;

        RemoveOfType(cost.element, cost.elementAmount);
        RemoveGeneric(cost.genericAmount);
        Changed?.Invoke();
        return true;
    }

    public bool TryRemoveAt(int index)
    {
        if (index < 0 || index >= tokens.Count) return false;
        tokens.RemoveAt(index);
        Changed?.Invoke();
        return true;
    }

    public int AddTokens(ElementData element, int amount)
    {
        if (amount <= 0) return 0;

        int maxTokens = settings != null ? settings.MaxTokens : int.MaxValue;
        int added = 0;
        ElementData resolved = ResolveElement(element);

        if (resolved == null) return 0;

        while (added < amount && tokens.Count < maxTokens)
        {
            tokens.Add(resolved);
            added++;
        }

        if (added > 0)
        {
            SortTokens();
            Changed?.Invoke();
        }

        return added;
    }

    public int AddRandomTokens(int amount)
    {
        if (amount <= 0 || settings == null || settings.Elements == null || settings.Elements.Count == 0) return 0;

        int maxTokens = settings.MaxTokens;
        int added = 0;

        while (added < amount && tokens.Count < maxTokens)
        {
            tokens.Add(settings.Elements[rng.Next(settings.Elements.Count)]);
            added++;
        }

        if (added > 0)
        {
            SortTokens();
            Changed?.Invoke();
        }

        return added;
    }

    private ElementData ResolveElement(ElementData element)
    {
        if (settings == null || settings.Elements == null || settings.Elements.Count == 0) return element;
        if (element != null && settings.Elements.Contains(element)) return element;
        return settings.Elements[rng.Next(settings.Elements.Count)];
    }

    private void SortTokens()
    {
        if (settings == null || settings.Elements == null) return;
        tokens.Sort((a, b) => settings.IndexOf(a).CompareTo(settings.IndexOf(b)));
    }

    private void RemoveOfType(ElementData element, int amount)
    {
        for (int i = tokens.Count - 1; i >= 0 && amount > 0; i--)
        {
            if (tokens[i] != element) continue;
            tokens.RemoveAt(i);
            amount--;
        }
    }

    private void RemoveGeneric(int amount)
    {
        while (amount-- > 0 && tokens.Count > 0)
            tokens.Remove(FindMostCommon());
    }

    private ElementData FindMostCommon()
    {
        ElementData best = null;
        int bestCount = 0;

        foreach (var candidate in tokens)
        {
            int count = CountOf(candidate);
            if (count <= bestCount) continue;
            best = candidate;
            bestCount = count;
        }

        return best;
    }
}
