using UnityEngine;

public abstract class ReactionEffect : CardEffectData
{
}

[CreateAssetMenu(fileName = "DamageEffect", menuName = "CyberCardGame/Effects/Damage")]
public class DamageEffect : ReactionEffect
{
    [SerializeField, Min(0f)] private float damageAmount = 2f;

    public float DamageAmount => damageAmount;
    public override bool IsDamageEffect => true;
    public override float GetDamageAmount() => damageAmount;
    public override float GetDamageAmountAtLevel(int level) => ScalePower(damageAmount, level);
    public override string GetDescriptionAtLevel(int level) => $"Deals {ScalePower(damageAmount, level):0.##} damage.";

    public override void Apply(in CardEffectContext context)
    {
        if (context.TargetUnit == null || !context.TargetUnit.IsAlive) return;

        float scaledDamage = ScalePower(damageAmount, context.AbilityLevel);
        float amount = context.SourceUnit != null
            ? context.SourceUnit.CalculateOutgoingDamage(scaledDamage)
            : scaledDamage;

        context.TargetUnit.TakeDamage(amount, context.SourceUnit);
    }
}
