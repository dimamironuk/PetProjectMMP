using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum AbilityTargetType
{
    EnemyActive,
    AllyActive,
    Self,
    AllAllies,
    AllEnemies
}

[CreateAssetMenu(fileName = "NewAbility", menuName = "CyberCardGame/Cards/Ability")]
public class AbilityData : ScriptableObject
{
    [SerializeField] private string abilityName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private CardCost cost;
    [SerializeField] private AbilityTargetType targetType = AbilityTargetType.EnemyActive;
    [SerializeField] private List<CardEffectData> effects = new();

    public string AbilityName => string.IsNullOrWhiteSpace(abilityName) ? name : abilityName;
    public string Description => description;
    public CardCost Cost => cost;
    public AbilityTargetType TargetType => targetType;
    public IReadOnlyList<CardEffectData> Effects => effects;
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

        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < effects.Count; i++)
        {
            CardEffectData effect = effects[i];
            if (effect == null) continue;

            string summary = effect.GetDescriptionAtLevel(level);
            if (string.IsNullOrWhiteSpace(summary)) continue;
            if (builder.Length > 0) builder.Append('\n');
            builder.Append("• ").Append(summary);
        }

        return builder.ToString();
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
