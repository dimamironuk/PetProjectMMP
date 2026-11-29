using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardUIItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Animation Container")]
    [SerializeField] private RectTransform visualContainer;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Core UI Elements")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Image cardIcon;
    [SerializeField] private Button actionButton;

    [Header("Dynamic Element Cost (Tokens)")]
    [SerializeField] private GameObject elementCostRoot;
    [SerializeField] private Image elementCostIcon;
    [SerializeField] private TMP_Text elementCostText;
    [SerializeField] private GameObject genericCostRoot;
    [SerializeField] private TMP_Text genericCostText;
    [SerializeField] private TMP_Text simpleCostText;

    [Header("Character Stats")]
    [SerializeField] private GameObject hpRoot;
    [SerializeField] private TMP_Text hpText;

    [Header("Collection & Lock State")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Slider copiesProgressSlider;
    [SerializeField] private Image copiesProgressBar;
    [SerializeField] private TMP_Text copiesText;
    [SerializeField] private GameObject lockOverlay;

    [SerializeField] private float selectedScale = 1.07f;
    [SerializeField] private float selectedLift = 9f;
    [SerializeField] private float hoverScale = 1.035f;
    [SerializeField] private float hoverLift = 4f;
    [SerializeField] private float stateDuration = 0.16f;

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

    public CardData CardData { get; private set; }
    public CardData Card => CardData;
    public bool IsUnlocked { get; private set; }
    public RectTransform PopupAnchor => visualRect != null ? visualRect : transform as RectTransform;

    private void Awake()
    {
        ResolveVisualContainer();
        CaptureRestingVisualTransform();
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        ResolveVisualContainer();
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

    public void Setup(CardData cardData, UserCardState state, int reqCopies, Action<CardUIItem> onClick)
    {
        ResolveVisualContainer();
        CaptureRestingVisualTransform();
        ResetVisualState();

        CardData = cardData;
        IsUnlocked = state != null;
        gameObject.SetActive(true);

        if (cardData == null)
        {
            Debug.LogWarning("[CardUIItem] Setup called with null CardData.", this);
            return;
        }

        if (nameText != null)
            nameText.text = string.IsNullOrEmpty(cardData.CardName) ? cardData.name : cardData.CardName;

        if (cardIcon != null)
        {
            cardIcon.sprite = cardData.Icon;
            cardIcon.enabled = cardData.Icon != null;
            cardIcon.color = IsUnlocked ? Color.white : new Color(0.25f, 0.25f, 0.25f, 1f);
        }
        else
        {
            Debug.LogWarning("[CardUIItem] cardIcon is unassigned in Inspector.", this);
        }

        SetupCost(cardData);
        SetupHp(cardData as CharacterCardData);

        if (lockOverlay != null)
            lockOverlay.SetActive(!IsUnlocked);

        if (levelText != null) levelText.gameObject.SetActive(IsUnlocked);
        if (copiesProgressSlider != null) copiesProgressSlider.gameObject.SetActive(IsUnlocked);
        if (copiesProgressBar != null) copiesProgressBar.gameObject.SetActive(IsUnlocked);
        if (copiesText != null) copiesText.gameObject.SetActive(IsUnlocked);

        if (IsUnlocked)
        {
            int level = Mathf.Max(1, state.Level);
            if (levelText != null)
                levelText.text = $"LVL {level}";

            float progressFraction = reqCopies > 0 ? Mathf.Clamp01((float)state.Copies / reqCopies) : 0f;

            if (copiesProgressSlider != null)
                copiesProgressSlider.value = progressFraction;

            if (copiesProgressBar != null)
                copiesProgressBar.fillAmount = progressFraction;

            if (copiesText != null)
                copiesText.text = $"{state.Copies}/{reqCopies}";
        }

        if (actionButton == null)
            actionButton = GetComponent<Button>();

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(() => onClick?.Invoke(this));
        }
        else
        {
            Debug.LogWarning("[CardUIItem] actionButton is unassigned in Inspector and no Button component was found.", this);
        }
    }

    private void ResolveVisualContainer()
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
                childName.Equals("CardVisual", StringComparison.OrdinalIgnoreCase) ||
                childName.Equals("CardContent", StringComparison.OrdinalIgnoreCase))
            {
                visualContainer = children[i] as RectTransform;
                if (visualContainer != null)
                    break;
            }
        }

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

        if (canvasGroup != null)
            canvasGroup.DOKill(false);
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

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }

    public void PlaySpawnAnimation(float delay = 0f)
    {
        if (visualRect == null) return;

        ResetVisualState();
        visualRect.localScale = restingScale * 0.9f;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject).SetDelay(Mathf.Max(0f, delay));
        sequence.Join(visualRect.DOScale(restingScale, 0.22f).SetEase(Ease.OutBack));
        if (canvasGroup != null)
            sequence.Join(canvasGroup.DOFade(1f, 0.18f));
        visualTween = sequence;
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

        float targetScale = isPressed ? 0.97f : isSelected ? selectedScale : isHovered ? hoverScale : 1f;
        float targetLift = !canAnimatePosition ? 0f : isSelected ? selectedLift : isHovered ? hoverLift : 0f;
        Vector3 targetScaleVector = restingScale * targetScale;

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        sequence.Join(visualRect.DOScale(targetScaleVector, stateDuration).SetEase(Ease.OutCubic));

        if (canAnimatePosition)
        {
            Vector2 targetPosition = restingAnchoredPosition + Vector2.up * targetLift;
            sequence.Join(visualRect.DOAnchorPos(targetPosition, stateDuration).SetEase(Ease.OutCubic));
        }

        visualTween = sequence;
    }

    public void AnimateSpawn(Vector3 startWorldPosition)
    {
        if (visualRect == null) return;

        ResetVisualState();
        if (canAnimatePosition)
            visualRect.position = startWorldPosition;

        visualRect.localScale = Vector3.zero;
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        if (canvasGroup != null)
            sequence.Append(canvasGroup.DOFade(1f, 0.2f));
        sequence.Join(visualRect.DOScale(restingScale, 0.35f).SetEase(Ease.OutBack));

        if (canAnimatePosition)
            sequence.Join(visualRect.DOAnchorPos(restingAnchoredPosition, 0.35f).SetEase(Ease.OutCubic));

        visualTween = sequence;
    }

    private void SetupCost(CardData cardData)
    {
        if (cardData == null) return;

        CardCost cost = cardData.Cost;

        bool hasElement = cost.elementAmount > 0;
        bool hasGeneric = cost.genericAmount > 0;

        SetActive(elementCostRoot, hasElement);
        SetActive(genericCostRoot, hasGeneric);

        if (hasElement)
        {
            if (elementCostText != null) elementCostText.text = cost.elementAmount.ToString();
            if (elementCostIcon != null && cost.element != null)
                elementCostIcon.sprite = cost.element.elementIcon;
        }

        if (hasGeneric && genericCostText != null)
            genericCostText.text = cost.genericAmount.ToString();

        if (simpleCostText != null)
            simpleCostText.text = (cost.elementAmount + cost.genericAmount).ToString();
    }

    private void SetupHp(CharacterCardData character)
    {
        SetActive(hpRoot, character != null);
        if (character != null && hpText != null)
            hpText.text = character.MaxHp.ToString();
    }

    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}
