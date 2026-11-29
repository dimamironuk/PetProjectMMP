using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

public class MatchResultController : MonoBehaviour
{
    [Header("Result UI Panels")]
    [SerializeField] private GameObject resultOverlay;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text trophyDeltaText;
    [SerializeField] private Button menuButton;

    [Header("Trophy Rewards")]
    [SerializeField] private int trophiesForWin = 25;
    [SerializeField] private int trophiesForLoss = -15;

    [InjectOptional] private IPlayerDataService playerData;

    private bool processed;

    private void Awake()
    {
        if (resultOverlay != null)
            resultOverlay.SetActive(false);

        if (menuButton != null)
            menuButton.onClick.AddListener(OnMenuButtonClicked);
    }

    public void ProcessMatchEnd(bool isWinner)
    {
        if (processed) return;
        processed = true;

        int delta = isWinner ? trophiesForWin : trophiesForLoss;

        if (resultOverlay != null)
            resultOverlay.SetActive(true);

        if (resultTitleText != null)
            resultTitleText.text = isWinner ? "ПЕРЕМОГА!" : "ПОРАЗКА";

        if (trophyDeltaText != null)
            trophyDeltaText.text = isWinner ? $"+{delta} Кубків" : $"{delta} Кубків";

        if (playerData != null)
        {
            playerData.AddTrophies(
                delta,
                newTrophies => Debug.Log($"[MatchResult] Кубки успішно збережено: {newTrophies}"),
                error => Debug.LogError($"[MatchResult] Помилка збереження у PlayFab: {error}")
            );
        }
    }

    private async void OnMenuButtonClicked()
    {
        if (menuButton != null)
            menuButton.interactable = false;

        var runner = FindObjectOfType<NetworkRunner>();
        if (runner != null)
        {
            await runner.Shutdown();
        }

        SceneManager.LoadScene(0);
    }
}