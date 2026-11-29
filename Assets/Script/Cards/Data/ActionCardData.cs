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
    public bool HasDamageEffect => effects != null && HasDamage(effects);

    public float GetDamageAtLevel(int level)
    {
        if (effects == null) return 0f;

        float damage = 0f;
        for (int i = 0; i < effects.Count; i++)
        {
            CardEffectData effect = effects[i];
            if (effect != null && effect.IsDamageEffect)
                damage += effect.GetDamageAmount();
        }

        return Mathf.Max(0f, damage);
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
