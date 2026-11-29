using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Zenject;

public enum MatchState
{
    Preparation,
    EnergyRoll,
    PlayerTurn,
    RoundEnd,
    GameOver,
    MatchIntro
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
    [Networked] public TickTimer MatchIntroTimer { get; set; }
    [Networked] public int CurrentRound { get; set; }
    [Networked] public PlayerRef WinnerPlayer { get; set; }

    [SerializeField] private float turnDurationInSeconds = 90f;
    [SerializeField] private float roundRestartDelay = 2f;
    [SerializeField] private float matchIntroDurationInSeconds = 5.2f;

    [InjectOptional] private CardCatalog cardCatalog;
    [InjectOptional] private ITokenPool tokenPool;
    [InjectOptional] private IDeck deck;
    [InjectOptional] private IHand hand;
    [InjectOptional] private HandManager handManager;
    [InjectOptional] private PlayerBoard localBoard;
    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard opponentBoard;

    private bool isFirstTurnOfRound;
    private int lastPassiveRoundApplied = -1;
    private int lastLocalDrawRound = -1;
    private readonly List<NetworkPlayerState> playerStates = new List<NetworkPlayerState>();

    public bool IsNetworkReady => Object != null && Object.IsValid && Runner != null;
    public bool IsLocalPlayersTurn => IsNetworkReady && CurrentState == MatchState.PlayerTurn && Runner.LocalPlayer == ActivePlayer;

    public override void Spawned()
    {
        NetworkPlayerState.StateSpawned += OnStateSpawned;
        NetworkPlayerState.StateDespawned += OnStateDespawned;

        playerStates.Clear();
        playerStates.AddRange(FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None));

        if (!HasStateAuthority) return;

        CurrentRound = 0;
        CurrentState = MatchState.Preparation;
        MatchIntroTimer = TickTimer.None;
        WinnerPlayer = PlayerRef.None;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        NetworkPlayerState.StateSpawned -= OnStateSpawned;
        NetworkPlayerState.StateDespawned -= OnStateDespawned;
        playerStates.Clear();
    }

    public override void Render()
    {
        if (!IsNetworkReady || CurrentState != MatchState.PlayerTurn || Runner.LocalPlayer != ActivePlayer)
            return;

        if (lastLocalDrawRound == CurrentRound) return;
        lastLocalDrawRound = CurrentRound;

        if (CurrentRound > 1 && handManager != null && deck != null)
            handManager.DrawCards(deck, 1);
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
            case MatchState.MatchIntro:
                if (MatchIntroTimer.Expired(Runner))
                    StartNewRound();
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

        foreach (PlayerRef player in Runner.ActivePlayers)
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
        CurrentState = MatchState.MatchIntro;
        MatchIntroTimer = TickTimer.CreateFromSeconds(Runner, matchIntroDurationInSeconds);
    }

    private void AutoSelectInitialCharacters()
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            NetworkPlayerState state = playerStates[i];
            if (state != null && state.ActiveSlot < 0)
                state.ActiveSlot = 0;
        }
    }

    public void StartNewRound()
    {
        if (!HasStateAuthority || CurrentState == MatchState.GameOver) return;

        CurrentRound++;
        CurrentState = MatchState.EnergyRoll;
        isFirstTurnOfRound = true;
        MatchIntroTimer = TickTimer.None;
        RoundRestartTimer = TickTimer.None;
        RPC_BroadcastRoundStart(CurrentRound);

        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i] != null)
                playerStates[i].IsEnergyConfirmed = false;
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastRoundStart(int round)
    {
        if (round <= lastPassiveRoundApplied) return;
        lastPassiveRoundApplied = round;

        if (tokenPool != null) tokenPool.StartRound();

        PlayerBoard[] boards = FindObjectsByType<PlayerBoard>(FindObjectsSortMode.None);
        for (int i = 0; i < boards.Length; i++)
        {
            PlayerBoard board = boards[i];
            if (board == null || board.Slots == null) continue;

            for (int j = 0; j < board.Slots.Count; j++)
            {
                CharacterUnit unit = board.Slots[j] != null ? board.Slots[j].Unit : null;
                if (unit != null && unit.IsAlive)
                    unit.OnRoundStart();
            }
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
            StartPlayerTurnPhase();
    }

    private void StartPlayerTurnPhase()
    {
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return;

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
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return;

        PlayerRef nextPlayer = ActivePlayer == p1 ? p2 : p1;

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
        PlayerRef sender = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;
        RequestAbilityInternal(sender, attackerSlot, targetSlot, abilityIndex, false);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestAbility(int attackerSlot, int targetSlot, int abilityIndex, bool targetIsAlly, RpcInfo info = default)
    {
        PlayerRef sender = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;
        RequestAbilityInternal(sender, attackerSlot, targetSlot, abilityIndex, targetIsAlly);
    }

    private void RequestAbilityInternal(PlayerRef sender, int attackerSlot, int targetSlot, int abilityIndex, bool targetIsAlly)
    {
        if (CurrentState != MatchState.PlayerTurn || sender != ActivePlayer) return;
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return;

        NetworkPlayerState attackerState = GetPlayerState(sender);
        NetworkPlayerState targetState = targetIsAlly ? attackerState : GetPlayerState(sender == p1 ? p2 : p1);
        if (attackerState == null || targetState == null || attackerState.Object == null || targetState.Object == null) return;
        if (attackerState.ActiveSlot != attackerSlot) return;
        GetBoardsForSource(attackerState.HasInputAuthority, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        if (!IsValidSlot(sourceBoard, attackerSlot)) return;

        CharacterUnit source = sourceBoard.Slots[attackerSlot].Unit;
        if (source == null || !source.IsAlive || source.Data == null || source.Data.Ability == null || abilityIndex != 0)
            return;

        AbilityData ability = source.Data.Ability;
        if (ability == null) return;

        switch (ability.TargetType)
        {
            case AbilityTargetType.Self:
                if (!targetIsAlly) return;
                break;
            case AbilityTargetType.AllyActive:
                if (!targetIsAlly || !IsValidSlot(sourceBoard, targetSlot) || !IsSlotAlive(sourceBoard, targetSlot)) return;
                break;
            case AbilityTargetType.EnemyActive:
                if (targetIsAlly || !IsValidSlot(otherBoard, targetSlot) || !IsSlotAlive(otherBoard, targetSlot)) return;
                break;
            case AbilityTargetType.AllAllies:
                if (!targetIsAlly) return;
                break;
            case AbilityTargetType.AllEnemies:
                if (targetIsAlly) return;
                break;
        }

        RPC_BroadcastAbilityExecution(attackerState.Object.Id, attackerSlot, targetState.Object.Id, targetSlot, abilityIndex, targetIsAlly);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastAbilityExecution(
        NetworkId attackerStateId,
        int attackerSlot,
        NetworkId targetStateId,
        int targetSlot,
        int abilityIndex,
        bool targetIsAlly)
    {
        NetworkObject attackerStateObject = Runner.FindObject(attackerStateId);
        NetworkObject targetStateObject = Runner.FindObject(targetStateId);
        if (attackerStateObject == null || targetStateObject == null) return;

        GetBoardsForSource(attackerStateObject.HasInputAuthority, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        if (!IsValidSlot(sourceBoard, attackerSlot)) return;

        CharacterUnit source = sourceBoard.Slots[attackerSlot].Unit;
        NetworkPlayerState targetState = targetStateObject.GetComponent<NetworkPlayerState>();
        PlayerBoard mainTargetBoard = targetIsAlly ? sourceBoard : otherBoard;

        if (source == null || !source.IsAlive || source.Data == null || source.Data.Ability == null || abilityIndex != 0)
            return;

        AbilityData ability = source.Data.Ability;
        if (ability == null) return;

        int resolvedTargetSlot = targetSlot;
        if (resolvedTargetSlot < 0 && targetState != null)
            resolvedTargetSlot = targetState.ActiveSlot;

        CharacterUnit selectedTarget = IsValidSlot(mainTargetBoard, resolvedTargetSlot)
            ? mainTargetBoard.Slots[resolvedTargetSlot].Unit
            : null;

        List<CharacterUnit> effectTargets = ResolveAbilityTargets(
            ability.TargetType,
            source,
            selectedTarget,
            sourceBoard,
            otherBoard);

        if (source.TryGetComponent<CharacterUnitView>(out CharacterUnitView attackerView))
            attackerView.PlayAttackAnimation();

        bool sourceIsLocal = attackerStateObject.HasInputAuthority;
        for (int i = 0; i < effectTargets.Count; i++)
        {
            CharacterUnit target = effectTargets[i];
            if (target != null && target.IsAlive)
                AbilityService.ApplyEffectsToTarget(source, target, ability, tokenPool, sourceIsLocal, deck, hand);
        }


        if (HasStateAuthority)
        {
            AutoSwitchDeadActiveSlots();
            CheckMatchOver();
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestPlayCard(NetworkString<_64> cardId, int targetSlot, bool targetIsAlly, RpcInfo info = default)
    {
        PlayerRef sender = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;
        if (CurrentState != MatchState.PlayerTurn || sender != ActivePlayer) return;
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return;

        NetworkPlayerState sourceState = GetPlayerState(sender);
        NetworkPlayerState targetState = targetIsAlly ? sourceState : GetPlayerState(sender == p1 ? p2 : p1);
        if (sourceState == null || targetState == null || sourceState.Object == null || targetState.Object == null) return;

        CardCatalog catalog = cardCatalog != null ? cardCatalog : CardCatalog.ResolveOrFallback(null, nameof(MatchNetworkController));
        CardData card = catalog != null ? catalog.GetById(cardId.ToString()) : null;
        if (card == null) return;

        GetBoardsForSource(sourceState.HasInputAuthority, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        if (!IsSlotAlive(sourceBoard, sourceState.ActiveSlot)) return;

        if (card is ActionCardData actionCard)
        {
            switch (actionCard.TargetType)
            {
                case CardTargetType.SingleAlly:
                    if (!targetIsAlly || !IsSlotAlive(sourceBoard, targetSlot)) return;
                    break;
                case CardTargetType.SingleEnemy:
                    if (targetIsAlly || !IsSlotAlive(otherBoard, targetSlot)) return;
                    break;
                case CardTargetType.AllAllies:
                case CardTargetType.Self:
                case CardTargetType.ActiveAlly:
                case CardTargetType.NoTarget:
                    if (!targetIsAlly) return;
                    break;
                case CardTargetType.AllEnemies:
                    if (targetIsAlly) return;
                    break;
                default:
                    return;
            }
        }
        else if (card is PassiveCardData)
        {
            if (!targetIsAlly || !IsSlotAlive(sourceBoard, targetSlot)) return;
            CharacterUnit passiveTarget = GetUnitAt(sourceBoard, targetSlot);
            if (passiveTarget == null || !passiveTarget.CanAttachPassiveCard((PassiveCardData)card)) return;
        }
        else
        {
            return;
        }

        RPC_BroadcastPlayCard(sourceState.Object.Id, cardId, targetSlot, targetIsAlly);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastPlayCard(NetworkId sourceStateId, NetworkString<_64> cardId, int targetSlot, bool targetIsAlly)
    {
        NetworkObject sourceStateObject = Runner.FindObject(sourceStateId);
        if (sourceStateObject == null) return;

        CardCatalog catalog = cardCatalog != null ? cardCatalog : CardCatalog.ResolveOrFallback(null, nameof(MatchNetworkController));
        if (catalog == null) return;

        CardData card = catalog.GetById(cardId.ToString());
        if (card == null) return;

        bool sourceIsLocal = sourceStateObject.HasInputAuthority;
        GetBoardsForSource(sourceIsLocal, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        NetworkPlayerState sourceState = sourceStateObject.GetComponent<NetworkPlayerState>();
        int activeSlot = sourceState != null ? sourceState.ActiveSlot : -1;
        CharacterUnit source = GetUnitAt(sourceBoard, activeSlot);
        if (source == null) source = GetFirstAliveUnit(sourceBoard);

        PlayerBoard targetBoard = targetIsAlly ? sourceBoard : otherBoard;
        CharacterUnit target = GetUnitAt(targetBoard, targetSlot);

        if (card is ActionCardData actionCard)
        {
            ActionCardHandler.ApplyNetworked(
                actionCard,
                source,
                target,
                sourceBoard,
                otherBoard,
                sourceIsLocal,
                tokenPool,
                deck,
                hand);
        }
        else if (card is PassiveCardData passiveCard)
        {
            PassiveCardHandler.ApplyNetworked(passiveCard, target);
        }

        if (HasStateAuthority)
        {
            AutoSwitchDeadActiveSlots();
            CheckMatchOver();
        }
    }

    private static List<CharacterUnit> ResolveAbilityTargets(
        AbilityTargetType targetType,
        CharacterUnit source,
        CharacterUnit selectedTarget,
        PlayerBoard sourceBoard,
        PlayerBoard otherBoard)
    {
        List<CharacterUnit> targets = new List<CharacterUnit>();

        switch (targetType)
        {
            case AbilityTargetType.Self:
                if (source != null && source.IsAlive) targets.Add(source);
                break;
            case AbilityTargetType.AllyActive:
            case AbilityTargetType.EnemyActive:
                if (selectedTarget != null && selectedTarget.IsAlive) targets.Add(selectedTarget);
                break;
            case AbilityTargetType.AllAllies:
                AddLivingUnits(sourceBoard, targets);
                break;
            case AbilityTargetType.AllEnemies:
                AddLivingUnits(otherBoard, targets);
                break;
        }

        return targets;
    }

    private void GetBoardsForSource(bool sourceIsLocal, out PlayerBoard sourceBoard, out PlayerBoard otherBoard)
    {
        sourceBoard = sourceIsLocal ? localBoard : opponentBoard;
        otherBoard = sourceIsLocal ? opponentBoard : localBoard;
        if (sourceBoard != null && otherBoard != null) return;

        PlayerBoard[] allBoards = FindObjectsByType<PlayerBoard>(FindObjectsSortMode.None);
        if (allBoards == null || allBoards.Length == 0) return;

        for (int i = 0; i < allBoards.Length; i++)
        {
            PlayerBoard board = allBoards[i];
            if (board == null) continue;

            string boardName = board.gameObject.name.ToLowerInvariant();
            bool isOpponent = boardName.Contains("enemy") || boardName.Contains("opponent");

            if (sourceIsLocal)
            {
                if (sourceBoard == null && !isOpponent) sourceBoard = board;
                else if (otherBoard == null && isOpponent) otherBoard = board;
            }
            else
            {
                if (sourceBoard == null && isOpponent) sourceBoard = board;
                else if (otherBoard == null && !isOpponent) otherBoard = board;
            }
        }

        if (sourceBoard == null && allBoards.Length > 0)
            sourceBoard = sourceIsLocal ? allBoards[0] : allBoards[allBoards.Length - 1];

        if (otherBoard == null && allBoards.Length > 1)
        {
            for (int i = 0; i < allBoards.Length; i++)
            {
                if (allBoards[i] != sourceBoard)
                {
                    otherBoard = allBoards[i];
                    break;
                }
            }
        }
    }

    private void AutoSwitchDeadActiveSlots()
    {
        foreach (NetworkPlayerState state in playerStates)
        {
            if (state == null) continue;

            PlayerBoard board = state.HasInputAuthority ? localBoard : opponentBoard;
            if (board == null)
            {
                PlayerBoard[] allBoards = FindObjectsByType<PlayerBoard>(FindObjectsSortMode.None);
                for (int i = 0; i < allBoards.Length; i++)
                {
                    PlayerBoard candidate = allBoards[i];
                    if (candidate == null) continue;
                    bool isEnemy = candidate.gameObject.name.ToLowerInvariant().Contains("enemy") || candidate.gameObject.name.ToLowerInvariant().Contains("opponent");
                    if (state.HasInputAuthority ? !isEnemy : isEnemy)
                    {
                        board = candidate;
                        break;
                    }
                }
            }
            if (board == null) continue;

            int currentActive = state.ActiveSlot;
            if (currentActive >= 0 && !IsSlotAlive(board, currentActive))
            {
                int nextSlot = GetFirstAliveSlotIndex(board);
                if (nextSlot != -1) state.ActiveSlot = nextSlot;
            }
        }
    }

    private void CheckMatchOver()
    {
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return;

        NetworkPlayerState p1State = GetPlayerState(p1);
        NetworkPlayerState p2State = GetPlayerState(p2);
        GetBoardsForSource(p1State != null && p1State.HasInputAuthority, out PlayerBoard p1Board, out _);
        GetBoardsForSource(p2State != null && p2State.HasInputAuthority, out PlayerBoard p2Board, out _);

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
            CharacterSlot slot = board.Slots[i];
            if (slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive)
                count++;
        }

        return count;
    }

    private static bool IsSlotAlive(PlayerBoard board, int slotIndex)
    {
        if (board == null || board.Slots == null || slotIndex < 0 || slotIndex >= board.Slots.Count) return false;
        CharacterSlot slot = board.Slots[slotIndex];
        return slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive;
    }

    private static int GetFirstAliveSlotIndex(PlayerBoard board)
    {
        if (board == null || board.Slots == null) return -1;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            CharacterSlot slot = board.Slots[i];
            if (slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive) return i;
        }

        return -1;
    }

    private static CharacterUnit GetUnitAt(PlayerBoard board, int slotIndex)
    {
        if (!IsValidSlot(board, slotIndex)) return null;
        return board.Slots[slotIndex] != null ? board.Slots[slotIndex].Unit : null;
    }

    private static CharacterUnit GetFirstAliveUnit(PlayerBoard board)
    {
        if (board == null || board.Slots == null) return null;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            CharacterUnit unit = board.Slots[i] != null ? board.Slots[i].Unit : null;
            if (unit != null && unit.IsAlive) return unit;
        }

        return null;
    }

    private static void AddLivingUnits(PlayerBoard board, List<CharacterUnit> targets)
    {
        if (board == null || board.Slots == null || targets == null) return;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            CharacterUnit unit = board.Slots[i] != null ? board.Slots[i].Unit : null;
            if (unit != null && unit.IsAlive) targets.Add(unit);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastMatchEnd(PlayerRef winner)
    {
        bool isWinner = Runner.LocalPlayer == winner;
        MatchResultController resultController = FindObjectOfType<MatchResultController>();
        if (resultController != null)
            resultController.ProcessMatchEnd(isWinner);
    }

    private static bool IsValidSlot(PlayerBoard board, int slot)
    {
        return board != null && board.Slots != null && slot >= 0 && slot < board.Slots.Count && board.Slots[slot] != null;
    }

    private NetworkPlayerState GetPlayerState(PlayerRef playerRef)
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            NetworkPlayerState state = playerStates[i];
            if (state != null && state.Object != null && state.Object.InputAuthority == playerRef)
                return state;
        }

        return null;
    }
}
