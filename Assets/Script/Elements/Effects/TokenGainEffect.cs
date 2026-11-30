using UnityEngine;

[CreateAssetMenu(fileName = "TokenGainEffect", menuName = "CyberCardGame/Effects/Gain Tokens")]
public class TokenGainEffect : ReactionEffect
{
    [SerializeField, Min(0)] private int amount = 2;
    [SerializeField] private bool useSourceElement = true;

    public int Amount => amount;
    public override string GetDescriptionAtLevel(int level) => useSourceElement
        ? $"Gain {amount} token(s) matching your active character's element."
        : $"Gain {amount} token(s).";

    public override void Apply(in CardEffectContext context)
    {
        if (!context.IsSourceLocal || context.TokenPool == null || amount <= 0) return;

        ElementData element = useSourceElement
            ? context.SourceElement
            : context.TargetUnit != null && context.TargetUnit.Data != null ? context.TargetUnit.Data.Element : null;

        if (element != null)
            context.TokenPool.AddTokens(element, amount);
        else
            context.TokenPool.AddRandomTokens(amount);
    }
}
