using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewAbility", menuName = "CyberCardGame/Cards/Ability")]
public class AbilityData : ScriptableObject
{
    [SerializeField] private string abilityName;
    [SerializeField] private Sprite icon;
    [SerializeField, TextArea] private string description;
    [SerializeField] private CardCost cost;
    [SerializeField] private ElementData appliedElement;
    [SerializeField] private List<ReactionEffect> effects = new();

    public string AbilityName => abilityName;
    public Sprite Icon => icon;
    public string Description => description;
    public CardCost Cost => cost;
    public ElementData AppliedElement => appliedElement;
    public IReadOnlyList<ReactionEffect> Effects => effects;
    public bool HasDamageEffect => effects != null && HasDamage(effects);

    public float GetDamageAtLevel(int level)
    {
        return GetDamageAmount();
    }

    public float GetDamageAmount()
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
