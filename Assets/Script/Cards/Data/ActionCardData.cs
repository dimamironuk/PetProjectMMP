using System.Collections.Generic;
using UnityEngine;

public enum CardTargetType
{
    SingleAlly,
    AllAllies,
    SingleEnemy,
    AllEnemies
}

[CreateAssetMenu(fileName = "NewActionCard", menuName = "CyberCardGame/Cards/Action Card")]
public class ActionCardData : CardData
{
    [SerializeField] private CardTargetType targetType = CardTargetType.SingleAlly;
    [SerializeField] private List<ReactionEffect> effects = new();

    public CardTargetType TargetType => targetType;
    public IReadOnlyList<ReactionEffect> Effects => effects;
    public bool HasDamageEffect => effects != null && HasDamage(effects);

    public float GetDamageAtLevel(int level)
    {
        if (effects == null) return 0f;

        float damage = 0f;
        for (int i = 0; i < effects.Count; i++)
        {
            ReactionEffect effect = effects[i];
            if (effect != null && effect.IsDamageEffect)
                damage += effect.GetDamageAmount();
        }

        return Mathf.Max(0f, damage);
    }

    private static bool HasDamage(IReadOnlyList<ReactionEffect> source)
    {
        for (int i = 0; i < source.Count; i++)
        {
            if (source[i] != null && source[i].IsDamageEffect)
                return true;
        }

        return false;
    }
}
