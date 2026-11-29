using UnityEngine;

[CreateAssetMenu(menuName = "CyberCardGame/Passives/Regen")]
public class RegenPassive : PassiveEffect
{
    [SerializeField, Min(0f)] private float healPerRound = 1f;

    public override void OnRoundStart(CharacterUnit owner)
    {
        if (owner != null) owner.Heal(healPerRound);
    }
}
