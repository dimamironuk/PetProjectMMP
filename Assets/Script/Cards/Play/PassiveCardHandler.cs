public class PassiveCardHandler : CardPlayHandler<PassiveCardData>
{
    private readonly IBoard board;

    public PassiveCardHandler(IBoard board)
    {
        this.board = board;
    }

    protected override bool CanPlayCard(PassiveCardData card, PlayTarget target)
    {
        return card != null && target.Unit != null && target.Unit.IsAlive &&
               target.Unit.CanAttachPassiveCard(card) && board != null && board.HasUnit(target.Unit);
    }

    protected override void PlayCard(PassiveCardData card, PlayTarget target)
    {
        ApplyNetworked(card, target.Unit);
    }

    public static void ApplyNetworked(PassiveCardData card, CharacterUnit target)
    {
        if (card == null || target == null || !target.IsAlive) return;
        target.TryAttachPassive(card);
    }
}
