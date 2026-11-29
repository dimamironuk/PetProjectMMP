using UnityEngine;

public abstract class CardEffectData : ScriptableObject
{
    [SerializeField, Range(0f, 0.5f)] private float powerGrowthPerLevel = 0.15f;

    public virtual bool IsDamageEffect => false;
    public virtual float GetDamageAmount() => 0f;
    public virtual float GetDamageAmountAtLevel(int level) => GetDamageAmount();
    public virtual string GetDescriptionAtLevel(int level) => string.Empty;

    public float ScalePower(float baseValue, int level)
    {
        int effectiveLevel = Mathf.Max(1, level);
        float multiplier = 1f + Mathf.Max(0f, powerGrowthPerLevel) * (effectiveLevel - 1);
        return Mathf.Max(0f, baseValue * multiplier);
    }

    public abstract void Apply(in CardEffectContext context);

    public void Apply(in ReactionContext context)
    {
        CardEffectContext converted = context.ToCardEffectContext();
        Apply(converted);
    }
}
