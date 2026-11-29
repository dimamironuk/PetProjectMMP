using System.Globalization;
using TMPro;
using UnityEngine;
using Zenject;

public class MainMenuResourcesPresenter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nicknameText;
    [SerializeField] private TextMeshProUGUI trophiesText;
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI ticketsText;

    private IPlayerDataService playerDataService;

    [Inject]
    public void Construct(IPlayerDataService playerDataService)
    {
        this.playerDataService = playerDataService;
    }

    private void OnEnable()
    {
        if (playerDataService == null) return;

        playerDataService.DataChanged += UpdateUI;
        UpdateUI();
    }

    private void OnDisable()
    {
        if (playerDataService != null)
            playerDataService.DataChanged -= UpdateUI;
    }

    private void UpdateUI()
    {
        if (playerDataService == null) return;

        if (nicknameText != null) nicknameText.text = playerDataService.Nickname;
        if (trophiesText != null) trophiesText.text = FormatValue(playerDataService.Trophies);
        if (coinsText != null) coinsText.text = FormatValue(playerDataService.Coins);
        if (ticketsText != null) ticketsText.text = FormatValue(playerDataService.Tickets);
    }

    private static string FormatValue(int value)
    {
        return Mathf.Max(0, value).ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", " ");
    }
}
