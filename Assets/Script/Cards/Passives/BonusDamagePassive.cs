using UnityEngine;

[CreateAssetMenu(fileName = "BonusDamagePassive", menuName = "CyberCardGame/Passives/Bonus Damage")]
public class BonusDamagePassive : PassiveEffect
{
    [SerializeField, Min(0)] private int bonusDamage = 1;

    public int BonusDamage => bonusDamage;

    public override float ModifyOutgoingDamage(float amount)
    {
        return amount + bonusDamage;
    }
}
