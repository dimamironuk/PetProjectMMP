using UnityEngine;

[CreateAssetMenu(fileName = "DrawCardsEffect", menuName = "CyberCardGame/Effects/Draw Cards")]
public class DrawCardsEffect : ReactionEffect
{
    [SerializeField, Min(1)] private int count = 2;

    public int Count => count;
    public override string GetDescriptionAtLevel(int level) => $"Draw {count} card(s).";

    public override void Apply(in CardEffectContext context)
    {
        if (!context.IsSourceLocal || context.Deck == null || context.Hand == null) return;
        context.Hand.DrawCards(context.Deck, count);
    }
}
