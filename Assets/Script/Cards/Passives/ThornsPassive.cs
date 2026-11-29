using UnityEngine;

[CreateAssetMenu(fileName = "ThornsPassive", menuName = "CyberCardGame/Passives/Thorns")]
public class ThornsPassive : PassiveEffect
{
    [SerializeField, Min(0)] private int reflectedDamage = 1;

    public int ReflectedDamage => reflectedDamage;

    public override float GetReflectedDamage(float incomingDamage)
    {
        return incomingDamage > 0f ? reflectedDamage : 0f;
    }
}
