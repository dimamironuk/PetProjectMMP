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
    [InjectOptional(Id = BoardIds.Local)] private PlayerBoard boundLocalBoard;

    private NetworkPlayerState localState;
    private NetworkPlayerState opponentState;

    public event Action<CharacterUnit> LocalActiveCharacterChanged;

    public int LocalActiveSlot => localState != null ? localState.ActiveSlot : -1;

    public PlayerBoard LocalBoard => ResolveLocalBoard();
    public PlayerBoard OpponentBoard => opponentBoard;

    public CharacterUnit LocalActiveUnit
    {
        get
        {
            PlayerBoard resolvedBoard = ResolveLocalBoard();
            int slotIndex = LocalActiveSlot;
            if (resolvedBoard == null || resolvedBoard.Slots == null || slotIndex < 0 || slotIndex >= resolvedBoard.Slots.Count)
                return null;

            CharacterSlot slot = resolvedBoard.Slots[slotIndex];
            return slot != null && slot.Unit != null && slot.Unit.IsAlive ? slot.Unit : null;
        }
    }

    public int OpponentActiveSlot => opponentState != null ? opponentState.ActiveSlot : -1;

    public CharacterUnit OpponentActiveUnit
    {
        get
        {
            int slotIndex = OpponentActiveSlot;
            if (opponentBoard == null || opponentBoard.Slots == null || slotIndex < 0 || slotIndex >= opponentBoard.Slots.Count)
                return null;

            CharacterSlot slot = opponentBoard.Slots[slotIndex];
            return slot != null && slot.Unit != null && slot.Unit.IsAlive ? slot.Unit : null;
        }
    }

    public bool IsMyTurn
    {
        get
        {
            MatchNetworkController resolvedController = ResolveMatchController();
            return resolvedController != null && resolvedController.IsLocalPlayersTurn;
        }
    }

    private PlayerBoard ResolveLocalBoard()
    {
        if (boundLocalBoard != null)
            localBoard = boundLocalBoard;

        return localBoard;
    }

    private MatchNetworkController ResolveMatchController()
    {
        if (matchController == null)
            matchController = FindObjectOfType<MatchNetworkController>();

        return matchController;
    }

    public bool TrySelectCharacter(CharacterUnit unit, PlayerBoard sourceBoard = null)
    {
        if (unit == null || !unit.IsAlive || !IsMyTurn || localState == null)
            return false;

        PlayerBoard resolvedBoard = ResolveLocalBoard();
        if (resolvedBoard == null)
            return false;

        if (sourceBoard != null && sourceBoard != resolvedBoard)
            return false;

        if (!resolvedBoard.HasUnit(unit))
            return false;

        int slotIndex = resolvedBoard.IndexOf(unit);
        if (slotIndex < 0)
            return false;

        OnSlotClicked(slotIndex);
        return true;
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
        UpdateBoardActiveState(ResolveLocalBoard(), slotIndex);
        LocalActiveCharacterChanged?.Invoke(LocalActiveUnit);
    }

    private void OnOpponentActiveSlotChanged(int slotIndex)
    {
        UpdateBoardActiveState(opponentBoard, slotIndex);
    }

    public void OnSlotClicked(int slotIndex)
    {
        PlayerBoard resolvedBoard = ResolveLocalBoard();
        if (!IsMyTurn || localState == null || resolvedBoard == null || resolvedBoard.Slots == null) return;
        if (slotIndex < 0 || slotIndex >= resolvedBoard.Slots.Count) return;
        if (resolvedBoard.Slots[slotIndex] == null || resolvedBoard.Slots[slotIndex].IsEmpty) return;
        CharacterUnit slotUnit = resolvedBoard.Slots[slotIndex].Unit;
        if (slotUnit == null || !slotUnit.IsAlive) return;
        if (localState.ActiveSlot == slotIndex) return;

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
