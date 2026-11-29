using UnityEngine;

[CreateAssetMenu(fileName = "ShieldEffect", menuName = "CyberCardGame/Effects/Shield")]
public class ShieldEffect : ReactionEffect
{
    [SerializeField, Min(0f)] private float shieldAmount = 2f;

    public float ShieldAmount => shieldAmount;
    public override string GetDescriptionAtLevel(int level) => $"Grants {ScalePower(shieldAmount, level):0.##} Shield.";

    public override void Apply(in CardEffectContext context)
    {
        if (context.TargetUnit != null)
            context.TargetUnit.ApplyShield(ScalePower(shieldAmount, context.AbilityLevel));
    }
}
