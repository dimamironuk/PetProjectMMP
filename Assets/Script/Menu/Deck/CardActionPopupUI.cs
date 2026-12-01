using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CardActionPopupUI : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IScrollHandler, IBeginDragHandler
{
    [SerializeField] private Image dimBackground;
    [SerializeField] private RectTransform popupFrame;
    [SerializeField] private Button infoButton;
    [SerializeField] private Button useButton;
    [SerializeField] private TMP_Text useButtonLabel;
    private TMP_Text infoButtonLabel;
    [SerializeField] private Button closeButton;
    [SerializeField] private float openDuration = 0.2f;
    [SerializeField] private float closeDuration = 0.14f;
    [SerializeField] private float anchorOffset = 12f;
    [SerializeField, Range(0f, 1f)] private float dimTargetAlpha = 0.16f;
    [SerializeField] private Color enabledLabelColor = Color.white;
    [SerializeField] private Color disabledLabelColor = new Color(0.65f, 0.65f, 0.65f, 1f);

    private Action onInfoAction;
    private Action onUseAction;
    private Action<bool> onSelectionChanged;
    private Sequence activeSequence;
    private bool isClosing;
    private bool buttonsInitialized;
    private bool hasBeenShown;
    private bool hasValidatedReferences;
    private int lastShownFrame = -1;

    private void Awake()
    {
        ValidateAndResolveReferences();
        InitializeButtons();
        HideImmediate();
    }

    private void Start()
    {
        if (!hasBeenShown && gameObject.activeSelf)
            HideImmediate();
    }

    private void OnEnable()
    {
        InitializeButtons();
    }

    private void OnDisable()
    {
        activeSequence?.Kill(false);
        activeSequence = null;
        isClosing = false;

        Action<bool> selectionCallback = onSelectionChanged;
        onSelectionChanged = null;
        selectionCallback?.Invoke(false);

        if (dimBackground != null)
        {
            dimBackground.DOKill(false);
            Color color = dimBackground.color;
            color.a = 0f;
            dimBackground.color = color;
        }

        if (popupFrame != null)
        {
            popupFrame.DOKill(false);
            popupFrame.localScale = Vector3.one;
            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
            {
                frameGroup.DOKill(false);
                frameGroup.alpha = 1f;
            }
        }
    }

    private void OnDestroy()
    {
        activeSequence?.Kill(false);
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || isClosing || Time.frameCount == lastShownFrame)
            return;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            DismissAtScreenPoint(Mouse.current.position.ReadValue());

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            DismissAtScreenPoint(Touchscreen.current.primaryTouch.position.ReadValue());

        if (Mouse.current != null && Mouse.current.scroll.ReadValue().sqrMagnitude > 0.001f)
            Hide();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0))
            DismissAtScreenPoint(Input.mousePosition);

        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                    DismissAtScreenPoint(touch.position);
            }
        }

        if (Input.mouseScrollDelta.sqrMagnitude > 0.001f)
            Hide();
#endif
    }

    private void DismissAtScreenPoint(Vector2 screenPoint)
    {
        if (popupFrame == null || !RectTransformUtility.RectangleContainsScreenPoint(popupFrame, screenPoint, GetEventCamera()))
            Hide();
    }

    private Camera GetEventCamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
        return rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
    }

    private void ValidateAndResolveReferences()
    {
        if (dimBackground != null && !dimBackground.transform.IsChildOf(transform))
            dimBackground = null;

        if (popupFrame != null && !popupFrame.IsChildOf(transform))
            popupFrame = null;

        if (!hasValidatedReferences)
        {
            hasValidatedReferences = true;
            if (popupFrame == null) Debug.LogWarning("[CardActionPopupUI] popupFrame is unassigned in Inspector.", this);
            if (infoButton == null) Debug.LogWarning("[CardActionPopupUI] infoButton is unassigned in Inspector.", this);
            if (useButton == null) Debug.LogWarning("[CardActionPopupUI] useButton is unassigned in Inspector.", this);
        }

        if (popupFrame == null)
        {
            Transform frameTransform = transform.Find("ActionFrame") ?? transform.Find("PopupFrame");
            if (frameTransform == null)
            {
                Transform[] descendants = GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < descendants.Length; i++)
                {
                    if (descendants[i] == transform) continue;
                    string childName = descendants[i].name;
                    if (childName.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        childName.IndexOf("actionpanel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        childName.IndexOf("popupcontent", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        frameTransform = descendants[i];
                        break;
                    }
                }
            }

            if (frameTransform != null)
                popupFrame = frameTransform as RectTransform;
            else
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform child = transform.GetChild(i);
                    if (dimBackground != null && child == dimBackground.transform) continue;
                    if (child.name.IndexOf("background", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    popupFrame = child as RectTransform;
                    if (popupFrame != null) break;
                }
            }
        }

        if (dimBackground == null)
        {
            Transform dimTransform = transform.Find("DimBackground");
            if (dimTransform != null)
                dimBackground = dimTransform.GetComponent<Image>();
        }

        if (infoButton == null) infoButton = FindChildButton("InfoButton");
        if (useButton == null) useButton = FindChildButton("UseButton");
        if (closeButton == null) closeButton = FindChildButton("CloseButton");

        if (useButtonLabel == null && useButton != null)
            useButtonLabel = useButton.GetComponentInChildren<TMP_Text>(true);

        if (popupFrame != null && popupFrame.GetComponent<CanvasGroup>() == null)
            popupFrame.gameObject.AddComponent<CanvasGroup>();
    }

    private Button FindChildButton(string childName)
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && string.Equals(buttons[i].gameObject.name, childName, StringComparison.OrdinalIgnoreCase))
                return buttons[i];
        }
        return null;
    }

    private void InitializeButtons()
    {
        if (buttonsInitialized) return;
        if (infoButton == null && useButton == null && closeButton == null) return;

        buttonsInitialized = true;

        if (infoButton != null)
        {
            if (infoButton.GetComponent<UIButtonTweenFeedback>() == null)
                infoButton.gameObject.AddComponent<UIButtonTweenFeedback>();
            infoButton.onClick.RemoveListener(OnInfoClicked);
            infoButton.onClick.AddListener(OnInfoClicked);
        }

        if (useButton != null)
        {
            if (useButton.GetComponent<UIButtonTweenFeedback>() == null)
                useButton.gameObject.AddComponent<UIButtonTweenFeedback>();
            useButton.onClick.RemoveListener(OnUseClicked);
            useButton.onClick.AddListener(OnUseClicked);
        }

        if (closeButton != null)
        {
            if (closeButton.GetComponent<UIButtonTweenFeedback>() == null)
                closeButton.gameObject.AddComponent<UIButtonTweenFeedback>();
            closeButton.onClick.RemoveListener(Hide);
            closeButton.onClick.AddListener(Hide);
        }
    }

    public void Show(Action onInfo, Action onUse, bool useEnabled = true)
    {
        Show(onInfo, onUse, useEnabled, null, false, null);
    }

    public void Show(Action onInfo, Action onUse, bool useEnabled, RectTransform anchor, bool isEquipped, Action<bool> selectionChanged)
    {
        ValidateAndResolveReferences();
        InitializeButtons();

        if (onSelectionChanged != null && onSelectionChanged != selectionChanged)
            onSelectionChanged(false);

        hasBeenShown = true;
        isClosing = false;
        onInfoAction = onInfo;
        onUseAction = onUse;
        onSelectionChanged = selectionChanged;
        lastShownFrame = Time.frameCount;
        activeSequence?.Kill(false);
        SetActionButtonState(isEquipped, useEnabled);

        gameObject.SetActive(true);
        SetRaycastState(true);
        Canvas.ForceUpdateCanvases();
        PositionPopup(anchor);
        onSelectionChanged?.Invoke(true);
        PlayOpenAnimation();
    }

    public void Hide()
    {
        if (!gameObject.activeSelf || isClosing) return;
        isClosing = true;
        onSelectionChanged?.Invoke(false);
        onSelectionChanged = null;

        SetRaycastState(false);
        activeSequence?.Kill(false);
        if (dimBackground != null) dimBackground.DOKill(false);
        if (popupFrame != null)
        {
            popupFrame.DOKill(false);
            if (popupFrame.TryGetComponent(out CanvasGroup currentFrameGroup))
                currentFrameGroup.DOKill(false);
        }
        activeSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (dimBackground != null)
            activeSequence.Join(dimBackground.DOFade(0f, closeDuration).SetEase(Ease.InQuad));

        if (popupFrame != null)
        {
            activeSequence.Join(popupFrame.DOScale(0.84f, closeDuration).SetEase(Ease.InBack));
            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
                activeSequence.Join(frameGroup.DOFade(0f, closeDuration));
        }

        activeSequence.OnComplete(() =>
        {
            isClosing = false;
            gameObject.SetActive(false);
        });
    }

    public void HideImmediate()
    {
        activeSequence?.Kill(false);
        activeSequence = null;
        isClosing = false;
        Action<bool> selectionCallback = onSelectionChanged;
        onSelectionChanged = null;
        selectionCallback?.Invoke(false);

        if (dimBackground != null)
        {
            dimBackground.DOKill(false);
            Color color = dimBackground.color;
            color.a = 0f;
            dimBackground.color = color;
        }

        if (popupFrame != null)
        {
            popupFrame.DOKill(false);
            popupFrame.localScale = Vector3.one;
            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
                frameGroup.alpha = 1f;
        }

        SetRaycastState(false);
        gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        DismissIfOutside(eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        DismissIfOutside(eventData);
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (eventData != null && !IsPointerInsidePopup(eventData))
            Hide();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData != null && !IsPointerInsidePopup(eventData))
            Hide();
    }

    private void DismissIfOutside(PointerEventData eventData)
    {
        if (eventData == null || isClosing) return;
        if (!IsPointerInsidePopup(eventData))
            Hide();
    }

    private bool IsPointerInsidePopup(PointerEventData eventData)
    {
        return popupFrame != null && RectTransformUtility.RectangleContainsScreenPoint(
            popupFrame,
            eventData.position,
            eventData.pressEventCamera);
    }

    private void SetActionButtonState(bool isEquipped, bool canUse)
    {
        if (useButton != null)
            useButton.interactable = isEquipped || canUse;

        if (useButtonLabel == null && useButton != null)
            useButtonLabel = useButton.GetComponentInChildren<TMP_Text>(true);

        if (useButtonLabel != null)
        {
            ApplyInfoLabelStyle();
            useButtonLabel.text = isEquipped ? "REMOVE" : "USE";
            useButtonLabel.enableWordWrapping = false;
            useButtonLabel.overflowMode = TextOverflowModes.Overflow;
            useButtonLabel.enableAutoSizing = true;
            useButtonLabel.fontSizeMax = useButtonLabel.fontSize;
            useButtonLabel.fontSizeMin = Mathf.Max(8f, useButtonLabel.fontSize * 0.5f);

            Color baseColor = infoButtonLabel != null ? infoButtonLabel.color : enabledLabelColor;
            useButtonLabel.color = isEquipped || canUse ? baseColor : baseColor * disabledLabelColor;
        }
    }

    private void ApplyInfoLabelStyle()
    {
        if (infoButtonLabel == null && infoButton != null)
            infoButtonLabel = infoButton.GetComponentInChildren<TMP_Text>(true);

        if (infoButtonLabel == null || useButtonLabel == null || infoButtonLabel == useButtonLabel)
            return;

        useButtonLabel.font = infoButtonLabel.font;
        useButtonLabel.fontSharedMaterial = infoButtonLabel.fontSharedMaterial;
        useButtonLabel.fontStyle = infoButtonLabel.fontStyle;
        useButtonLabel.fontSize = infoButtonLabel.fontSize;
        useButtonLabel.characterSpacing = infoButtonLabel.characterSpacing;
        useButtonLabel.alignment = infoButtonLabel.alignment;
        useButtonLabel.enableVertexGradient = infoButtonLabel.enableVertexGradient;
        useButtonLabel.colorGradient = infoButtonLabel.colorGradient;
    }

    private void PositionPopup(RectTransform anchor)
    {
        if (anchor == null || popupFrame == null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
        RectTransform canvasRect = rootCanvas != null ? rootCanvas.transform as RectTransform : transform.parent as RectTransform;
        RectTransform popupParent = popupFrame.parent as RectTransform;
        Camera camera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;

        if (canvasRect == null || popupParent == null) return;

        popupFrame.localScale = Vector3.one;

        Vector3[] anchorCorners = new Vector3[4];
        Vector3[] popupCorners = new Vector3[4];
        Vector3[] canvasCorners = new Vector3[4];
        anchor.GetWorldCorners(anchorCorners);
        popupFrame.GetWorldCorners(popupCorners);
        canvasRect.GetWorldCorners(canvasCorners);

        Vector2 anchorBottomLeft = RectTransformUtility.WorldToScreenPoint(camera, anchorCorners[0]);
        Vector2 anchorTopRight = RectTransformUtility.WorldToScreenPoint(camera, anchorCorners[2]);
        Vector2 popupBottomLeft = RectTransformUtility.WorldToScreenPoint(camera, popupCorners[0]);
        Vector2 popupTopRight = RectTransformUtility.WorldToScreenPoint(camera, popupCorners[2]);
        Vector2 canvasBottomLeft = RectTransformUtility.WorldToScreenPoint(camera, canvasCorners[0]);
        Vector2 canvasTopRight = RectTransformUtility.WorldToScreenPoint(camera, canvasCorners[2]);

        float popupWidth = Mathf.Abs(popupTopRight.x - popupBottomLeft.x);
        float popupHeight = Mathf.Abs(popupTopRight.y - popupBottomLeft.y);
        float minX = Mathf.Min(canvasBottomLeft.x, canvasTopRight.x);
        float maxX = Mathf.Max(canvasBottomLeft.x, canvasTopRight.x);
        float minY = Mathf.Min(canvasBottomLeft.y, canvasTopRight.y);
        float maxY = Mathf.Max(canvasBottomLeft.y, canvasTopRight.y);

        float centerX = (anchorBottomLeft.x + anchorTopRight.x) * 0.5f;
        float belowCenterY = anchorBottomLeft.y - anchorOffset - popupHeight * 0.5f;
        float aboveCenterY = anchorTopRight.y + anchorOffset + popupHeight * 0.5f;
        float centerY = belowCenterY;

        if (belowCenterY - popupHeight * 0.5f < minY && aboveCenterY + popupHeight * 0.5f <= maxY)
            centerY = aboveCenterY;

        centerX = Mathf.Clamp(centerX, minX + popupWidth * 0.5f, maxX - popupWidth * 0.5f);
        centerY = Mathf.Clamp(centerY, minY + popupHeight * 0.5f, maxY - popupHeight * 0.5f);

        Vector2 pivot = popupFrame.pivot;
        Vector2 pivotScreenPosition = new Vector2(
            centerX + (pivot.x - 0.5f) * popupWidth,
            centerY + (pivot.y - 0.5f) * popupHeight);

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(popupParent, pivotScreenPosition, camera, out Vector3 worldPosition))
            popupFrame.position = worldPosition;
    }

    private void SetRaycastState(bool active)
    {
        if (dimBackground != null)
            dimBackground.raycastTarget = false;

        if (TryGetComponent(out CanvasGroup rootGroup))
        {
            rootGroup.interactable = active;
            rootGroup.blocksRaycasts = active;
        }

        if (popupFrame != null && popupFrame.TryGetComponent(out CanvasGroup frameGroup))
        {
            frameGroup.interactable = active;
            frameGroup.blocksRaycasts = active;
        }
    }

    private void PlayOpenAnimation()
    {
        activeSequence?.Kill(false);
        if (dimBackground != null) dimBackground.DOKill(false);
        if (popupFrame != null)
        {
            popupFrame.DOKill(false);
            if (popupFrame.TryGetComponent(out CanvasGroup currentFrameGroup))
                currentFrameGroup.DOKill(false);
        }
        activeSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (dimBackground != null)
        {
            dimBackground.DOKill(false);
            Color color = dimBackground.color;
            color.a = 0f;
            dimBackground.color = color;
            activeSequence.Join(dimBackground.DOFade(dimTargetAlpha, openDuration * 0.85f).SetEase(Ease.OutQuad));
        }

        if (popupFrame != null)
        {
            popupFrame.DOKill(false);
            popupFrame.localScale = Vector3.one * 0.82f;
            activeSequence.Join(popupFrame.DOScale(Vector3.one, openDuration).SetEase(Ease.OutBack));

            if (popupFrame.TryGetComponent(out CanvasGroup frameGroup))
            {
                frameGroup.alpha = 0f;
                activeSequence.Join(frameGroup.DOFade(1f, openDuration * 0.7f));
            }
        }
    }

    private void OnInfoClicked()
    {
        Action action = onInfoAction;
        Hide();
        action?.Invoke();
    }

    private void OnUseClicked()
    {
        if (useButton != null && !useButton.interactable) return;
        Action action = onUseAction;
        Hide();
        action?.Invoke();
    }
}
