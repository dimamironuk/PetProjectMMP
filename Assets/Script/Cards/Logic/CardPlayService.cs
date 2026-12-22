using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Zenject;

public enum PlayRejectReason
{
    NotEnoughTokens,
    InvalidTarget
}

public class CardPlayService
{
    private readonly ITokenPool tokens;
    private readonly IDeck deck;
    private readonly IHand hand;
    private readonly List<ICardPlayHandler> handlers;

    [InjectOptional] private MatchNetworkController matchController;
    [InjectOptional] private IPlayerDataService playerData;

    public event Action<CardData> CardPlayed;
    public event Action<CardData, PlayRejectReason> PlayRejected;

    public CardPlayService(ITokenPool tokens, IDeck deck, IHand hand, List<ICardPlayHandler> handlers)
    {
        this.tokens = tokens;
        this.deck = deck;
        this.hand = hand;
        this.handlers = handlers ?? new List<ICardPlayHandler>();
    }

    public bool TryPlay(CardUI cardUI, PlayTarget target)
    {
        if (cardUI == null) return false;

        CardData card = cardUI.CardData;
        if (card == null) return false;

        ICardPlayHandler handler = handlers.Find(h => h != null && h.CanHandle(card));
        if (handler == null)
        {
            Debug.LogWarning($"[CardPlay] No play handler is registered for '{card.CardName}'.");
            return Reject(card, PlayRejectReason.InvalidTarget);
        }

        if (!handler.CanPlay(card, target))
        {
            Debug.LogWarning($"[CardPlay] '{card.CardName}' rejected: invalid target or no living source character. Target unit: {target.Unit}, slot: {target.Slot}.");
            return Reject(card, PlayRejectReason.InvalidTarget);
        }

        if (matchController != null && matchController.IsNetworkReady && !matchController.IsLocalPlayersTurn)
        {
            Debug.LogWarning($"[CardPlay] '{card.CardName}' rejected: it is not the local player's turn.");
            return Reject(card, PlayRejectReason.InvalidTarget);
        }

        if (tokens == null || !tokens.TryPay(card.Cost))
        {
            Debug.LogWarning($"[CardPlay] '{card.CardName}' rejected: not enough tokens for its cost.");
            return Reject(card, PlayRejectReason.NotEnoughTokens);
        }

        bool sentThroughNetwork = false;
        if (matchController != null && matchController.IsNetworkReady && (card is ActionCardData || card is PassiveCardData))
        {
            bool targetIsAlly = target.IsAlly;
            if (card is ActionCardData actionCard)
            {
                if (actionCard.TargetType == CardTargetType.SingleEnemy || actionCard.TargetType == CardTargetType.AllEnemies)
                    targetIsAlly = false;
                else if (actionCard.TargetType == CardTargetType.NoTarget || actionCard.TargetType == CardTargetType.Self || actionCard.TargetType == CardTargetType.ActiveAlly || actionCard.TargetType == CardTargetType.AllAllies)
                    targetIsAlly = true;
            }

            string cardId = !string.IsNullOrEmpty(card.CardId) ? card.CardId : card.name;
            int cardLevel = CardLevels.GetLevel(playerData, card);
            matchController.RPC_RequestPlayCard(new NetworkString<_64>(cardId), target.TargetSlot, targetIsAlly, cardLevel);
            sentThroughNetwork = true;
        }

        if (!sentThroughNetwork)
            handler.Play(card, target);

        hand.Remove(cardUI);
        if (handler.DiscardAfterPlay) deck.Discard(card);

        CardPlayed?.Invoke(card);
        return true;
    }

    private bool Reject(CardData card, PlayRejectReason reason)
    {
        PlayRejected?.Invoke(card, reason);
        return false;
    }
}
