using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ShopCurrency
{
    Coins,
    Crystals,
    RealMoney
}

public enum ShopRewardType
{
    Coins,
    Crystals,
    ElementToken,
    StarterPack
}

public class ShopItemUI : MonoBehaviour
{
    [Header("What the player gets")]
    public ShopRewardType rewardType = ShopRewardType.Coins;
    [Min(1)] public int rewardAmount = 100;
    public ElementData element;
    [Min(0)] public int starterPackCoins = 1000;
    [Min(0)] public int starterPackCrystals = 100;

    [Header("Price")]
    public ShopCurrency currency = ShopCurrency.Coins;
    [Min(1)] public int price = 10;
    public string realMoneyPrice = "$2.99";

    [Header("UI References")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Image currencyIcon;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private Sprite coinIcon;
    [SerializeField] private Sprite crystalIcon;
    [SerializeField] private RectTransform animatedContent;

    private ShopUIController owner;

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (animatedContent == null) animatedContent = transform as RectTransform;
        RefreshVisuals();
    }

    private void OnValidate()
    {
        if (priceText != null)
            priceText.text = currency == ShopCurrency.RealMoney ? realMoneyPrice : FormatValue(price);

        if (amountText != null && rewardType != ShopRewardType.StarterPack)
            amountText.text = "x" + FormatValue(rewardAmount);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClicked);
        if (animatedContent != null) animatedContent.DOKill();
    }

    public void Bind(ShopUIController controller)
    {
        owner = controller;

        if (button == null) button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveListener(OnClicked);
            button.onClick.AddListener(OnClicked);
        }

        RefreshVisuals();
    }

    public void RefreshVisuals()
    {
        if (priceText != null)
            priceText.text = currency == ShopCurrency.RealMoney ? realMoneyPrice : FormatValue(price);

        if (currencyIcon != null)
        {
            Sprite icon = currency == ShopCurrency.Coins ? coinIcon :
                          currency == ShopCurrency.Crystals ? crystalIcon : null;
            currencyIcon.sprite = icon;
            currencyIcon.gameObject.SetActive(icon != null);
        }

        if (amountText != null)
        {
            bool showAmount = rewardType != ShopRewardType.StarterPack;
            amountText.gameObject.SetActive(showAmount);
            if (showAmount) amountText.text = "x" + FormatValue(rewardAmount);
        }
    }

    public void PlayPurchaseAnimation()
    {
        if (animatedContent == null) return;

        animatedContent.DOKill();
        animatedContent.localScale = Vector3.one;
        animatedContent.DOPunchScale(Vector3.one * 0.08f, 0.28f, 7, 0.55f);
    }

    public void PlayDeniedAnimation()
    {
        if (animatedContent == null) return;

        animatedContent.DOKill();
        animatedContent.localScale = Vector3.one;
        animatedContent.DOShakeAnchorPos(0.3f, new Vector2(10f, 0f), 20, 0f);
    }

    private void OnClicked()
    {
        if (owner != null)
            owner.TryBuy(this);
    }

    private static string FormatValue(int value)
    {
        return Mathf.Max(0, value).ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", " ");
    }
}
