using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Zenject;

public class ActionCardHandler : CardPlayHandler<ActionCardData>
{
    private readonly IBoard localBoard;

    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard opponentBoard;
    [InjectOptional] private ITokenPool tokenPool;
    [InjectOptional] private IDeck deck;
    [InjectOptional] private IHand hand;
    [InjectOptional] private ActiveCharacterController activeCharacterController;

    public ActionCardHandler(IBoard localBoard)
    {
        this.localBoard = localBoard;
    }

    protected override bool CanPlayCard(ActionCardData card, PlayTarget target)
    {
        if (card == null || localBoard == null) return false;

        switch (card.TargetType)
        {
            case CardTargetType.SingleAlly:
                return target.Unit != null && target.Unit.IsAlive && localBoard.HasUnit(target.Unit);
            case CardTargetType.AllAllies:
                return HasLivingUnit(localBoard);
            case CardTargetType.SingleEnemy:
                return target.Unit != null && target.Unit.IsAlive && !localBoard.HasUnit(target.Unit);
            case CardTargetType.AllEnemies:
                return HasLivingUnit(opponentBoard);
            case CardTargetType.NoTarget:
            case CardTargetType.Self:
            case CardTargetType.ActiveAlly:
                return GetActiveSource() != null;
            default:
                return false;
        }
    }

    protected override void PlayCard(ActionCardData card, PlayTarget target)
    {
        CharacterUnit source = GetActiveSource();
        ApplyNetworked(card, source, target.Unit, localBoard, opponentBoard, true, tokenPool, deck, hand);
    }

    public static void ApplyNetworked(
        ActionCardData card,
        CharacterUnit source,
        CharacterUnit selectedTarget,
        IBoard sourceBoard,
        IBoard otherBoard,
        bool sourceIsLocal,
        ITokenPool tokenPool,
        IDeck deck,
        IHand hand)
    {
        if (card == null || card.Effects == null) return;

        List<CharacterUnit> targets = new List<CharacterUnit>();
        bool applyWithoutTarget = false;

        switch (card.TargetType)
        {
            case CardTargetType.SingleAlly:
                if (selectedTarget != null && selectedTarget.IsAlive && sourceBoard != null && sourceBoard.HasUnit(selectedTarget))
                    targets.Add(selectedTarget);
                break;
            case CardTargetType.AllAllies:
                AddLivingUnits(sourceBoard, targets);
                break;
            case CardTargetType.SingleEnemy:
                if (selectedTarget != null && selectedTarget.IsAlive && (otherBoard == null || otherBoard.HasUnit(selectedTarget)))
                    targets.Add(selectedTarget);
                break;
            case CardTargetType.AllEnemies:
                AddLivingUnits(otherBoard, targets);
                break;
            case CardTargetType.Self:
            case CardTargetType.ActiveAlly:
                if (source != null && source.IsAlive) targets.Add(source);
                break;
            case CardTargetType.NoTarget:
                applyWithoutTarget = true;
                break;
        }

        if (applyWithoutTarget)
        {
            CardEffectContext context = new CardEffectContext(
                source,
                null,
                source != null ? source.transform.position : Vector3.zero,
                source != null ? source.transform.forward : Vector3.forward,
                tokenPool,
                deck,
                hand,
                sourceIsLocal);
            ApplyEffects(card, context);
            return;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            CharacterUnit target = targets[i];
            if (target == null || !target.IsAlive) continue;

            Vector3 direction = source != null
                ? target.transform.position - source.transform.position
                : target.transform.forward;

            CardEffectContext context = new CardEffectContext(
                source,
                target,
                target.transform.position,
                direction,
                tokenPool,
                deck,
                hand,
                sourceIsLocal);

            ApplyEffects(card, context);
            if (card.HasDamageEffect)
            {
                target.transform.DOKill(true);
                target.transform.DOShakePosition(0.35f, 0.25f, 20);
            }
        }
    }

    private static void ApplyEffects(ActionCardData card, in CardEffectContext context)
    {
        if (card.Effects == null) return;

        for (int i = 0; i < card.Effects.Count; i++)
            card.Effects[i]?.Apply(context);
    }

    private CharacterUnit GetActiveSource()
    {
        if (activeCharacterController != null && activeCharacterController.LocalActiveUnit != null)
            return activeCharacterController.LocalActiveUnit;

        return GetFirstLivingUnit(localBoard);
    }

    private static bool HasLivingUnit(IBoard board)
    {
        if (board == null) return false;
        foreach (CharacterUnit unit in board.Characters)
        {
            if (unit != null && unit.IsAlive) return true;
        }

        return false;
    }

    private static CharacterUnit GetFirstLivingUnit(IBoard board)
    {
        if (board == null) return null;
        foreach (CharacterUnit unit in board.Characters)
        {
            if (unit != null && unit.IsAlive) return unit;
        }

        return null;
    }

    private static void AddLivingUnits(IBoard board, List<CharacterUnit> targets)
    {
        if (board == null || targets == null) return;
        foreach (CharacterUnit unit in board.Characters)
        {
            if (unit != null && unit.IsAlive) targets.Add(unit);
        }
    }
}
