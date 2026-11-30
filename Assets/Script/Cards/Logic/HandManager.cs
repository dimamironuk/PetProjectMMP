using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

public class HandManager : MonoBehaviour, IHand
{
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Transform handContainer;
    [SerializeField] private Transform deckSpawnPoint;
    [SerializeField, Min(1)] private int maxHandSize = 7;
    [SerializeField, Min(0f)] private float drawInterval = 0.15f;

    [Inject] private DiContainer container;

    private readonly List<CardUI> cards = new();
    private WaitForSeconds drawWait;

    public bool HasSpace => cards.Count < maxHandSize;
    public int CardCount => cards.Count;

    public void Add(CardData data)
    {
        if (data == null || cardPrefab == null || handContainer == null || !HasSpace) return;

        GameObject obj = container != null
            ? container.InstantiatePrefab(cardPrefab, handContainer)
            : Instantiate(cardPrefab, handContainer);

        if (!obj.TryGetComponent<CardUI>(out var ui))
        {
            Debug.LogError("[HandManager] Card prefab is missing CardUI on its root object.", obj);
            Destroy(obj);
            return;
        }

        CardDragHandler dragHandler = obj.GetComponent<CardDragHandler>();
        if (dragHandler == null)
        {
            dragHandler = obj.AddComponent<CardDragHandler>();
            if (container != null)
                container.Inject(dragHandler);
        }

        CanvasGroup canvasGroup = obj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = obj.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        LayoutElement layoutElement = obj.GetComponent<LayoutElement>();
        if (layoutElement == null)
            layoutElement = obj.AddComponent<LayoutElement>();

        Graphic[] graphics = obj.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
            graphics[i].raycastTarget = true;

        Canvas cardCanvas = obj.GetComponentInParent<Canvas>();
        if (cardCanvas != null && cardCanvas.rootCanvas.GetComponent<GraphicRaycaster>() == null)
            cardCanvas.rootCanvas.gameObject.AddComponent<GraphicRaycaster>();

        if (EventSystem.current == null)
            Debug.LogError("[HandManager] EventSystem is missing. Card drag input cannot work without an EventSystem and an input module.", this);

        ui.Setup(data);
        ui.AnimateSpawn(deckSpawnPoint != null ? deckSpawnPoint.position : handContainer.position);
        cards.Add(ui);
    }

    public void Remove(CardUI card)
    {
        if (card == null || !cards.Remove(card)) return;
        Destroy(card.gameObject);
    }

    public void DrawCards(IDeck deck, int count)
    {
        if (deck == null || count <= 0) return;
        StartCoroutine(DrawRoutine(deck, count));
    }

    public IEnumerator DrawRoutine(IDeck deck, int count)
    {
        if (deck == null || count <= 0) yield break;
        if (drawWait == null) drawWait = new WaitForSeconds(drawInterval);

        for (int i = 0; i < count && HasSpace; i++)
        {
            CardData card = deck.Draw();
            if (card == null) yield break;
            Add(card);
            if (drawInterval > 0f) yield return drawWait;
        }
    }

    public void ClearHand()
    {
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            if (cards[i] != null) Destroy(cards[i].gameObject);
        }
        cards.Clear();
    }
}
