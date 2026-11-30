using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Zenject;

public class ShopUIController : MonoBehaviour
{
    [Serializable]
    private class ShopOfferEntry
    {
        public ElementData element;
        public Sprite resourceSprite;
        [Min(1)] public int pricePerToken = 100;
    }

    [Header("Shop Setup")]
    [SerializeField] private Transform offersRoot;
    [SerializeField] private ShopOfferUI offerPrefab;
    [SerializeField] private ShopOfferEntry[] shopOffers;

    [Header("Shop Header")]
    [SerializeField] private TMP_Text coinsBalanceText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private string purchaseSuccessMessage = "PURCHASE SUCCESSFUL";
    [SerializeField] private string purchaseFailedMessage = "PURCHASE FAILED";

    private readonly List<ShopOfferUI> spawnedOffers = new List<ShopOfferUI>();
    private readonly List<ShopOfferEntry> spawnedEntries = new List<ShopOfferEntry>();
    private IPlayerDataService playerDataService;
    private bool isSubscribed;
    private bool offersCreated;

    [Inject]
    public void Construct(IPlayerDataService service)
    {
        playerDataService = service;

        if (isActiveAndEnabled)
            ActivateShop();
    }

    private void OnEnable()
    {
        ActivateShop();
    }

    private void OnDisable()
    {
        DeactivateShop();
    }

    private void OnDestroy()
    {
        DeactivateShop();
    }

    public void RebuildShop()
    {
        ClearSpawnedOffers();
        offersCreated = false;

        if (playerDataService != null)
            CreateOffers();

        RefreshShop();
    }

    public void RefreshShop()
    {
        if (playerDataService == null)
            return;

        if (coinsBalanceText != null)
            coinsBalanceText.text = FormatValue(playerDataService.Coins);

        for (int i = 0; i < spawnedOffers.Count; i++)
        {
            if (spawnedOffers[i] != null)
                spawnedOffers[i].Refresh();
        }
    }

    private void ActivateShop()
    {
        if (playerDataService == null)
            return;

        if (!isSubscribed)
        {
            playerDataService.DataChanged += HandleDataChanged;
            isSubscribed = true;
        }

        if (!offersCreated)
            CreateOffers();
        else
            BindSpawnedOffers();

        RefreshShop();

        if (statusText != null)
            statusText.text = string.Empty;
    }

    private void DeactivateShop()
    {
        if (isSubscribed && playerDataService != null)
        {
            playerDataService.DataChanged -= HandleDataChanged;
            isSubscribed = false;
        }

        for (int i = 0; i < spawnedOffers.Count; i++)
        {
            if (spawnedOffers[i] != null)
                spawnedOffers[i].Unbind();
        }
    }

    private void CreateOffers()
    {
        if (offersCreated || offersRoot == null || offerPrefab == null || shopOffers == null)
            return;

        HashSet<ElementData> uniqueElements = new HashSet<ElementData>();

        for (int i = 0; i < shopOffers.Length; i++)
        {
            ShopOfferEntry entry = shopOffers[i];

            if (entry == null || entry.element == null || !uniqueElements.Add(entry.element))
                continue;

            ShopOfferUI offer = Instantiate(offerPrefab, offersRoot);
            offer.gameObject.SetActive(true);
            spawnedOffers.Add(offer);
            spawnedEntries.Add(entry);

            offer.Setup(
                entry.element,
                entry.resourceSprite,
                Mathf.Max(1, entry.pricePerToken),
                playerDataService,
                HandlePurchaseResult);
        }

        offersCreated = true;
    }

    private void BindSpawnedOffers()
    {
        int count = Mathf.Min(spawnedOffers.Count, spawnedEntries.Count);

        for (int i = 0; i < count; i++)
        {
            if (spawnedOffers[i] == null || spawnedEntries[i] == null)
                continue;

            ShopOfferEntry entry = spawnedEntries[i];
            spawnedOffers[i].Setup(
                entry.element,
                entry.resourceSprite,
                Mathf.Max(1, entry.pricePerToken),
                playerDataService,
                HandlePurchaseResult);
        }
    }

    private void ClearSpawnedOffers()
    {
        for (int i = spawnedOffers.Count - 1; i >= 0; i--)
        {
            if (spawnedOffers[i] == null)
                continue;

            spawnedOffers[i].Unbind();
            Destroy(spawnedOffers[i].gameObject);
        }

        spawnedOffers.Clear();
        spawnedEntries.Clear();
    }

    private void HandleDataChanged()
    {
        RefreshShop();
    }

    private void HandlePurchaseResult(bool success)
    {
        if (statusText == null)
            return;

        statusText.text = success ? purchaseSuccessMessage : purchaseFailedMessage;
        statusText.color = success
            ? new Color(0.34f, 0.72f, 0.38f, 1f)
            : new Color(0.86f, 0.22f, 0.18f, 1f);
    }

    private static string FormatValue(int value)
    {
        return Mathf.Max(0, value).ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", " ");
    }
}
