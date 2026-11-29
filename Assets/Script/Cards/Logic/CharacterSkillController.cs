using DG.Tweening;
using UnityEngine;
using Zenject;

public class CharacterSkillController : MonoBehaviour
{
    [Inject] private AbilityService abilityService;
    [Inject] private ActiveCharacterController activeCharacterController;

    private CharacterUnit selectedSource;
    private AbilityData selectedAbility;
    private Sequence attackSeq;

    public void SelectAbility(CharacterUnit source, AbilityData ability)
    {
        selectedSource = source;
        selectedAbility = ability;
    }

    public bool TryExecuteOnTarget(CharacterUnit targetUnit)
    {
        if (!activeCharacterController.IsMyTurn) return false;
        if (selectedSource == null || selectedAbility == null || targetUnit == null) return false;

        bool success = abilityService.TryUse(selectedSource, selectedAbility, targetUnit);
        if (!success) return false;

        AnimateAttack(selectedSource, targetUnit);
        ResetSelection();
        return true;
    }

    public void ResetSelection()
    {
        selectedSource = null;
        selectedAbility = null;
    }

    private void AnimateAttack(CharacterUnit attacker, CharacterUnit target)
    {
        if (attacker == null || target == null) return;

        attackSeq?.Kill();
        Vector3 originPos = attacker.transform.position;
        Vector3 targetPos = target.transform.position;

        attackSeq = DOTween.Sequence().SetLink(attacker.gameObject);
        attackSeq.Append(attacker.transform.DOMove(Vector3.Lerp(originPos, targetPos, 0.4f), 0.15f).SetEase(Ease.OutCubic));
        attackSeq.AppendCallback(() =>
        {
            if (target != null)
                target.transform.DOShakePosition(0.3f, 0.3f, 20).SetLink(target.gameObject);
        });
        attackSeq.Append(attacker.transform.DOMove(originPos, 0.2f).SetEase(Ease.InCubic));
    }

    private void OnDestroy()
    {
        attackSeq?.Kill();
    }
}
