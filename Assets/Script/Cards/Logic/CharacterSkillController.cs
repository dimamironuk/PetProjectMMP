using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Zenject;

public class CharacterSkillController : MonoBehaviour
{
    [Inject] private AbilityService abilityService;
    [Inject] private ActiveCharacterController activeCharacterController;
    [InjectOptional] private MatchNetworkController matchController;
    [InjectOptional] private PlayerBoard localBoard;
    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard opponentBoard;

    private CharacterUnit selectedSource;
    private AbilityData selectedAbility;
    private Sequence attackSeq;

    public bool HasSelection => selectedSource != null && selectedAbility != null;

    public void SelectAbility(CharacterUnit source, AbilityData ability)
    {
        SelectAbility(source, ability, 0);
    }

    public void SelectAbility(CharacterUnit source, AbilityData ability, int abilityIndex)
    {
        ResetSelection();

        if (activeCharacterController == null || !activeCharacterController.IsMyTurn || source == null || !source.IsAlive || ability == null)
            return;

        if (localBoard != null && !localBoard.HasUnit(source)) return;
        if (activeCharacterController.LocalActiveUnit != null && activeCharacterController.LocalActiveUnit != source) return;

        selectedSource = source;
        selectedAbility = ability;

        if (ability.TargetType == AbilityTargetType.Self ||
            ability.TargetType == AbilityTargetType.AllAllies ||
            ability.TargetType == AbilityTargetType.AllEnemies)
            ExecuteSelected(null);
    }

    public bool TryExecuteOnTarget(CharacterUnit targetUnit)
    {
        if (!HasSelection || targetUnit == null || !targetUnit.IsAlive) return false;
        return ExecuteSelected(targetUnit);
    }

    public bool TryExecuteWithoutTarget()
    {
        if (!HasSelection) return false;
        if (selectedAbility.TargetType != AbilityTargetType.Self &&
            selectedAbility.TargetType != AbilityTargetType.AllAllies &&
            selectedAbility.TargetType != AbilityTargetType.AllEnemies)
            return false;

        return ExecuteSelected(null);
    }

    public void ResetSelection()
    {
        selectedSource = null;
        selectedAbility = null;
    }

    private bool ExecuteSelected(CharacterUnit selectedTarget)
    {
        if (activeCharacterController == null || !activeCharacterController.IsMyTurn || selectedSource == null || selectedAbility == null)
            return false;

        if (selectedSource != activeCharacterController.LocalActiveUnit && activeCharacterController.LocalActiveUnit != null)
            return false;

        if (!TryResolveTarget(selectedTarget, out bool targetIsAlly, out int targetSlot))
            return false;

        if (!abilityService.CanPay(selectedAbility)) return false;

        bool isNetworked = matchController != null && matchController.IsNetworkReady;
        if (isNetworked)
        {
            if (!matchController.IsLocalPlayersTurn) return false;

            int sourceSlot = localBoard != null ? localBoard.IndexOf(selectedSource) : activeCharacterController.LocalActiveSlot;
            if (sourceSlot < 0 || !abilityService.TryPay(selectedAbility)) return false;

            matchController.RPC_RequestAbility(sourceSlot, targetSlot, 0, targetIsAlly);
            ResetSelection();
            return true;
        }

        List<CharacterUnit> effectTargets = ResolveLocalEffectTargets(selectedTarget);
        bool succeeded = abilityService.TryUseTargets(selectedSource, selectedAbility, effectTargets);
        if (!succeeded) return false;

        AnimateAttack(selectedSource, selectedTarget);
        ResetSelection();
        return true;
    }

    private bool TryResolveTarget(CharacterUnit target, out bool targetIsAlly, out int targetSlot)
    {
        targetIsAlly = true;
        targetSlot = -1;

        switch (selectedAbility.TargetType)
        {
            case AbilityTargetType.Self:
                targetSlot = localBoard != null ? localBoard.IndexOf(selectedSource) : activeCharacterController.LocalActiveSlot;
                return target == null || target == selectedSource;
            case AbilityTargetType.AllAllies:
                return true;
            case AbilityTargetType.AllEnemies:
                targetIsAlly = false;
                return true;
            case AbilityTargetType.AllyActive:
                if (target == null || localBoard == null || !localBoard.HasUnit(target)) return false;
                targetIsAlly = true;
                targetSlot = localBoard.IndexOf(target);
                return targetSlot >= 0;
            case AbilityTargetType.EnemyActive:
            default:
                if (target == null) return false;
                if (opponentBoard != null && !opponentBoard.HasUnit(target)) return false;
                if (localBoard != null && localBoard.HasUnit(target)) return false;
                targetIsAlly = false;
                targetSlot = opponentBoard != null ? opponentBoard.IndexOf(target) : -1;
                return targetSlot >= 0;
        }
    }

    private List<CharacterUnit> ResolveLocalEffectTargets(CharacterUnit selectedTarget)
    {
        List<CharacterUnit> targets = new List<CharacterUnit>();

        switch (selectedAbility.TargetType)
        {
            case AbilityTargetType.Self:
                targets.Add(selectedSource);
                break;
            case AbilityTargetType.AllyActive:
            case AbilityTargetType.EnemyActive:
                if (selectedTarget != null) targets.Add(selectedTarget);
                break;
            case AbilityTargetType.AllAllies:
                AddUnits(localBoard, targets);
                break;
            case AbilityTargetType.AllEnemies:
                AddUnits(opponentBoard, targets);
                break;
        }

        return targets;
    }

    private static void AddUnits(IBoard board, List<CharacterUnit> targetList)
    {
        if (board == null || targetList == null) return;
        foreach (CharacterUnit unit in board.Characters)
        {
            if (unit != null && unit.IsAlive)
                targetList.Add(unit);
        }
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
