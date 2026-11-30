using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopOfferUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button buyButton;
    [SerializeField] private RectTransform animatedContent;

    [Header("Animation")]
    [SerializeField] private float purchasePunchScale = 0.08f;
    [SerializeField] private float purchasePunchDuration = 0.28f;

    private ElementData element;
    private Sprite resourceSprite;
    private int pricePerToken;
    private IPlayerDataService playerDataService;
    private Action<bool> purchaseResult;
    private Tween feedbackTween;
    private bool isBound;

    private void Awake()
    {
        ResolveReferences();
        Refresh();
    }

    private void OnDestroy()
    {
        feedbackTween?.Kill();

        if (buyButton != null)
            buyButton.onClick.RemoveListener(OnBuyClicked);

        if (animatedContent != null)
            animatedContent.DOKill();
    }

    public void Setup(
        ElementData resource,
        Sprite sprite,
        int price,
        IPlayerDataService service,
        Action<bool> onPurchaseResult)
    {
        ResolveReferences();

        if (buyButton != null)
            buyButton.onClick.RemoveListener(OnBuyClicked);

        element = resource;
        resourceSprite = sprite;
        pricePerToken = Mathf.Max(1, price);
        playerDataService = service;
        purchaseResult = onPurchaseResult;
        isBound = true;

        if (buyButton != null)
            buyButton.onClick.AddListener(OnBuyClicked);

        Refresh();
    }

    public void Unbind()
    {
        if (buyButton != null)
            buyButton.onClick.RemoveListener(OnBuyClicked);

        playerDataService = null;
        purchaseResult = null;
        isBound = false;
    }

    public void Refresh()
    {
        ResolveReferences();

        if (iconImage != null)
        {
            iconImage.sprite = resourceSprite;
            iconImage.enabled = resourceSprite != null;
        }

        if (priceText != null)
            priceText.text = element != null ? FormatValue(pricePerToken) : string.Empty;

        if (buyButton != null)
        {
            buyButton.interactable = isBound && playerDataService != null && element != null &&
                playerDataService.CanPurchaseElementResource(element, 1, pricePerToken);
        }
    }

    private void OnBuyClicked()
    {
        if (!isBound || playerDataService == null || element == null)
            return;

        bool hasCoins = playerDataService.Coins >= pricePerToken;
        bool hasRoom = playerDataService.GetElementResource(element) <
                       playerDataService.GetElementResourceMax(element);

        bool purchased = playerDataService.TryPurchaseElementResource(element, 1, pricePerToken);

        ShowFeedback(
            purchased ? "PURCHASED" : !hasRoom ? "MAX CAPACITY" : !hasCoins ? "NOT ENOUGH COINS" : "PURCHASE FAILED",
            purchased);

        if (animatedContent != null)
        {
            animatedContent.DOKill();
            animatedContent.localScale = Vector3.one;
            animatedContent.DOPunchScale(Vector3.one * purchasePunchScale, purchasePunchDuration, 7, 0.55f);
        }

        Refresh();
        purchaseResult?.Invoke(purchased);
    }

    private void ShowFeedback(string message, bool success)
    {
        if (feedbackText == null)
            return;

        feedbackTween?.Kill();
        feedbackText.text = message;
        feedbackText.color = success
            ? new Color(0.28f, 0.68f, 0.34f, 1f)
            : new Color(0.82f, 0.18f, 0.16f, 1f);
        feedbackText.alpha = 1f;
        feedbackTween = feedbackText.DOFade(0f, 1.1f).SetDelay(0.85f);
    }

    private void ResolveReferences()
    {
        if (iconImage == null)
            iconImage = FindChild<Image>("Icon");

        if (priceText == null)
        {
            priceText = FindChild<TMP_Text>("Cost");

            if (priceText == null)
                priceText = FindTextInsideChild("Cost");
        }

        if (feedbackText == null)
            feedbackText = FindChild<TMP_Text>("FeedbackText");

        if (buyButton == null)
            buyButton = GetComponent<Button>();

        if (buyButton == null)
            buyButton = FindChild<Button>("BuyButton");

        if (buyButton == null)
            buyButton = GetComponentInChildren<Button>(true);

        if (animatedContent == null)
            animatedContent = transform as RectTransform;
    }

    private TMP_Text FindTextInsideChild(string childName)
    {
        Transform child = FindChildTransform(childName);
        return child != null ? child.GetComponentInChildren<TMP_Text>(true) : null;
    }

    private Transform FindChildTransform(string childName)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != transform && children[i].name == childName)
                return children[i];
        }

        return null;
    }

    private T FindChild<T>(string childName) where T : Component
    {
        Transform child = FindChildTransform(childName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private static string FormatValue(int value)
    {
        return Mathf.Max(0, value).ToString("N0").Replace(",", " ");
    }
}
