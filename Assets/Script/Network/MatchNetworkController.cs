using System.Collections.Generic;
using Fusion;
using UnityEngine;

public enum MatchState
{
    Preparation,
    EnergyRoll,
    PlayerTurn,
    RoundEnd,
    GameOver
}

public class MatchNetworkController : NetworkBehaviour
{
    [Networked] private MatchState currentState { get; set; }

    public MatchState CurrentState
    {
        get => (Object != null && Object.IsValid) ? currentState : MatchState.Preparation;
        set
        {
            if (Object != null && Object.IsValid)
                currentState = value;
        }
    }

    [Networked] public PlayerRef ActivePlayer { get; set; }
    [Networked] public TickTimer NetworkTurnTimer { get; set; }
    [Networked] public TickTimer RoundRestartTimer { get; set; }
    [Networked] public int CurrentRound { get; set; }
    [Networked] public PlayerRef WinnerPlayer { get; set; }

    [SerializeField] private float turnDurationInSeconds = 90f;
    [SerializeField] private float roundRestartDelay = 2f;

    private bool isFirstTurnOfRound;
    private readonly List<NetworkPlayerState> playerStates = new List<NetworkPlayerState>();

    public override void Spawned()
    {
        NetworkPlayerState.StateSpawned += OnStateSpawned;
        NetworkPlayerState.StateDespawned += OnStateDespawned;

        playerStates.Clear();
        playerStates.AddRange(FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None));

        if (!HasStateAuthority) return;

        CurrentRound = 0;
        CurrentState = MatchState.Preparation;
        WinnerPlayer = PlayerRef.None;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        NetworkPlayerState.StateSpawned -= OnStateSpawned;
        NetworkPlayerState.StateDespawned -= OnStateDespawned;
        playerStates.Clear();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        switch (CurrentState)
        {
            case MatchState.Preparation:
                CheckAndStartMatch();
                break;
            case MatchState.EnergyRoll:
                CheckEnergyConfirmed();
                break;
            case MatchState.PlayerTurn:
                if (NetworkTurnTimer.Expired(Runner))
                    PassTurnInternal();
                break;
            case MatchState.RoundEnd:
                if (RoundRestartTimer.Expired(Runner))
                    StartNewRound();
                break;
        }
    }

    private void OnStateSpawned(NetworkPlayerState state)
    {
        if (state != null && !playerStates.Contains(state))
            playerStates.Add(state);
    }

    private void OnStateDespawned(NetworkPlayerState state)
    {
        playerStates.Remove(state);
    }

    private bool TryGetPlayers(out PlayerRef p1, out PlayerRef p2)
    {
        p1 = PlayerRef.None;
        p2 = PlayerRef.None;
        int count = 0;

        foreach (var player in Runner.ActivePlayers)
        {
            if (count == 0) p1 = player;
            else if (count == 1) p2 = player;
            count++;
        }

        return p1 != PlayerRef.None && p2 != PlayerRef.None;
    }

    private void CheckAndStartMatch()
    {
        if (!TryGetPlayers(out _, out _)) return;
        if (playerStates.Count < 2) return;

        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i] == null || !playerStates[i].IsReady)
                return;
        }

        AutoSelectInitialCharacters();
        StartNewRound();
    }

    private void AutoSelectInitialCharacters()
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            var state = playerStates[i];
            if (state != null && state.ActiveSlot < 0)
                state.ActiveSlot = 0;
        }
    }

    public void StartNewRound()
    {
        if (!HasStateAuthority) return;
        if (CurrentState == MatchState.GameOver) return;

        CurrentRound++;
        CurrentState = MatchState.EnergyRoll;
        isFirstTurnOfRound = true;
        RoundRestartTimer = TickTimer.None;

        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i] != null)
                playerStates[i].IsEnergyConfirmed = false;
        }
    }

    private void CheckEnergyConfirmed()
    {
        if (playerStates.Count < 2) return;

        bool allReady = true;
        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i] == null || !playerStates[i].IsEnergyConfirmed)
            {
                allReady = false;
                break;
            }
        }

        if (allReady)
        {
            StartPlayerTurnPhase();
        }
    }

    private void StartPlayerTurnPhase()
    {
        if (!TryGetPlayers(out var p1, out var p2)) return;

        CurrentState = MatchState.PlayerTurn;

        if (CurrentRound == 1)
        {
            bool hostStarts = ((p1.RawEncoded ^ Runner.SessionInfo.Name.GetHashCode()) & 1) == 0;
            ActivePlayer = hostStarts ? p1 : p2;
        }
        else
        {
            ActivePlayer = ActivePlayer == p1 ? p2 : p1;
        }

        NetworkTurnTimer = TickTimer.CreateFromSeconds(Runner, turnDurationInSeconds);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestEndTurn(RpcInfo info = default)
    {
        PlayerRef sender = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;

        if (sender != ActivePlayer) return;
        PassTurnInternal();
    }

    private void PassTurnInternal()
    {
        if (CurrentState == MatchState.GameOver) return;
        if (!TryGetPlayers(out var p1, out var p2)) return;

        PlayerRef nextPlayer = (ActivePlayer == p1) ? p2 : p1;

        if (isFirstTurnOfRound)
        {
            isFirstTurnOfRound = false;
            ActivePlayer = nextPlayer;
            NetworkTurnTimer = TickTimer.CreateFromSeconds(Runner, turnDurationInSeconds);
            return;
        }

        CurrentState = MatchState.RoundEnd;
        NetworkTurnTimer = TickTimer.None;
        RoundRestartTimer = TickTimer.CreateFromSeconds(Runner, roundRestartDelay);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ExecuteAbility(int attackerSlot, int targetSlot, int abilityIndex, RpcInfo info = default)
    {
        if (CurrentState != MatchState.PlayerTurn) return;

        PlayerRef sender = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;
        if (sender != ActivePlayer) return;

        if (!TryGetPlayers(out var p1, out var p2)) return;
        PlayerRef opponentRef = (sender == p1) ? p2 : p1;

        NetworkPlayerState attackerState = GetPlayerState(sender);
        NetworkPlayerState targetState = GetPlayerState(opponentRef);
        if (attackerState == null || targetState == null) return;

        RPC_BroadcastAbilityExecution(attackerState.Object.Id, attackerSlot, targetState.Object.Id, targetSlot, abilityIndex);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastAbilityExecution(NetworkId attackerStateId, int attackerSlot, NetworkId targetStateId, int targetSlot, int abilityIndex)
    {
        NetworkObject attackerStateObj = Runner.FindObject(attackerStateId);
        NetworkObject targetStateObj = Runner.FindObject(targetStateId);
        if (attackerStateObj == null || targetStateObj == null) return;

        bool isAttackerLocal = attackerStateObj.HasInputAuthority;

        PlayerBoard attackerBoard = null;
        PlayerBoard targetBoard = null;

        var allBoards = FindObjectsOfType<PlayerBoard>();
        if (allBoards.Length < 2) return;

        foreach (var b in allBoards)
        {
            bool isEnemy = b.gameObject.name.ToLower().Contains("enemy") || b.gameObject.name.ToLower().Contains("opponent");
            if (isAttackerLocal)
            {
                if (!isEnemy) attackerBoard = b;
                else targetBoard = b;
            }
            else
            {
                if (isEnemy) attackerBoard = b;
                else targetBoard = b;
            }
        }

        if (attackerBoard == null || targetBoard == null)
        {
            attackerBoard = allBoards[0];
            targetBoard = allBoards[1];
        }

        if (!IsValidSlot(attackerBoard, attackerSlot) || !IsValidSlot(targetBoard, targetSlot)) return;

        CharacterUnit attacker = attackerBoard.Slots[attackerSlot].Unit;
        CharacterUnit target = targetBoard.Slots[targetSlot].Unit;

        if (attacker == null || target == null || !attacker.IsAlive || !target.IsAlive) return;
        if (attacker.Data == null || attacker.Data.Abilities == null || abilityIndex >= attacker.Data.Abilities.Count) return;

        AbilityData ability = attacker.Data.Abilities[abilityIndex];

        if (attacker.TryGetComponent<CharacterUnitView>(out var attackerView))
            attackerView.PlayAttackAnimation();

        ApplyAbilityEffects(attacker, ability, target);

        if (HasStateAuthority)
        {
            AutoSwitchDeadActiveSlots();
            CheckMatchOver();
        }
    }

    private void AutoSwitchDeadActiveSlots()
    {
        var allBoards = FindObjectsOfType<PlayerBoard>();

        foreach (var state in playerStates)
        {
            if (state == null) continue;

            PlayerBoard board = null;
            foreach (var b in allBoards)
            {
                bool isEnemy = b.gameObject.name.ToLower().Contains("enemy") || b.gameObject.name.ToLower().Contains("opponent");
                if (state.HasInputAuthority ? !isEnemy : isEnemy)
                {
                    board = b;
                    break;
                }
            }

            if (board == null) continue;

            int currentActive = state.ActiveSlot;
            if (currentActive >= 0 && !IsSlotAlive(board, currentActive))
            {
                int nextSlot = GetFirstAliveSlotIndex(board);
                if (nextSlot != -1)
                {
                    state.ActiveSlot = nextSlot;
                }
            }
        }
    }

    private void CheckMatchOver()
    {
        if (!TryGetPlayers(out var p1, out var p2)) return;

        var allBoards = FindObjectsOfType<PlayerBoard>();
        PlayerBoard p1Board = null;
        PlayerBoard p2Board = null;

        foreach (var b in allBoards)
        {
            bool isEnemyBoard = b.gameObject.name.ToLower().Contains("enemy") || b.gameObject.name.ToLower().Contains("opponent");
            if (!isEnemyBoard) p1Board = b;
            else p2Board = b;
        }

        int p1Alive = CountAliveUnits(p1Board);
        int p2Alive = CountAliveUnits(p2Board);

        if (p1Alive == 0 || p2Alive == 0)
        {
            PlayerRef winner = p1Alive > 0 ? p1 : p2;
            WinnerPlayer = winner;
            CurrentState = MatchState.GameOver;
            RPC_BroadcastMatchEnd(winner);
        }
    }

    private static int CountAliveUnits(PlayerBoard board)
    {
        if (board == null || board.Slots == null) return 0;
        int count = 0;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            var slot = board.Slots[i];
            if (slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive)
            {
                count++;
            }
        }
        return count;
    }

    private static bool IsSlotAlive(PlayerBoard board, int slotIndex)
    {
        if (board == null || board.Slots == null || slotIndex < 0 || slotIndex >= board.Slots.Count) return false;
        var slot = board.Slots[slotIndex];
        return slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive;
    }

    private static int GetFirstAliveSlotIndex(PlayerBoard board)
    {
        if (board == null || board.Slots == null) return -1;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            var slot = board.Slots[i];
            if (slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive) return i;
        }
        return -1;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastMatchEnd(PlayerRef winner)
    {
        bool isWinner = Runner.LocalPlayer == winner;
        var resultController = FindObjectOfType<MatchResultController>();
        if (resultController != null)
        {
            resultController.ProcessMatchEnd(isWinner);
        }
    }

    private static bool IsValidSlot(PlayerBoard board, int slot)
    {
        return board != null && board.Slots != null && slot >= 0 && slot < board.Slots.Count && board.Slots[slot] != null;
    }

    private static void ApplyAbilityEffects(CharacterUnit source, AbilityData ability, CharacterUnit target)
    {
        if (ability == null || target == null) return;
        AbilityService.ApplyTo(target, ability);
    }

    private NetworkPlayerState GetPlayerState(PlayerRef playerRef)
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            var state = playerStates[i];
            if (state != null && state.Object != null && state.Object.InputAuthority == playerRef)
                return state;
        }

        return null;
    }
}