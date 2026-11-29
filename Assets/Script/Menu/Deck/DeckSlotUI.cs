using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DeckSlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform visualContainer;
    [SerializeField] private Image cardIcon;
    [SerializeField] private Image frameImage;
    [SerializeField] private float selectedScale = 1.08f;
    [SerializeField] private float selectedLift = 7f;
    [SerializeField] private float hoverScale = 1.035f;
    [SerializeField] private float hoverLift = 3f;
    [SerializeField] private float stateDuration = 0.16f;

    public CardData CardData { get; private set; }
    public RectTransform PopupAnchor => cardIcon != null ? cardIcon.rectTransform : transform as RectTransform;

    private Action<DeckSlotUI> onClickAction;
    private RectTransform visualRect;
    private Vector2 restingAnchoredPosition;
    private Vector3 restingScale = Vector3.one;
    private Quaternion restingRotation = Quaternion.identity;
    private bool restingTransformCached;
    private bool visualIsRoot;
    private bool canAnimatePosition;
    private bool isSelected;
    private bool isHovered;
    private bool isPressed;
    private Tween visualTween;

    private void Awake()
    {
        ResolveVisualRect();
        CaptureRestingVisualTransform();
    }

    private void OnEnable()
    {
        ResolveVisualRect();
        CaptureRestingVisualTransform();
    }

    private void OnDisable()
    {
        ResetVisualState();
    }

    private void OnDestroy()
    {
        KillAllItemTweens();
    }

    public void Setup(CardData data, Action<DeckSlotUI> onClick)
    {
        ResolveVisualRect();
        CaptureRestingVisualTransform();
        ResetVisualState();

        CardData = data;
        onClickAction = onClick;

        if (cardIcon != null)
        {
            if (data != null && data.Icon != null)
            {
                cardIcon.sprite = data.Icon;
                cardIcon.color = Color.white;
                cardIcon.enabled = true;
            }
            else
            {
                cardIcon.sprite = null;
                cardIcon.color = Color.clear;
                cardIcon.enabled = false;
            }
        }
    }

    private void ResolveVisualRect()
    {
        RectTransform rootRect = transform as RectTransform;
        if (rootRect == null)
        {
            visualRect = null;
            visualIsRoot = false;
            return;
        }

        if (visualContainer != null)
        {
            visualRect = visualContainer;
            visualIsRoot = visualRect == rootRect;
            canAnimatePosition = !visualIsRoot && visualRect.parent != null && visualRect.parent.GetComponent<LayoutGroup>() == null;
            return;
        }

        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] == transform) continue;
            string childName = children[i].name;
            if (childName.Equals("VisualContainer", StringComparison.OrdinalIgnoreCase) ||
                childName.Equals("SlotVisual", StringComparison.OrdinalIgnoreCase) ||
                childName.Equals("CardVisual", StringComparison.OrdinalIgnoreCase))
            {
                visualContainer = children[i] as RectTransform;
                if (visualContainer != null)
                    break;
            }
        }

        if (visualContainer == null && frameImage != null && frameImage.rectTransform != rootRect)
            visualContainer = frameImage.rectTransform;

        if (visualContainer == null && cardIcon != null && cardIcon.rectTransform != rootRect)
            visualContainer = cardIcon.rectTransform;

        if (visualContainer == null)
            visualContainer = rootRect;

        visualRect = visualContainer;
        visualIsRoot = visualRect == rootRect;
        canAnimatePosition = !visualIsRoot && visualRect.parent != null && visualRect.parent.GetComponent<LayoutGroup>() == null;
    }

    private void CaptureRestingVisualTransform()
    {
        if (restingTransformCached || visualRect == null) return;

        restingAnchoredPosition = visualIsRoot ? Vector2.zero : visualRect.anchoredPosition;
        restingScale = visualRect.localScale;
        restingRotation = visualRect.localRotation;
        restingTransformCached = true;
    }

    private void KillAllItemTweens()
    {
        visualTween?.Kill(false);
        visualTween = null;
        transform.DOKill(false);

        if (visualRect != null && visualRect.transform != transform)
            visualRect.DOKill(false);
    }

    private void ResetVisualState()
    {
        KillAllItemTweens();

        isSelected = false;
        isHovered = false;
        isPressed = false;

        if (visualRect != null)
        {
            if (canAnimatePosition)
                visualRect.anchoredPosition = restingAnchoredPosition;

            visualRect.localScale = restingScale;
            visualRect.localRotation = restingRotation;
        }

        if (!visualIsRoot)
        {
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }
    }

    public void SetSelected(bool selected)
    {
        if (!selected)
        {
            ResetVisualState();
            return;
        }

        ResetVisualState();
        isSelected = true;
        AnimateVisualState();
    }

    public void PlayUpdateAnimation()
    {
        if (visualRect == null) return;

        ResetVisualState();
        visualTween = visualRect.DOPunchScale(restingScale * 0.07f, 0.22f, 5, 0.65f)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        onClickAction?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        AnimateVisualState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        AnimateVisualState();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        AnimateVisualState();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        AnimateVisualState();
    }

    private void AnimateVisualState()
    {
        if (visualRect == null) return;

        visualTween?.Kill(false);
        visualTween = null;
        transform.DOKill(false);
        if (!visualIsRoot)
            visualRect.DOKill(false);

        float targetScale = isPressed ? 0.96f : isSelected ? selectedScale : isHovered ? hoverScale : 1f;
        float targetLift = !canAnimatePosition ? 0f : isSelected ? selectedLift : isHovered ? hoverLift : 0f;

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        sequence.Join(visualRect.DOScale(restingScale * targetScale, stateDuration).SetEase(Ease.OutCubic));

        if (canAnimatePosition)
        {
            Vector2 targetPosition = restingAnchoredPosition + Vector2.up * targetLift;
            sequence.Join(visualRect.DOAnchorPos(targetPosition, stateDuration).SetEase(Ease.OutCubic));
        }

        visualTween = sequence;
    }
}
