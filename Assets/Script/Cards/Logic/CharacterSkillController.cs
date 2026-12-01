using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CharacterSkillController : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float activationLockSeconds = 0.6f;

    [Inject] private AbilityService abilityService;
    [Inject] private ActiveCharacterController activeCharacterController;
    [InjectOptional] private MatchNetworkController matchController;
    [InjectOptional] private PlayerBoard localBoard;
    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard opponentBoard;

    private CharacterUnit selectedSource;
    private AbilityData selectedAbility;
    private float lockedUntil;

    public bool HasSelection => selectedSource != null && selectedAbility != null;

    private PlayerBoard LocalBoard
    {
        get
        {
            if (localBoard == null)
                localBoard = BoardLocator.ResolveLocal(null);

            return localBoard;
        }
    }

    private PlayerBoard OpponentBoard
    {
        get
        {
            if (opponentBoard == null)
                opponentBoard = BoardLocator.ResolveOpponent(null, LocalBoard);

            return opponentBoard;
        }
    }

    public bool CanActivate(CharacterUnit source, AbilityData ability)
    {
        if (source == null || !source.IsAlive || ability == null || abilityService == null)
            return false;

        if (Time.unscaledTime < lockedUntil)
            return false;

        if (activeCharacterController == null || !activeCharacterController.IsMyTurn)
            return false;

        if (activeCharacterController.LocalActiveUnit != source)
            return false;

        PlayerBoard board = LocalBoard;
        if (board != null && !board.HasUnit(source))
            return false;

        if (!abilityService.CanPay(ability))
            return false;

        return ability.TargetType != AbilityTargetType.EnemyActive || ResolveEnemyTarget() != null;
    }

    public bool TryActivate(CharacterUnit source, AbilityData ability)
    {
        ResetSelection();

        if (!CanActivate(source, ability))
            return false;

        selectedSource = source;
        selectedAbility = ability;

        bool executed = ExecuteSelected(ResolveAutoTarget());
        if (!executed)
            ResetSelection();

        return executed;
    }

    public void SelectAbility(CharacterUnit source, AbilityData ability)
    {
        SelectAbility(source, ability, 0);
    }

    public void SelectAbility(CharacterUnit source, AbilityData ability, int abilityIndex)
    {
        ResetSelection();

        if (activeCharacterController == null || !activeCharacterController.IsMyTurn || source == null || !source.IsAlive || ability == null)
            return;

        if (LocalBoard != null && !LocalBoard.HasUnit(source)) return;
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

    private CharacterUnit ResolveAutoTarget()
    {
        switch (selectedAbility.TargetType)
        {
            case AbilityTargetType.Self:
            case AbilityTargetType.AllyActive:
                return selectedSource;
            case AbilityTargetType.EnemyActive:
                return ResolveEnemyTarget();
            default:
                return null;
        }
    }

    private CharacterUnit ResolveEnemyTarget()
    {
        PlayerBoard board = OpponentBoard;
        if (board == null) return null;

        CharacterUnit active = activeCharacterController != null ? activeCharacterController.OpponentActiveUnit : null;
        if (active != null && active.IsAlive && board.HasUnit(active))
            return active;

        foreach (CharacterUnit unit in board.Characters)
        {
            if (unit != null && unit.IsAlive)
                return unit;
        }

        return null;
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

            int sourceSlot = LocalBoard != null ? LocalBoard.IndexOf(selectedSource) : activeCharacterController.LocalActiveSlot;
            if (sourceSlot < 0) return false;

            lockedUntil = Time.unscaledTime + activationLockSeconds;
            matchController.RPC_RequestAbility(sourceSlot, targetSlot, 0, targetIsAlly);
            ResetSelection();
            return true;
        }

        List<CharacterUnit> effectTargets = ResolveLocalEffectTargets(selectedTarget);
        CharacterUnit source = selectedSource;
        AbilityData ability = selectedAbility;
        if (effectTargets.Count == 0 && ability.TargetType != AbilityTargetType.Self)
            return false;

        ResetSelection();
        lockedUntil = Time.unscaledTime + activationLockSeconds;
        abilityService.TryUseTargets(source, ability, effectTargets, null, LocalBoard, OpponentBoard);

        if (source != null && source.IsAlive && source.TryGetComponent<CharacterUnitView>(out CharacterUnitView sourceView))
            sourceView.PlayAttackAnimation();

        return true;
    }

    private bool TryResolveTarget(CharacterUnit target, out bool targetIsAlly, out int targetSlot)
    {
        targetIsAlly = true;
        targetSlot = -1;

        PlayerBoard ownBoard = LocalBoard;
        PlayerBoard enemyBoard = OpponentBoard;

        switch (selectedAbility.TargetType)
        {
            case AbilityTargetType.Self:
                targetSlot = ownBoard != null ? ownBoard.IndexOf(selectedSource) : activeCharacterController.LocalActiveSlot;
                return target == null || target == selectedSource;
            case AbilityTargetType.AllAllies:
                return true;
            case AbilityTargetType.AllEnemies:
                targetIsAlly = false;
                return true;
            case AbilityTargetType.AllyActive:
                if (target == null || ownBoard == null || !ownBoard.HasUnit(target)) return false;
                targetIsAlly = true;
                targetSlot = ownBoard.IndexOf(target);
                return targetSlot >= 0;
            case AbilityTargetType.EnemyActive:
            default:
                if (target == null) return false;
                if (enemyBoard != null && !enemyBoard.HasUnit(target)) return false;
                if (ownBoard != null && ownBoard.HasUnit(target)) return false;
                targetIsAlly = false;
                targetSlot = enemyBoard != null ? enemyBoard.IndexOf(target) : -1;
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
                AddUnits(LocalBoard, targets);
                break;
            case AbilityTargetType.AllEnemies:
                AddUnits(OpponentBoard, targets);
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

    private void OnDestroy()
    {
        ResetSelection();
    }
}
