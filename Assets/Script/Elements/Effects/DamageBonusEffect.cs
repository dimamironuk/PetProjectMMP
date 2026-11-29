using UnityEngine;

[CreateAssetMenu(fileName = "DamageBonusEffect", menuName = "CyberCardGame/Effects/Damage Bonus")]
public class DamageBonusEffect : ReactionEffect
{
    [SerializeField, Min(0f)] private float bonusDamage = 1f;
    [SerializeField, Min(1)] private int durationRounds = 2;

    public float BonusDamage => bonusDamage;
    public int DurationRounds => durationRounds;
    public override string GetDescriptionAtLevel(int level) => $"Adds {ScalePower(bonusDamage, level):0.##} damage to attacks for {durationRounds} round(s).";

    public override void Apply(in CardEffectContext context)
    {
        if (context.TargetUnit != null)
            context.TargetUnit.ApplyDamageBonus(ScalePower(bonusDamage, context.AbilityLevel), durationRounds);
    }
}
