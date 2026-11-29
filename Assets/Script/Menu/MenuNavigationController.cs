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

    [Header("Swipe Thresholds")]
    [SerializeField] private float swipeThreshold = 50f;

    private int currentPageIndex;
    private float dragStartPositionX;
    private float containerStartPositionX;
    private Tween moveTween;
    private bool isSwipeEnabled = true;

    private void Awake()
    {
        if (shopButton != null) shopButton.onClick.AddListener(() => SwitchToPage((int)MenuPage.Shop));
        if (mainButton != null) mainButton.onClick.AddListener(() => SwitchToPage((int)MenuPage.Main));
        if (deckButton != null) deckButton.onClick.AddListener(() => SwitchToPage((int)MenuPage.Deck));

        currentPageIndex = (int)initialPage;
        SnapToPage(currentPageIndex, immediate: true);
    }

    public void SetSwipeEnabled(bool enabled)
    {
        isSwipeEnabled = enabled;
        UpdateBottomBarButtons();
    }

    public void SwitchToPage(int pageIndex)
    {
        if (!isSwipeEnabled) return;

        pageIndex = Mathf.Clamp(pageIndex, 0, 2);
        currentPageIndex = pageIndex;
        SnapToPage(currentPageIndex, immediate: false);
    }

    private void SnapToPage(int index, bool immediate)
    {
        float targetX = (1 - index) * pageWidth;
        moveTween?.Kill();

        if (immediate)
        {
            pagesContainer.anchoredPosition = new Vector2(targetX, pagesContainer.anchoredPosition.y);
        }
        else
        {
            moveTween = pagesContainer.DOAnchorPosX(targetX, transitionDuration)
                .SetEase(transitionEase);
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
        if (!isSwipeEnabled) return;

        dragStartPositionX = eventData.position.x;
        containerStartPositionX = pagesContainer.anchoredPosition.x;
        moveTween?.Kill();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isSwipeEnabled) return;

        float deltaX = eventData.position.x - dragStartPositionX;
        pagesContainer.anchoredPosition = new Vector2(containerStartPositionX + deltaX, pagesContainer.anchoredPosition.y);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isSwipeEnabled) return;

        float deltaX = eventData.position.x - dragStartPositionX;

        if (Mathf.Abs(deltaX) > swipeThreshold)
        {
            if (deltaX < 0 && currentPageIndex < 2)
            {
                currentPageIndex++;
            }
            else if (deltaX > 0 && currentPageIndex > 0)
            {
                currentPageIndex--;
            }
        }

        SnapToPage(currentPageIndex, immediate: false);
    }
}