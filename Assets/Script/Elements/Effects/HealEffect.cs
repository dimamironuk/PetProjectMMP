using UnityEngine;

[CreateAssetMenu(menuName = "CyberCardGame/Effects/Heal")]
public class HealEffect : ReactionEffect
{
    [SerializeField, Min(0f)] private float healAmount = 3f;

    public float HealAmount => healAmount;
    public override string GetDescriptionAtLevel(int level) => $"Restores {ScalePower(healAmount, level):0.##} HP.";

    public override void Apply(in CardEffectContext context)
    {
        if (context.TargetUnit != null)
            context.TargetUnit.Heal(ScalePower(healAmount, context.AbilityLevel));
    }
}
