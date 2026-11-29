using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonTweenFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.035f;
    [SerializeField] private float pressedScale = 0.965f;
    [SerializeField] private float duration = 0.12f;

    private Vector3 baseScale;
    private bool isHovered;
    private bool isPressed;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        baseScale = transform.localScale;
    }

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = baseScale;
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        Animate();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        Animate();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        Animate();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        Animate();
    }

    public void Pulse()
    {
        transform.DOKill();
        transform.localScale = baseScale;
        transform.DOPunchScale(baseScale * 0.08f, 0.22f, 5, 0.65f)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(Animate);
    }

    private void Animate()
    {
        float scale = isPressed ? pressedScale : isHovered ? hoverScale : 1f;
        transform.DOKill();
        transform.DOScale(baseScale * scale, duration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
    }
}
