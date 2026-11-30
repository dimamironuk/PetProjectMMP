using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

[DisallowMultipleComponent]
[RequireComponent(typeof(CardUI), typeof(CanvasGroup), typeof(LayoutElement))]
public class CardDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private CardHoverAnimation hover;
    [SerializeField] private bool logDragDiagnostics;

    [InjectOptional] private CardPlayService playService;
    [InjectOptional] private ActiveCharacterController activeCharacterController;
    [InjectOptional] private IBoard localBoard;
    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard opponentBoard;

    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private CardUI card;
    private CanvasGroup canvasGroup;
    private LayoutElement layoutElement;
    private RectTransform rect;
    private RectTransform canvasRect;
    private Transform homeParent;
    private int homeIndex;
    private bool isDragging;
    private bool attemptedDependencyInjection;
    private Vector2 originalSizeDelta;
    private Vector2 originalAnchorMin;
    private Vector2 originalAnchorMax;
    private Vector2 originalPivot;
    private Vector2 originalAnchoredPosition;
    private Quaternion originalLocalRotation;
    private Vector3 originalLocalScale;

    private void Awake()
    {
        CacheReferences();
    }

    private void CacheReferences()
    {
        ResolveDependencies();
        if (card == null) card = GetComponent<CardUI>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (layoutElement == null) layoutElement = GetComponent<LayoutElement>();
        if (rect == null) rect = transform as RectTransform;
        if (hover == null) hover = GetComponent<CardHoverAnimation>();
        ResolveCanvas();
    }

    private void ResolveDependencies()
    {
        if (playService != null && localBoard != null)
            return;
        if (attemptedDependencyInjection)
            return;

        attemptedDependencyInjection = true;
        SceneContext sceneContext = FindObjectOfType<SceneContext>();
        if (sceneContext != null && sceneContext.Container != null)
            sceneContext.Container.Inject(this);

        if ((playService == null || localBoard == null) && ProjectContext.HasInstance)
            ProjectContext.Instance.Container.Inject(this);
    }

    private void ResolveCanvas()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
            canvasRect = canvas.rootCanvas.transform as RectTransform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CacheReferences();

        if (isDragging || card == null || canvasGroup == null || layoutElement == null || rect == null)
            return;

        if (activeCharacterController != null && !activeCharacterController.IsMyTurn)
        {
            if (logDragDiagnostics) Debug.Log("[CardDrag] Cannot drag: it is not the local player's turn.", this);
            return;
        }

        if (EventSystem.current == null)
        {
            Debug.LogError("[CardDrag] EventSystem is missing from the scene.", this);
            return;
        }

        if (canvasRect == null)
            ResolveCanvas();

        if (canvasRect == null)
        {
            Debug.LogError("[CardDrag] Card is not under a Canvas.", this);
            return;
        }

        homeParent = rect.parent;
        if (homeParent == null) return;

        homeIndex = rect.GetSiblingIndex();
        originalSizeDelta = rect.sizeDelta;
        originalAnchorMin = rect.anchorMin;
        originalAnchorMax = rect.anchorMax;
        originalPivot = rect.pivot;
        originalAnchoredPosition = rect.anchoredPosition;
        originalLocalRotation = rect.localRotation;
        originalLocalScale = rect.localScale;

        isDragging = true;
        layoutElement.ignoreLayout = true;
        rect.SetParent(canvasRect, true);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = originalSizeDelta;
        rect.SetAsLastSibling();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        if (hover != null)
        {
            hover.ResetVisual(true);
            hover.enabled = false;
        }

        MoveTo(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        MoveTo(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;

        if (activeCharacterController != null && !activeCharacterController.IsMyTurn)
        {
            ReturnToHand();
            return;
        }

        PlayTarget target = FindTarget(eventData);
        bool overHand = homeParent is RectTransform homeRect &&
            RectTransformUtility.RectangleContainsScreenPoint(homeRect, eventData.position, eventData.pressEventCamera);
        bool hasExplicitTarget = target.Unit != null || target.Slot != null;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        bool shouldAttemptPlay = !overHand || hasExplicitTarget;
        if (shouldAttemptPlay && playService != null && playService.TryPlay(card, target))
        {
            if (logDragDiagnostics) Debug.Log($"[CardDrag] Played {card.CardData.CardName}.", this);
            return;
        }

        if (playService == null)
            Debug.LogError("[CardDrag] CardPlayService was not injected. Check Zenject bindings and HandManager instantiation.", this);
        else if (logDragDiagnostics)
            Debug.Log($"[CardDrag] Play rejected. Target unit: {target.Unit}, slot: {target.Slot}.", this);

        ReturnToHand();
    }

    private void MoveTo(PointerEventData eventData)
    {
        if (canvasRect == null) return;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                canvasRect, eventData.position, eventData.pressEventCamera, out Vector3 world))
            rect.position = world;
    }

    private PlayTarget FindTarget(PointerEventData eventData)
    {
        uiHits.Clear();

        if (EventSystem.current != null)
        {
            EventSystem.current.RaycastAll(eventData, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                GameObject hitObject = uiHits[i].gameObject;
                if (hitObject == null || hitObject.transform == transform || hitObject.transform.IsChildOf(transform))
                    continue;

                PlayTarget target = ResolveTarget(hitObject.transform);
                if (target.Unit != null || target.Slot != null)
                    return target;
            }
        }

        Camera eventCamera = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;
        if (eventCamera != null)
        {
            Ray ray = eventCamera.ScreenPointToRay(eventData.position);
            RaycastHit[] physicsHits = Physics.RaycastAll(ray, 1000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            System.Array.Sort(physicsHits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < physicsHits.Length; i++)
            {
                if (physicsHits[i].collider == null) continue;
                PlayTarget target = ResolveTarget(physicsHits[i].collider.transform);
                if (target.Unit != null || target.Slot != null)
                    return target;
            }

            RaycastHit2D[] physics2DHits = Physics2D.GetRayIntersectionAll(ray, 1000f);
            for (int i = 0; i < physics2DHits.Length; i++)
            {
                if (physics2DHits[i].collider == null) continue;
                PlayTarget target = ResolveTarget(physics2DHits[i].collider.transform);
                if (target.Unit != null || target.Slot != null)
                    return target;
            }
        }

        return PlayTarget.None;
    }

    private PlayTarget ResolveTarget(Transform hitTransform)
    {
        if (hitTransform == null) return PlayTarget.None;

        CharacterUnit unit = hitTransform.GetComponentInParent<CharacterUnit>();
        if (unit != null && unit.IsAlive)
        {
            PlayerBoard local = ResolveLocalBoard();
            PlayerBoard opponent = ResolveOpponentBoard(local);

            if (local != null && local.HasUnit(unit))
                return PlayTarget.OnUnit(unit, true, local.IndexOf(unit));

            if (opponent != null && opponent.HasUnit(unit))
                return PlayTarget.OnUnit(unit, false, opponent.IndexOf(unit));

            return PlayTarget.OnUnit(unit, false, -1);
        }

        CharacterSlot slot = hitTransform.GetComponentInParent<CharacterSlot>();
        if (slot != null)
        {
            if (slot.Unit != null && slot.Unit.IsAlive)
                return ResolveTarget(slot.Unit.transform);
            return PlayTarget.OnSlot(slot);
        }

        return PlayTarget.None;
    }

    private PlayerBoard ResolveLocalBoard()
    {
        if (localBoard is PlayerBoard playerBoard) return playerBoard;
        return BoardLocator.ResolveLocal(null);
    }

    private PlayerBoard ResolveOpponentBoard(PlayerBoard local)
    {
        if (opponentBoard != null && opponentBoard != local) return opponentBoard;
        return BoardLocator.ResolveOpponent(null, local);
    }

    private void ReturnToHand()
    {
        if (homeParent != null)
        {
            rect.SetParent(homeParent, false);
            rect.anchorMin = originalAnchorMin;
            rect.anchorMax = originalAnchorMax;
            rect.pivot = originalPivot;
            rect.sizeDelta = originalSizeDelta;
            rect.anchoredPosition = originalAnchoredPosition;
            rect.localRotation = originalLocalRotation;
            rect.localScale = originalLocalScale;
            rect.SetSiblingIndex(Mathf.Clamp(homeIndex, 0, homeParent.childCount - 1));
        }

        if (layoutElement != null) layoutElement.ignoreLayout = false;
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }

        if (hover != null)
        {
            hover.enabled = true;
            hover.ResetVisual(true);
        }

        homeParent = null;
    }
}
