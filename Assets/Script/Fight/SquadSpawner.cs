using System.Collections.Generic;
using UnityEngine;
using Zenject;

[DefaultExecutionOrder(-100)]
public class SquadSpawner : MonoBehaviour
{
    [Inject] private IBoard board;
    [Inject] private DeckBuildingService deckBuildingService;
    [Inject] private CardCatalog catalog;

    private void Start()
    {
        if (board == null || catalog == null) return;

        List<string> charactersToSpawn = new List<string>();
        List<string> supportCardsToSpawn = new List<string>();

        var currentDeck = deckBuildingService?.CurrentDeck;
        if (currentDeck != null)
        {
            if (currentDeck.CharacterCardIds != null)
                charactersToSpawn.AddRange(currentDeck.CharacterCardIds);

            if (currentDeck.SupportCardIds != null)
                supportCardsToSpawn.AddRange(currentDeck.SupportCardIds);
        }

        if (charactersToSpawn.Count == 0 && catalog.AllCards != null)
        {
            foreach (var card in catalog.AllCards)
            {
                if (card is CharacterCardData && charactersToSpawn.Count < DeckBuildingService.MAX_CHARACTERS)
                {
                    charactersToSpawn.Add(card.CardId);
                }
            }
        }

        if (supportCardsToSpawn.Count == 0 && catalog.AllCards != null)
        {
            foreach (var card in catalog.AllCards)
            {
                if (!(card is CharacterCardData) && card != null && supportCardsToSpawn.Count < DeckBuildingService.MAX_SUPPORT_CARDS)
                {
                    supportCardsToSpawn.Add(card.CardId);
                }
            }
        }

        foreach (string charId in charactersToSpawn)
        {
            CharacterCardData character = catalog.GetCharacterById(charId);
            if (character != null)
            {
                if (!board.TryDeploy(character)) break;
            }
        }
    }
}