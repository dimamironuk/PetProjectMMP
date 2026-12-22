using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Zenject;

public class ShopUIController : MonoBehaviour
{
    [Header("Balance")]
    [SerializeField] private TMP_Text coinsBalanceText;
    [SerializeField] private TMP_Text crystalsBalanceText;

    [Header("Popup")]
    [SerializeField] private ShopToastUI toast;

    [Header("Messages")]
    [SerializeField] private string notEnoughCoinsMessage = "Not enough coins";
    [SerializeField] private string notEnoughCrystalsMessage = "Not enough crystals";
    [SerializeField] private string maxCapacityMessage = "You already have the maximum amount";
    [SerializeField] private string donationUnavailableMessage = "Donations are temporarily unavailable";
    [SerializeField] private string purchaseSuccessMessage = "Purchase successful!";

    private readonly List<ShopItemUI> items = new List<ShopItemUI>();
    private IPlayerDataService playerDataService;
    private bool isSubscribed;

    [Inject]
    public void Construct(IPlayerDataService service)
    {
        playerDataService = service;

        if (isActiveAndEnabled)
            Activate();
    }

    private void OnEnable()
    {
        Activate();
    }

    private void OnDisable()
    {
        Deactivate();
    }

    private void OnDestroy()
    {
        Deactivate();
    }

    private void Activate()
    {
        items.Clear();
        GetComponentsInChildren(true, items);

        for (int i = 0; i < items.Count; i++)
            items[i].Bind(this);

        if (playerDataService != null && !isSubscribed)
        {
            playerDataService.DataChanged += RefreshBalance;
            isSubscribed = true;
        }

        RefreshBalance();
    }

    private void Deactivate()
    {
        if (isSubscribed && playerDataService != null)
        {
            playerDataService.DataChanged -= RefreshBalance;
            isSubscribed = false;
        }
    }

    private void RefreshBalance()
    {
        if (playerDataService == null) return;

        if (coinsBalanceText != null)
            coinsBalanceText.text = FormatValue(playerDataService.Coins);

        if (crystalsBalanceText != null)
            crystalsBalanceText.text = FormatValue(playerDataService.Tickets);
    }

    public void TryBuy(ShopItemUI item)
    {
        if (item == null) return;

        if (item.currency == ShopCurrency.RealMoney)
        {
            Deny(item, donationUnavailableMessage);
            return;
        }

        if (playerDataService == null)
        {
            Deny(item, "Shop is not ready yet");
            return;
        }

        int balance = item.currency == ShopCurrency.Coins ? playerDataService.Coins : playerDataService.Tickets;
        if (balance < item.price)
        {
            Deny(item, item.currency == ShopCurrency.Coins ? notEnoughCoinsMessage : notEnoughCrystalsMessage);
            return;
        }

        if (item.rewardType == ShopRewardType.ElementToken)
        {
            if (item.element == null)
            {
                Deny(item, "Item is not configured");
                return;
            }

            int current = playerDataService.GetElementResource(item.element);
            int max = playerDataService.GetElementResourceMax(item.element);
            if ((long)current + item.rewardAmount > max)
            {
                Deny(item, maxCapacityMessage);
                return;
            }
        }

        if (item.currency == ShopCurrency.Coins)
            playerDataService.AddCoins(-item.price);
        else
            playerDataService.AddTickets(-item.price);

        switch (item.rewardType)
        {
            case ShopRewardType.Coins:
                playerDataService.AddCoins(item.rewardAmount);
                break;
            case ShopRewardType.Crystals:
                playerDataService.AddTickets(item.rewardAmount);
                break;
            case ShopRewardType.ElementToken:
                playerDataService.AddElementResource(item.element, item.rewardAmount);
                break;
            case ShopRewardType.StarterPack:
                playerDataService.AddCoins(item.starterPackCoins);
                playerDataService.AddTickets(item.starterPackCrystals);
                break;
        }

        item.PlayPurchaseAnimation();
        ShowToast(purchaseSuccessMessage);
    }

    private void Deny(ShopItemUI item, string message)
    {
        item.PlayDeniedAnimation();
        ShowToast(message);
    }

    private void ShowToast(string message)
    {
        if (toast != null)
            toast.Show(message);
        else
            Debug.Log("[Shop] " + message, this);
    }

    private static string FormatValue(int value)
    {
        return Mathf.Max(0, value).ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", " ");
    }
}
