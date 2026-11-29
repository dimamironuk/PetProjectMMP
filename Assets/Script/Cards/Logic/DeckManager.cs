using System.Collections.Generic;
using UnityEngine;

public class DeckManager : MonoBehaviour, IDeck
{
    [SerializeField] private List<CardData> initialDeck = new();

    private readonly List<CardData> drawPile = new();
    private readonly List<CardData> discardPile = new();
    private System.Random rng;

    private void Awake()
    {
        Initialize(System.Environment.TickCount);
    }

    public void Initialize(int seed)
    {
        InitializeFromCards(initialDeck, seed);
    }

    public void InitializeFromCards(IReadOnlyList<CardData> cards, int seed = 0)
    {
        rng = new System.Random(seed == 0 ? System.Environment.TickCount : seed);
        drawPile.Clear();
        discardPile.Clear();

        IReadOnlyList<CardData> source = cards != null && cards.Count > 0 ? cards : initialDeck;
        if (source != null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null) drawPile.Add(source[i]);
            }
        }

        Shuffle(drawPile);
    }

    public CardData Draw()
    {
        if (drawPile.Count == 0)
        {
            if (discardPile.Count == 0) return null;
            drawPile.AddRange(discardPile);
            discardPile.Clear();
            Shuffle(drawPile);
        }

        int last = drawPile.Count - 1;
        CardData card = drawPile[last];
        drawPile.RemoveAt(last);
        return card;
    }

    public void Discard(CardData card)
    {
        if (card != null) discardPile.Add(card);
    }

    public int DrawPileCount => drawPile.Count;
    public int DiscardPileCount => discardPile.Count;
    public int TotalCards => drawPile.Count + discardPile.Count;

    private void Shuffle(List<CardData> list)
    {
        if (rng == null) rng = new System.Random(System.Environment.TickCount);

        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
