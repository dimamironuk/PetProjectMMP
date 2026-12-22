using UnityEngine;

public static class CardLevels
{
    public const int MaxBattleLevel = 50;

    public static int GetLevel(IPlayerDataService playerData, CardData card)
    {
        if (playerData == null || card == null || playerData.Data == null || playerData.Data.OwnedCards == null)
            return 1;

        string cardId = !string.IsNullOrEmpty(card.CardId) ? card.CardId : card.name;
        int level = 1;
        foreach (UserCardState state in playerData.Data.OwnedCards)
        {
            if (state != null && state.CardId == cardId)
                level = Mathf.Max(level, state.Level);
        }

        return Clamp(level);
    }

    public static int Clamp(int level) => Mathf.Clamp(level, 1, MaxBattleLevel);
}
