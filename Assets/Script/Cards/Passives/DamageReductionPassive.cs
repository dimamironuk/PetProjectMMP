using UnityEngine;

[CreateAssetMenu(menuName = "CyberCardGame/Passives/Damage Reduction")]
public class DamageReductionPassive : PassiveEffect
{
    [SerializeField, HideInInspector] private float reduction = 0.25f;
    [SerializeField, Min(0f)] private float damageReduction = 1f;

    public float DamageReduction => damageReduction;

    public override float ModifyIncomingDamage(float amount)
    {
        return Mathf.Max(0f, amount - damageReduction);
    }
}
