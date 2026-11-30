using UnityEngine;

[CreateAssetMenu(fileName = "DamageOverTimeEffect", menuName = "CyberCardGame/Effects/Damage Over Time")]
public class DamageOverTimeEffect : ReactionEffect
{
    [SerializeField, Min(0f)] private float damagePerRound = 1f;
    [SerializeField, Min(1)] private int durationRounds = 2;

    public float DamagePerRound => damagePerRound;
    public int DurationRounds => durationRounds;
    public override bool IsDamageEffect => true;
    public override float GetDamageAmount() => damagePerRound * durationRounds;
    public override float GetDamageAmountAtLevel(int level) => ScalePower(damagePerRound, level) * durationRounds;
    public override string GetDescriptionAtLevel(int level) => durationRounds <= 1
        ? $"Deals {ScalePower(damagePerRound, level):0.##} damage immediately."
        : $"Deals {ScalePower(damagePerRound, level):0.##} damage immediately and at the start of the next {durationRounds - 1} round(s).";

    public override void Apply(in CardEffectContext context)
    {
        if (context.TargetUnit != null)
            context.TargetUnit.ApplyDamageOverTime(ScalePower(damagePerRound, context.AbilityLevel), durationRounds, context.SourceUnit);
    }
}
