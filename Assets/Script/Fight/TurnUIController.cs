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

    private void Update()
    {
        if (matchController == null || matchController.Object == null || !matchController.Object.IsValid || matchController.Runner == null)
            return;

        switch (matchController.CurrentState)
        {
            case MatchState.Preparation:
                SetTurnStatus("œ≤ƒ√Œ“Œ¬ ¿...", false);
                break;

            case MatchState.EnergyRoll:
                SetTurnStatus("Œ◊≤ ”¬¿ÕÕﬂ ≈Õ≈–√≤Ø...", false);
                break;

            case MatchState.PlayerTurn:
                bool isMyTurn = matchController.Runner.LocalPlayer == matchController.ActivePlayer;
                SetTurnStatus(isMyTurn ? "“¬≤… ’≤ƒ" : "’≤ƒ —”œ≈–Õ» ¿", isMyTurn);
                break;

            case MatchState.RoundEnd:
                SetTurnStatus(" ≤Õ≈÷‹ –¿”Õƒ”", false);
                break;
        }
    }

    private void OnEndTurnClicked()
    {
        if (matchController != null && matchController.Object != null && matchController.Object.IsValid && matchController.Runner != null)
        {
            if (matchController.Runner.LocalPlayer == matchController.ActivePlayer)
            {
                matchController.RPC_RequestEndTurn();
            }
        }

        EndTurnRequested?.Invoke();
    }

    public void SetTurnStatus(string statusMessage, bool isInteractable)
    {
        if (turnStatusText != null)
            turnStatusText.text = statusMessage;

        if (endTurnButton != null)
            endTurnButton.interactable = isInteractable;

        if (endTurnButtonText != null)
            endTurnButtonText.text = isInteractable ? " ≤Õ◊»“» ’≤ƒ" : "’≤ƒ —”œ≈–Õ» ¿";
    }
}