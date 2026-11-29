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
    public override string GetDescriptionAtLevel(int level) => $"Deals {ScalePower(damagePerRound, level):0.##} damage per round for {durationRounds} round(s).";

    public override void Apply(in CardEffectContext context)
    {
        if (context.TargetUnit != null)
            context.TargetUnit.ApplyDamageOverTime(ScalePower(damagePerRound, context.AbilityLevel), durationRounds, context.SourceUnit);
    }
}
