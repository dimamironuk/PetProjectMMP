using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardUIItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform visualContainer;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image cardIcon;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Button actionButton;

    private const float SelectedScale = 1.07f;
    private const float SelectedLift = 9f;
    private const float HoverScale = 1.035f;
    private const float HoverLift = 4f;
    private const float StateDuration = 0.16f;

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
    private Tween spawnTween;
    private Action<CardUIItem> clickCallback;

    public CardData CardData { get; private set; }
    public CardData Card => CardData;
    public bool IsUnlocked { get; private set; }
    public RectTransform PopupAnchor => visualRect != null ? visualRect : transform as RectTransform;

    private void Awake()
    {
        ResolveReferences();
        ResolveVisualContainer();
        CaptureRestingVisualTransform();
    }

    private void OnEnable()
    {
        ResolveReferences();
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

    public void Setup(CardData cardData, UserCardState state, int ignoredRequiredCopies, Action<CardUIItem> onClick)
    {
        ResolveReferences();
        ResolveVisualContainer();
        CaptureRestingVisualTransform();
        ResetVisualState();
        HideLegacyElements();

        CardData = cardData;
        IsUnlocked = state != null;
        gameObject.SetActive(true);

        if (cardData == null)
        {
            if (cardIcon != null)
            {
                cardIcon.sprite = null;
                cardIcon.enabled = false;
            }

            if (levelText != null)
                levelText.gameObject.SetActive(false);

            BindButton(onClick);
            return;
        }

        if (cardIcon != null)
        {
            cardIcon.sprite = cardData.Icon;
            cardIcon.enabled = cardData.Icon != null;
            cardIcon.color = Color.white;
        }

        int level = state != null ? Mathf.Max(1, state.Level) : 1;
        if (levelText != null)
        {
            levelText.gameObject.SetActive(true);
            levelText.text = $"LVL {level}";
        }

        BindButton(onClick);
    }

    private void ResolveReferences()
    {
        if (cardIcon == null)
            cardIcon = FindChildComponent<Image>("CardIcon");

        if (levelText == null)
            levelText = FindChildComponent<TMP_Text>("LevelText");

        if (actionButton == null)
            actionButton = GetComponent<Button>();
        if (actionButton == null)
            actionButton = GetComponentInChildren<Button>(true);

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    private void BindButton(Action<CardUIItem> onClick)
    {
        clickCallback = onClick;

        if (actionButton == null)
            actionButton = GetComponentInChildren<Button>(true);

        if (actionButton == null)
        {
            actionButton = GetComponent<Button>();
            if (actionButton == null)
                actionButton = gameObject.AddComponent<Button>();
        }

        if (actionButton == null)
            return;

        actionButton.enabled = true;
        actionButton.interactable = true;
        actionButton.transition = Selectable.Transition.None;

        if (actionButton.targetGraphic == null)
        {
            Graphic target = GetComponent<Graphic>();
            if (target == null && cardIcon != null)
                target = cardIcon;
            actionButton.targetGraphic = target;
        }

        actionButton.onClick.RemoveListener(HandleActionButtonClicked);
        actionButton.onClick.AddListener(HandleActionButtonClicked);
    }

    private void HandleActionButtonClicked()
    {
        if (isActiveAndEnabled && CardData != null)
            clickCallback?.Invoke(this);
    }

    private void HideLegacyElements()
    {
        SetChildActive("CopiesBar", false);
        SetChildActive("LockOverlay", false);
    }

    private void SetChildActive(string childName, bool active)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != transform && string.Equals(children[i].name, childName, StringComparison.OrdinalIgnoreCase))
                children[i].gameObject.SetActive(active);
        }
    }

    private T FindChildComponent<T>(string childName) where T : Component
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != transform && string.Equals(children[i].name, childName, StringComparison.OrdinalIgnoreCase))
            {
                T component = children[i].GetComponent<T>();
                if (component != null)
                    return component;
            }
        }

        return null;
    }

    private void ResolveVisualContainer()
    {
        RectTransform rootRect = transform as RectTransform;
        if (rootRect == null)
        {
            visualRect = null;
            visualIsRoot = false;
            canAnimatePosition = false;
            return;
        }

        if (visualContainer == null)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == transform)
                    continue;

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
        }

        if (visualContainer == null)
            visualContainer = rootRect;

        visualRect = visualContainer;
        visualIsRoot = visualRect == rootRect;
        canAnimatePosition = !visualIsRoot && visualRect.parent != null && visualRect.parent.GetComponent<LayoutGroup>() == null;
        restingTransformCached = false;
    }

    private void CaptureRestingVisualTransform()
    {
        if (restingTransformCached || visualRect == null)
            return;

        restingAnchoredPosition = visualIsRoot ? Vector2.zero : visualRect.anchoredPosition;
        restingScale = visualRect.localScale;
        restingRotation = visualRect.localRotation;
        restingTransformCached = true;
    }

    private void KillAllItemTweens()
    {
        spawnTween?.Kill(false);
        spawnTween = null;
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

        if (cardIcon != null && CardData != null && CardData.Icon != null)
            cardIcon.color = Color.white;
    }

    private void FinishSpawnAnimation()
    {
        if (spawnTween == null)
            return;

        spawnTween.Kill(true);
        spawnTween = null;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    public void PlaySpawnAnimation(float delay = 0f)
    {
        if (visualRect == null)
            return;

        ResetVisualState();
        visualRect.localScale = restingScale * 0.9f;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject).SetDelay(Mathf.Max(0f, delay));
        sequence.Join(visualRect.DOScale(restingScale, 0.22f).SetEase(Ease.OutBack));
        if (canvasGroup != null)
            sequence.Join(canvasGroup.DOFade(1f, 0.18f));

        spawnTween = sequence;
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
        if (visualRect == null)
            return;

        FinishSpawnAnimation();
        visualTween?.Kill(false);
        visualTween = null;
        transform.DOKill(false);
        if (!visualIsRoot)
            visualRect.DOKill(false);

        float targetScale = isPressed ? 0.97f : isSelected ? SelectedScale : isHovered ? HoverScale : 1f;
        float targetLift = !canAnimatePosition ? 0f : isSelected ? SelectedLift : isHovered ? HoverLift : 0f;
        Vector3 targetScaleVector = restingScale * targetScale;

        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        sequence.Join(visualRect.DOScale(targetScaleVector, StateDuration).SetEase(Ease.OutCubic));

        if (canAnimatePosition)
        {
            Vector2 targetPosition = restingAnchoredPosition + Vector2.up * targetLift;
            sequence.Join(visualRect.DOAnchorPos(targetPosition, StateDuration).SetEase(Ease.OutCubic));
        }

        visualTween = sequence;
    }

    public void AnimateSpawn(Vector3 startWorldPosition)
    {
        if (visualRect == null)
            return;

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

        spawnTween = sequence;
    }
}
