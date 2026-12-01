using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class TokenRollItemUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private GameObject selectOutline;
    [SerializeField] private Button clickButton;
    [SerializeField] private float selectYOffset = 15f;

    public int Index { get; private set; }
    public ElementData Element { get; private set; }
    public bool IsSelected { get; private set; }

    private RectTransform rectTransform;
    private System.Action<TokenRollItemUI> onClicked;
    private Vector2 baseAnchoredPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (clickButton != null) clickButton.onClick.AddListener(OnItemClick);
    }

    public void Setup(int index, ElementData element, System.Action<TokenRollItemUI> onClickedCallback)
    {
        Index = index;
        Element = element;
        onClicked = onClickedCallback;
        IsSelected = false;

        if (icon != null) icon.sprite = element.elementIcon;
        if (selectOutline != null) selectOutline.SetActive(false);

        baseAnchoredPosition = rectTransform.anchoredPosition;
    }

    public void AnimateSpawn(float delay)
    {
        transform.localScale = Vector3.zero;
        transform.localRotation = Quaternion.Euler(0, 0, 180f);

        Sequence seq = DOTween.Sequence();
        seq.AppendInterval(delay);
        seq.Append(transform.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack));
        seq.Join(transform.DORotate(Vector3.zero, 0.35f, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
    }

    public void AnimateReroll(ElementData newElement, float delay)
    {
        Sequence seq = DOTween.Sequence();
        seq.AppendInterval(delay);
        seq.Append(transform.DORotate(new Vector3(0, 90f, 0), 0.18f));
        seq.AppendCallback(() =>
        {
            Element = newElement;
            if (icon != null) icon.sprite = newElement.elementIcon;
            SetSelected(false);
        });
        seq.Append(transform.DORotate(Vector3.zero, 0.18f));
        seq.Append(transform.DOPunchScale(Vector3.one * 0.2f, 0.15f, 5));
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected;
        if (selectOutline != null) selectOutline.SetActive(selected);

        rectTransform.DOKill();
        float targetY = selected ? baseAnchoredPosition.y + selectYOffset : baseAnchoredPosition.y;
        rectTransform.DOAnchorPosY(targetY, 0.15f).SetEase(Ease.OutCubic);
    }

    private void OnItemClick()
    {
        SetSelected(!IsSelected);
        onClicked?.Invoke(this);
    }
}
