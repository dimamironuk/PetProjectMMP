using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuSwipeScrollForwarder : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private MenuNavigationController navigation;
    private ScrollRect scrollRect;
    private ScrollRect parentScroll;
    private bool forwarding;
    private bool forwardingToParent;
    private bool restoreVertical;
    private bool restoreHorizontal;

    public void Initialize(MenuNavigationController target)
    {
        navigation = target;
        scrollRect = GetComponent<ScrollRect>();
        if (scrollRect == null)
            parentScroll = GetComponentInParent<ScrollRect>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        forwarding = false;
        forwardingToParent = false;
        if (navigation == null)
            return;

        if (scrollRect == null)
        {
            Vector2 pressDelta = eventData.position - eventData.pressPosition;
            if (Mathf.Abs(pressDelta.x) <= Mathf.Abs(pressDelta.y))
            {
                if (parentScroll != null)
                {
                    forwardingToParent = true;
                    ExecuteEvents.Execute(parentScroll.gameObject, eventData, ExecuteEvents.beginDragHandler);
                }

                return;
            }
        }

        if (scrollRect != null)
        {
            Vector2 total = eventData.position - eventData.pressPosition;
            if (Mathf.Abs(total.x) <= Mathf.Abs(total.y))
                return;

            if (scrollRect.horizontal && CanScrollHorizontally(scrollRect))
                return;

            scrollRect.StopMovement();

            if (scrollRect.vertical)
            {
                scrollRect.vertical = false;
                restoreVertical = true;
            }

            if (scrollRect.horizontal)
            {
                scrollRect.horizontal = false;
                restoreHorizontal = true;
            }
        }

        forwarding = true;
        navigation.OnBeginDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (forwardingToParent && parentScroll != null)
        {
            ExecuteEvents.Execute(parentScroll.gameObject, eventData, ExecuteEvents.dragHandler);
            return;
        }

        if (forwarding)
            navigation.OnDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        RestoreScroll();

        if (forwardingToParent)
        {
            forwardingToParent = false;
            if (parentScroll != null)
                ExecuteEvents.Execute(parentScroll.gameObject, eventData, ExecuteEvents.endDragHandler);
            return;
        }

        if (!forwarding)
            return;

        forwarding = false;
        navigation.OnEndDrag(eventData);
    }

    private void OnDisable()
    {
        RestoreScroll();
        forwarding = false;
    }

    private void RestoreScroll()
    {
        if (scrollRect != null)
        {
            if (restoreVertical)
                scrollRect.vertical = true;

            if (restoreHorizontal)
                scrollRect.horizontal = true;
        }

        restoreVertical = false;
        restoreHorizontal = false;
    }

    private static bool CanScrollHorizontally(ScrollRect target)
    {
        if (target.content == null || target.viewport == null && target.GetComponent<RectTransform>() == null)
            return false;

        RectTransform view = target.viewport != null ? target.viewport : target.GetComponent<RectTransform>();
        return target.content.rect.width > view.rect.width + 1f;
    }
}
