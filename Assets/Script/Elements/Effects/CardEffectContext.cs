using UnityEngine;

public readonly struct CardEffectContext
{
    public readonly CharacterUnit SourceUnit;
    public readonly CharacterUnit TargetUnit;
    public readonly GameObject Target;
    public readonly Vector3 Position;
    public readonly Vector3 Direction;
    public readonly ITokenPool TokenPool;
    public readonly IDeck Deck;
    public readonly IHand Hand;
    public readonly bool IsSourceLocal;
    public readonly int AbilityLevel;

    public ElementData SourceElement => SourceUnit != null && SourceUnit.Data != null ? SourceUnit.Data.Element : null;

    public CardEffectContext(
        CharacterUnit sourceUnit,
        CharacterUnit targetUnit,
        Vector3 position,
        Vector3 direction,
        ITokenPool tokenPool = null,
        IDeck deck = null,
        IHand hand = null,
        bool isSourceLocal = true,
        int abilityLevel = 1)
    {
        SourceUnit = sourceUnit;
        TargetUnit = targetUnit;
        Target = targetUnit != null ? targetUnit.gameObject : null;
        Position = position;
        Direction = direction;
        TokenPool = tokenPool;
        Deck = deck;
        Hand = hand;
        IsSourceLocal = isSourceLocal;
        AbilityLevel = Mathf.Max(1, abilityLevel);
    }
}
