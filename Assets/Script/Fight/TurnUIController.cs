using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class TurnUIController : MonoBehaviour
{
    [SerializeField] private Button endTurnButton;
    [SerializeField] private TMP_Text endTurnButtonText;
    [SerializeField] private TMP_Text turnStatusText;

    [InjectOptional] private MatchNetworkController matchController;

    public event Action EndTurnRequested;

    private void Awake()
    {
        if (endTurnButton != null)
            endTurnButton.onClick.AddListener(OnEndTurnClicked);
    }

    private float nextControllerSearchTime;
    private bool hasStatus;
    private string lastStatusMessage;
    private bool lastStatusInteractable;

    private void OnDestroy()
    {
        if (endTurnButton != null)
            endTurnButton.onClick.RemoveListener(OnEndTurnClicked);
    }

    private void Update()
    {
        if (matchController == null)
        {
            if (Time.unscaledTime < nextControllerSearchTime)
                return;

            nextControllerSearchTime = Time.unscaledTime + 0.5f;
            matchController = FindObjectOfType<MatchNetworkController>();
        }

        if (matchController == null || !matchController.IsNetworkReady)
            return;

        switch (matchController.CurrentState)
        {
            case MatchState.Preparation:
                SetTurnStatus("PREPARING...", false);
                break;

            case MatchState.MatchIntro:
                SetTurnStatus("GET READY...", false);
                break;

            case MatchState.EnergyRoll:
                SetTurnStatus("ENERGY ROLL...", false);
                break;

            case MatchState.PlayerTurn:
                bool isMyTurn = matchController.Runner.LocalPlayer == matchController.ActivePlayer;
                SetTurnStatus(isMyTurn ? "YOUR TURN" : "OPPONENT'S TURN", isMyTurn);
                break;

            case MatchState.RoundEnd:
                SetTurnStatus("ROUND END", false);
                break;

            case MatchState.GameOver:
                SetTurnStatus("MATCH OVER", false);
                break;
        }
    }

    private void OnEndTurnClicked()
    {
        if (matchController != null && matchController.IsLocalPlayersTurn)
            matchController.RPC_RequestEndTurn();

        EndTurnRequested?.Invoke();
    }

    public void SetTurnStatus(string statusMessage, bool isInteractable)
    {
        if (hasStatus && lastStatusMessage == statusMessage && lastStatusInteractable == isInteractable)
            return;

        hasStatus = true;
        lastStatusMessage = statusMessage;
        lastStatusInteractable = isInteractable;

        if (turnStatusText != null)
            turnStatusText.text = statusMessage;

        if (endTurnButton != null)
            endTurnButton.interactable = isInteractable;

        if (endTurnButtonText != null)
            endTurnButtonText.text = isInteractable ? "END TURN" : "WAIT";
    }
}
