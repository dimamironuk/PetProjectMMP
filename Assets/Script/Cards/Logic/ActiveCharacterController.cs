using System;
using UnityEngine;
using Zenject;

public class ActiveCharacterController : MonoBehaviour
{
    [Header("Boards")]
    [SerializeField] private PlayerBoard localBoard;
    [SerializeField] private PlayerBoard opponentBoard;

    [Header("UI")]
    [SerializeField] private PlayerProfileUI opponentProfileUI;

    [InjectOptional] private MatchNetworkController matchController;

    private NetworkPlayerState localState;
    private NetworkPlayerState opponentState;

    public event Action<CharacterUnit> LocalActiveCharacterChanged;

    public int LocalActiveSlot => localState != null ? localState.ActiveSlot : -1;

    public CharacterUnit LocalActiveUnit
    {
        get
        {
            int slotIndex = LocalActiveSlot;
            if (localBoard == null || localBoard.Slots == null || slotIndex < 0 || slotIndex >= localBoard.Slots.Count)
                return null;

            CharacterSlot slot = localBoard.Slots[slotIndex];
            return slot != null && slot.Unit != null && slot.Unit.IsAlive ? slot.Unit : null;
        }
    }

    public bool IsMyTurn
    {
        get
        {
            if (matchController == null || matchController.Runner == null) return false;
            return matchController.CurrentState == MatchState.PlayerTurn &&
                   matchController.Runner.LocalPlayer == matchController.ActivePlayer;
        }
    }

    private void OnDisable()
    {
        UnbindEvents();
    }

    public void BindNetworkStates(NetworkPlayerState local, NetworkPlayerState opponent)
    {
        UnbindEvents();

        localState = local;
        opponentState = opponent;

        if (opponentProfileUI != null && opponentState != null)
        {
            opponentState.ProfileUpdated += OnOpponentProfileUpdated;
            UpdateOpponentUI(opponentState.Nickname.ToString(), opponentState.Trophies);
        }

        if (localState != null)
        {
            localState.ActiveSlotChanged += OnLocalActiveSlotChanged;
            OnLocalActiveSlotChanged(localState.ActiveSlot);
        }

        if (opponentState != null)
        {
            opponentState.ActiveSlotChanged += OnOpponentActiveSlotChanged;
            if (opponentState.ActiveSlot >= 0)
                UpdateBoardActiveState(opponentBoard, opponentState.ActiveSlot);
        }
    }

    private void UnbindEvents()
    {
        if (localState != null)
            localState.ActiveSlotChanged -= OnLocalActiveSlotChanged;

        if (opponentState != null)
        {
            opponentState.ProfileUpdated -= OnOpponentProfileUpdated;
            opponentState.ActiveSlotChanged -= OnOpponentActiveSlotChanged;
        }
    }

    private void OnOpponentProfileUpdated()
    {
        if (opponentState != null)
            UpdateOpponentUI(opponentState.Nickname.ToString(), opponentState.Trophies);
    }

    private void OnLocalActiveSlotChanged(int slotIndex)
    {
        UpdateBoardActiveState(localBoard, slotIndex);
        LocalActiveCharacterChanged?.Invoke(LocalActiveUnit);
    }

    private void OnOpponentActiveSlotChanged(int slotIndex)
    {
        UpdateBoardActiveState(opponentBoard, slotIndex);
    }

    public void OnSlotClicked(int slotIndex)
    {
        if (!IsMyTurn || localState == null || localBoard == null) return;
        if (slotIndex < 0 || slotIndex >= localBoard.Slots.Count) return;
        if (localBoard.Slots[slotIndex] == null || localBoard.Slots[slotIndex].IsEmpty) return;
        localState.RPC_SelectActiveCharacter(slotIndex);
    }

    private void UpdateOpponentUI(string nickname, int trophies)
    {
        if (opponentProfileUI != null && !string.IsNullOrEmpty(nickname))
            opponentProfileUI.UpdateProfile(nickname, trophies);
    }

    private void UpdateBoardActiveState(PlayerBoard board, int activeIndex)
    {
        if (board != null)
            board.SetActiveCharacterSlot(activeIndex);
    }
}
