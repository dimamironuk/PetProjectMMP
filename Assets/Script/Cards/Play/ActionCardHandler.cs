using DG.Tweening;
using UnityEngine;

public class ActionCardHandler : CardPlayHandler<ActionCardData>
{
    private readonly IBoard localBoard;

    public ActionCardHandler(IBoard localBoard)
    {
        this.localBoard = localBoard;
    }

    protected override bool CanPlayCard(ActionCardData card, PlayTarget target)
    {
        switch (card.TargetType)
        {
            case CardTargetType.SingleAlly:
                return IsOwnAliveUnit(target.Unit);

            case CardTargetType.AllAllies:
                foreach (var _ in localBoard.Characters) return true;
                return false;

            case CardTargetType.SingleEnemy:
                return target.Unit != null && target.Unit.IsAlive && !localBoard.HasUnit(target.Unit);

            case CardTargetType.AllEnemies:
                return true;

            default:
                return false;
        }
    }

    protected override void PlayCard(ActionCardData card, PlayTarget target)
    {
        if (card.TargetType == CardTargetType.AllAllies)
        {
            foreach (var unit in localBoard.Characters)
                ApplyEffects(card, unit);
            return;
        }

        if (target.Unit != null && target.Unit.IsAlive)
        {
            ApplyEffects(card, target.Unit);
        }
    }

    private bool IsOwnAliveUnit(CharacterUnit unit)
        => unit != null && unit.IsAlive && localBoard.HasUnit(unit);

    private static void ApplyEffects(ActionCardData card, CharacterUnit unit)
    {
        if (unit == null || card.Effects == null) return;

        var context = new ReactionContext(unit.gameObject, unit.transform.position, unit.transform.forward);

        foreach (var effect in card.Effects)
            if (effect != null) effect.Apply(context);

        AnimateHit(unit);
    }

    private static void AnimateHit(CharacterUnit unit)
    {
        if (unit == null) return;
        unit.transform.DOKill(true);
        unit.transform.DOShakePosition(0.35f, 0.25f, 20);
    }
}