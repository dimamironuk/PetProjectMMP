using System;
using System.Collections.Generic;

[Serializable]
public class UserCardState
{
    public string CardId;
    public int Level = 1;
    public int Copies = 0;
}

[Serializable]
public class PlayerDeck
{
    public string DeckName = "DECK 1";
    public List<string> CharacterCardIds = new List<string>();
    public List<string> SupportCardIds = new List<string>();  

    public int TotalCardsCount => CharacterCardIds.Count + SupportCardIds.Count;
}

[Serializable]
public class ElementResourceState
{
    public string ElementId;
    public int Amount;
}

[Serializable]
public class UserInventorySaveData
{
    public List<UserCardState> OwnedCards = new List<UserCardState>();
    public List<PlayerDeck> Decks = new List<PlayerDeck>();
    public List<ElementResourceState> ElementResources = new List<ElementResourceState>();
    public int SelectedDeckIndex = 0;
    public int Gold = 0;
}