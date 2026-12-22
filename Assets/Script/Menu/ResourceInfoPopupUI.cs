using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class ResourceInfoPopupUI : MonoBehaviour
{
    [SerializeField] private RectTransform window;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button dimButton;
    [SerializeField] private string titlePrefix = "Token ";
    [SerializeField] private string defaultDescription = "Spend these tokens to upgrade your {0} cards.";
    [SerializeField] private float animationDuration = 0.2f;

    private CanvasGroup canvasGroup;
    private Sequence sequence;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        if (closeButton != null) closeButton.onClick.AddListener(Hide);
        if (dimButton != null) dimButton.onClick.AddListener(Hide);
    }

    private void OnDestroy()
    {
        sequence?.Kill();
        if (closeButton != null) closeButton.onClick.RemoveListener(Hide);
        if (dimButton != null) dimButton.onClick.RemoveListener(Hide);
    }

    public void Show(ElementData element, Sprite fallbackIcon, int currentAmount, int maxAmount)
    {
        if (element == null) return;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

        string elementName = string.IsNullOrWhiteSpace(element.elementName) ? element.name : element.elementName;

        if (iconImage != null)
        {
            iconImage.sprite = element.elementIcon != null ? element.elementIcon : fallbackIcon;
            iconImage.enabled = iconImage.sprite != null;
        }

        if (countText != null) countText.text = $"{currentAmount}/{maxAmount}";
        if (titleText != null) titleText.text = titlePrefix + elementName;

        if (descriptionText != null)
        {
            descriptionText.text = string.IsNullOrWhiteSpace(element.description)
                ? string.Format(defaultDescription, elementName)
                : element.description;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        sequence?.Kill();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        if (window != null) window.localScale = Vector3.one * 0.85f;

        sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .Append(canvasGroup.DOFade(1f, animationDuration));
        if (window != null)
            sequence.Join(window.DOScale(1f, animationDuration).SetEase(Ease.OutBack));
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

        sequence?.Kill();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .Append(canvasGroup.DOFade(0f, animationDuration * 0.7f));
        if (window != null)
            sequence.Join(window.DOScale(0.9f, animationDuration * 0.7f));
        sequence.OnComplete(() => gameObject.SetActive(false));
    }
}
