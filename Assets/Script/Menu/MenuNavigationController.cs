using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuNavigationController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public enum MenuPage { Shop = 0, Main = 1, Deck = 2 }

    [Header("Page Setup")]
    [SerializeField] private RectTransform pagesContainer;
    [SerializeField] private MenuPage initialPage = MenuPage.Main;
    [SerializeField] private float pageWidth = 1080f;
    [SerializeField] private float transitionDuration = 0.35f;
    [SerializeField] private Ease transitionEase = Ease.OutCubic;

    [Header("Bottom Bar Buttons")]
    [SerializeField] private Button shopButton;
    [SerializeField] private Button mainButton;
    [SerializeField] private Button deckButton;

    [Header("Swipe")]
    [SerializeField, Range(0.05f, 0.5f)] private float swipeThresholdPercent = 0.15f;
    [SerializeField] private float flickVelocity = 600f;
    [SerializeField, Range(0f, 1f)] private float edgeResistance = 0.3f;

    private const int PageCount = 3;

    private int currentPageIndex;
    private Tween moveTween;
    private bool isSwipeEnabled = true;
    private bool isDragging;
    private float dragVelocityX;
    private float dragTotalX;
    private Canvas rootCanvas;

    private void Awake()
    {
        rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null)
            rootCanvas = rootCanvas.rootCanvas;

        if (shopButton != null) shopButton.onClick.AddListener(() => SwitchToPage((int)MenuPage.Shop));
        if (mainButton != null) mainButton.onClick.AddListener(() => SwitchToPage((int)MenuPage.Main));
        if (deckButton != null) deckButton.onClick.AddListener(() => SwitchToPage((int)MenuPage.Deck));

        currentPageIndex = (int)initialPage;
        SnapToPage(currentPageIndex, true);
        AttachScrollForwarders();
    }

    private void OnDestroy()
    {
        moveTween?.Kill();
    }

    private void OnDisable()
    {
        isDragging = false;
    }

    public void SetSwipeEnabled(bool enabled)
    {
        isSwipeEnabled = enabled;
        if (!enabled && isDragging)
        {
            isDragging = false;
            SnapToPage(currentPageIndex, false);
        }

        UpdateBottomBarButtons();
    }

    public void SwitchToPage(int pageIndex)
    {
        if (!isSwipeEnabled) return;

        currentPageIndex = Mathf.Clamp(pageIndex, 0, PageCount - 1);
        SnapToPage(currentPageIndex, false);
    }

    private void AttachScrollForwarders()
    {
        if (pagesContainer == null) return;

        ScrollRect[] scrollRects = pagesContainer.GetComponentsInChildren<ScrollRect>(true);
        for (int i = 0; i < scrollRects.Length; i++)
        {
            if (scrollRects[i].GetComponentInParent<TMPro.TMP_Dropdown>() != null) continue;
            AttachForwarder(scrollRects[i].gameObject);
        }

        CreateSwipeCatcher();

        Selectable[] selectables = pagesContainer.GetComponentsInChildren<Selectable>(true);
        for (int i = 0; i < selectables.Length; i++)
        {
            if (selectables[i] is Slider || selectables[i] is Scrollbar || selectables[i] is TMPro.TMP_Dropdown || selectables[i] is TMPro.TMP_InputField)
                continue;

            AttachForwarder(selectables[i].gameObject);
        }
    }

    private void CreateSwipeCatcher()
    {
        RectTransform parent = pagesContainer.parent as RectTransform;
        if (parent == null || parent.Find("SwipeCatcher") != null) return;

        GameObject catcher = new GameObject("SwipeCatcher", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = catcher.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = catcher.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = true;

        AttachForwarder(catcher);
    }

    private void AttachForwarder(GameObject target)
    {
        if (target.GetComponent<MenuSwipeScrollForwarder>() != null) return;

        MenuSwipeScrollForwarder forwarder = target.AddComponent<MenuSwipeScrollForwarder>();
        forwarder.Initialize(this);
    }

    private float GetScaleFactor()
    {
        return rootCanvas != null && rootCanvas.scaleFactor > 0f ? rootCanvas.scaleFactor : 1f;
    }

    private float GetPageX(int index)
    {
        return (1 - index) * pageWidth;
    }

    private void SnapToPage(int index, bool immediate)
    {
        if (pagesContainer == null) return;

        float targetX = GetPageX(index);
        moveTween?.Kill();

        if (immediate)
        {
            pagesContainer.anchoredPosition = new Vector2(targetX, pagesContainer.anchoredPosition.y);
        }
        else
        {
            moveTween = pagesContainer.DOAnchorPosX(targetX, transitionDuration)
                .SetEase(transitionEase)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        UpdateBottomBarButtons();
    }

    private void UpdateBottomBarButtons()
    {
        if (shopButton != null) shopButton.interactable = isSwipeEnabled && currentPageIndex != (int)MenuPage.Shop;
        if (mainButton != null) mainButton.interactable = isSwipeEnabled && currentPageIndex != (int)MenuPage.Main;
        if (deckButton != null) deckButton.interactable = isSwipeEnabled && currentPageIndex != (int)MenuPage.Deck;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!isSwipeEnabled || pagesContainer == null) return;

        isDragging = true;
        dragVelocityX = 0f;
        dragTotalX = 0f;
        moveTween?.Kill();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !isSwipeEnabled || pagesContainer == null) return;

        float deltaX = eventData.delta.x / GetScaleFactor();
        dragTotalX += deltaX;

        if (Time.unscaledDeltaTime > 0f)
        {
            float instantVelocity = deltaX / Time.unscaledDeltaTime;
            dragVelocityX = Mathf.Lerp(dragVelocityX, instantVelocity, 0.35f);
        }

        float minX = GetPageX(PageCount - 1);
        float maxX = GetPageX(0);
        float currentX = pagesContainer.anchoredPosition.x;
        float nextX = currentX + deltaX;

        if (nextX > maxX || nextX < minX)
            nextX = currentX + deltaX * edgeResistance;

        pagesContainer.anchoredPosition = new Vector2(nextX, pagesContainer.anchoredPosition.y);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;
        if (!isSwipeEnabled || pagesContainer == null) return;

        float distanceThreshold = pageWidth * swipeThresholdPercent;
        int targetIndex = currentPageIndex;

        bool flickedLeft = dragVelocityX < -flickVelocity;
        bool flickedRight = dragVelocityX > flickVelocity;

        if (dragTotalX < -distanceThreshold || flickedLeft)
            targetIndex++;
        else if (dragTotalX > distanceThreshold || flickedRight)
            targetIndex--;

        currentPageIndex = Mathf.Clamp(targetIndex, 0, PageCount - 1);
        SnapToPage(currentPageIndex, false);
    }
}
