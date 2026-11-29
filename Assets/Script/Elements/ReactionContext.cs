using UnityEngine;

public readonly struct ReactionContext
{
    public readonly GameObject Target;
    public readonly Vector3 Position;
    public readonly Vector3 Direction;
    public readonly CharacterUnit SourceUnit;
    public readonly ITokenPool TokenPool;
    public readonly IDeck Deck;
    public readonly IHand Hand;
    public readonly bool IsSourceLocal;

    public CharacterUnit TargetUnit => Target != null ? Target.GetComponent<CharacterUnit>() : null;
    public ElementData SourceElement => SourceUnit != null && SourceUnit.Data != null ? SourceUnit.Data.Element : null;

    public ReactionContext(GameObject target, Vector3 position, Vector3 direction)
        : this(null, target, position, direction, null, null, null, true)
    {
    }

    public ReactionContext(
        CharacterUnit sourceUnit,
        GameObject target,
        Vector3 position,
        Vector3 direction,
        ITokenPool tokenPool = null,
        IDeck deck = null,
        IHand hand = null,
        bool isSourceLocal = true)
    {
        SourceUnit = sourceUnit;
        Target = target;
        Position = position;
        Direction = direction;
        TokenPool = tokenPool;
        Deck = deck;
        Hand = hand;
        IsSourceLocal = isSourceLocal;
    }

    public CardEffectContext ToCardEffectContext()
    {
        return new CardEffectContext(SourceUnit, TargetUnit, Position, Direction, TokenPool, Deck, Hand, IsSourceLocal);
    }
}
