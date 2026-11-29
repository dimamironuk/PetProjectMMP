using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

[DefaultExecutionOrder(-100)]
public class SquadSpawner : MonoBehaviour
{
    [Inject] private IBoard board;
    [Inject] private DeckBuildingService deckBuildingService;
    [Inject] private CardCatalog catalog;
    [InjectOptional] private DeckManager deckManager;
    [InjectOptional] private HandManager handManager;
    [InjectOptional] private CardInventoryService inventoryService;

    private IEnumerator Start()
    {
        if (board == null || catalog == null)
            yield break;

        List<CharacterCardData> characters = new List<CharacterCardData>();
        List<CardData> supportCards = new List<CardData>();

        PlayerDeck currentDeck = deckBuildingService != null ? deckBuildingService.CurrentDeck : null;

        if (currentDeck != null)
        {
            if (currentDeck.CharacterCardIds != null)
            {
                for (int i = 0; i < currentDeck.CharacterCardIds.Count && characters.Count < DeckBuildingService.MAX_CHARACTERS; i++)
                {
                    string savedId = currentDeck.CharacterCardIds[i];
                    CardData resolved = deckBuildingService.ResolveCard(savedId);
                    CharacterCardData character = resolved as CharacterCardData;

                    if (character != null && !characters.Contains(character))
                        characters.Add(character);
                    else if (resolved == null)
                        Debug.LogWarning($"[SquadSpawner] Selected deck contains unresolved character ID '{savedId}'. The saved value was preserved.", this);
                }
            }

            if (currentDeck.SupportCardIds != null)
            {
                for (int i = 0; i < currentDeck.SupportCardIds.Count && supportCards.Count < DeckBuildingService.MAX_SUPPORT_CARDS; i++)
                {
                    string savedId = currentDeck.SupportCardIds[i];
                    CardData card = deckBuildingService.ResolveCard(savedId);

                    if (card != null && !(card is CharacterCardData))
                        supportCards.Add(card);
                    else if (card == null)
                        Debug.LogWarning($"[SquadSpawner] Selected deck contains unresolved support card ID '{savedId}'. The saved value was preserved.", this);
                }
            }
        }

        bool hasSavedCharacters = currentDeck != null && currentDeck.CharacterCardIds != null && currentDeck.CharacterCardIds.Count > 0;
        bool hasSavedSupportCards = currentDeck != null && currentDeck.SupportCardIds != null && currentDeck.SupportCardIds.Count > 0;

        if (!hasSavedCharacters && characters.Count == 0)
        {
            foreach (CardData card in catalog.AllCards)
            {
                if (card is CharacterCardData character && characters.Count < DeckBuildingService.MAX_CHARACTERS)
                    characters.Add(character);
            }
        }

        if (!hasSavedSupportCards && supportCards.Count == 0)
        {
            foreach (CardData card in catalog.AllCards)
            {
                if (card != null && !(card is CharacterCardData) && supportCards.Count < DeckBuildingService.MAX_SUPPORT_CARDS)
                    supportCards.Add(card);
            }
        }

        for (int i = 0; i < characters.Count; i++)
        {
            CharacterCardData character = characters[i];
            string cardId = CardInventoryService.GetValidCardId(character);
            UserCardState state = inventoryService != null ? inventoryService.GetCardState(cardId) : null;
            int level = state != null ? Mathf.Max(1, state.Level) : 1;
            board.TryDeploy(character, level);
        }

        if (deckManager != null)
        {
            if (handManager != null)
                handManager.ClearHand();

            deckManager.InitializeFromCards(supportCards);

            if (handManager != null)
            {
                yield return null;
                yield return handManager.DrawRoutine(deckManager, 5);
            }
        }
    }
}
