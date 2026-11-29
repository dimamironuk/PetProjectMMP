using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "CyberCardGame/Cards/Character Card")]
public class CharacterCardData : CardData
{
    [SerializeField] private ElementData element;
    [SerializeField, Min(1)] private int maxHp = 10;
    [SerializeField] private List<AbilityData> abilities = new();

    public ElementData Element => element;
    public int MaxHp => maxHp;
    public IReadOnlyList<AbilityData> Abilities => abilities;
    public AbilityData PrimaryAttackAbility => abilities != null && abilities.Count > 0 ? abilities[0] : null;
    public bool HasAttackDamage => PrimaryAttackAbility != null && PrimaryAttackAbility.HasDamageEffect;

    public float GetAttackDamageAtLevel(int level)
    {
        return PrimaryAttackAbility != null ? PrimaryAttackAbility.GetDamageAtLevel(level) : 0f;
    }
}
