using UnityEngine;

public enum CardRarity
{
    Common,
    Rare,
    Epic,
    Legendary
}

public class CardData : ScriptableObject
{
    [SerializeField] private string cardName;
    [SerializeField] private Sprite icon;
    [SerializeField] private CardCost cost;
    [SerializeField] private CardRarity rarity = CardRarity.Common;
    [SerializeField] private bool startsUnlocked = true;
    [TextArea][SerializeField] private string description;

    public string CardId => name;
    public string CardName => cardName;
    public Sprite Icon => icon;
    public CardCost Cost => cost;
    public CardRarity Rarity => rarity;
    public bool StartsUnlocked => startsUnlocked;
    public string Description => description;
}
