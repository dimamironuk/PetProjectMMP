using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "CyberCardGame/Cards/Character Card")]
public class CharacterCardData : CardData
{
    [SerializeField] private ElementData element;
    [SerializeField, Min(1)] private int maxHp = 10;
    [SerializeField] private AbilityData ability;
    [SerializeField, HideInInspector] private List<AbilityData> abilities = new();

    public ElementData Element => element;
    public int MaxHp => maxHp;
    public AbilityData Ability => ability != null ? ability : abilities != null && abilities.Count > 0 ? abilities[0] : null;
    public IReadOnlyList<AbilityData> Abilities => GetSingleAbilityList();
    public AbilityData PrimaryAttackAbility => Ability;
    public bool HasAttackDamage => Ability != null && Ability.HasDamageEffect;

    public int GetMaxHpAtLevel(int level)
    {
        return Mathf.Max(1, maxHp + Mathf.Max(0, level - 1));
    }

    public float GetAttackDamageAtLevel(int level)
    {
        return Ability != null ? Ability.GetDamageAtLevel(level) : 0f;
    }

    private IReadOnlyList<AbilityData> GetSingleAbilityList()
    {
        if (abilities == null)
            abilities = new List<AbilityData>();

        AbilityData current = Ability;
        abilities.Clear();
        if (current != null)
            abilities.Add(current);

        return abilities;
    }

    private void OnValidate()
    {
        if (ability == null && abilities != null && abilities.Count > 0)
            ability = abilities[0];

        if (abilities == null)
            abilities = new List<AbilityData>();

        abilities.Clear();
        if (ability != null)
            abilities.Add(ability);

        maxHp = Mathf.Max(1, maxHp);
    }
}
