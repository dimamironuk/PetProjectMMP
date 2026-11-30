using System.Collections.Generic;
using UnityEngine;

public enum CardTargetType
{
    SingleAlly,
    AllAllies,
    SingleEnemy,
    AllEnemies,
    NoTarget,
    Self,
    ActiveAlly
}

[CreateAssetMenu(fileName = "NewActionCard", menuName = "CyberCardGame/Cards/Action Card")]
public class ActionCardData : CardData
{
    [SerializeField] private CardTargetType targetType = CardTargetType.SingleAlly;
    [SerializeField] private List<CardEffectData> effects = new();

    public CardTargetType TargetType => targetType;
    public IReadOnlyList<CardEffectData> Effects => effects;
    public bool HasEffects => effects != null && effects.Exists(effect => effect != null);
    public bool HasDamageEffect => effects != null && HasDamage(effects);

    public float GetDamageAtLevel(int level)
    {
        if (effects == null) return 0f;

        float damage = 0f;
        for (int i = 0; i < effects.Count; i++)
        {
            CardEffectData effect = effects[i];
            if (effect != null && effect.IsDamageEffect)
                damage += effect.GetDamageAmountAtLevel(level);
        }

        return Mathf.Max(0f, damage);
    }

    public string GetEffectSummaryAtLevel(int level)
    {
        if (effects == null || effects.Count == 0) return string.Empty;

        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        for (int i = 0; i < effects.Count; i++)
        {
            CardEffectData effect = effects[i];
            if (effect == null) continue;

            string summary = effect.GetDescriptionAtLevel(level);
            if (string.IsNullOrWhiteSpace(summary)) continue;
            if (builder.Length > 0) builder.Append('\n');
            builder.Append("• ").Append(summary.Trim());
        }

        return builder.ToString();
    }

    private void OnValidate()
    {
        effects ??= new List<CardEffectData>();
    }

    private static bool HasDamage(IReadOnlyList<CardEffectData> source)
    {
        for (int i = 0; i < source.Count; i++)
        {
            if (source[i] != null && source[i].IsDamageEffect)
                return true;
        }

        return false;
    }
}
