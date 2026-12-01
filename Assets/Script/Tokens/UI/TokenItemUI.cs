using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TokenItemUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image icon;

    private ElementData shown;
    private int index;
    private Action<int> discardRequested;

    public void Bind(int itemIndex, Action<int> onDiscardRequested)
    {
        index = itemIndex;
        discardRequested = onDiscardRequested;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.clickCount >= 2)
            discardRequested?.Invoke(index);
    }

    public void Show(ElementData element)
    {
        icon.sprite = element.elementIcon;

        if (shown == element) return;
        shown = element;

        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6);
    }

    private void OnDisable()
    {
        shown = null;
        transform.DOKill(true);
    }
}
