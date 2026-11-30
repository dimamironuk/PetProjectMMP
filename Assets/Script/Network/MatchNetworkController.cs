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
    [InjectOptional(Id = BoardIds.Local)] private PlayerBoard injectedLocalBoard;
    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard injectedOpponentBoard;

    [SerializeField, Min(0.2f)] private float attackResolveTurnDelay = 0.85f;

    private bool isFirstTurnOfRound;
    private bool pendingAttackTurnEnd;
    private TickTimer pendingAttackTurnEndTimer;
    private int lastPassiveRoundApplied = -1;
    private int lastLocalDrawRound = -1;
    private PlayerBoard resolvedLocalBoard;
    private PlayerBoard resolvedOpponentBoard;
    private readonly Dictionary<PlayerBoard, int> peakAliveUnits = new Dictionary<PlayerBoard, int>();
    private readonly List<NetworkPlayerState> playerStates = new List<NetworkPlayerState>();
    private readonly HashSet<NetworkPlayerState> invalidSquadWarnings = new HashSet<NetworkPlayerState>();
    private readonly List<NetworkPlayerState> orderedStates = new List<NetworkPlayerState>();
    private readonly List<PlayerBoard> orderedBoards = new List<PlayerBoard>();
    private TickTimer boardSyncTimer;

    private const float BoardSyncIntervalSeconds = 2.5f;

    public bool IsNetworkReady => Object != null && Object.IsValid && Runner != null;
    public bool IsLocalPlayersTurn => IsNetworkReady && CurrentState == MatchState.PlayerTurn && Runner.LocalPlayer == ActivePlayer;

    public override void Spawned()
    {
        NetworkPlayerState.StateSpawned += OnStateSpawned;
        NetworkPlayerState.StateDespawned += OnStateDespawned;

        playerStates.Clear();
        playerStates.AddRange(FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None));

#if UNITY_EDITOR
        EditorMatchDebugPanel debugPanel = GetComponent<EditorMatchDebugPanel>();
        if (debugPanel == null)
        {
            debugPanel = gameObject.AddComponent<EditorMatchDebugPanel>();
            debugPanel.Initialize(this);
        }
#endif

        if (!HasStateAuthority) return;

        CurrentRound = 0;
        CurrentState = MatchState.Preparation;
        MatchIntroTimer = TickTimer.None;
        pendingAttackTurnEnd = false;
        pendingAttackTurnEndTimer = TickTimer.None;
        boardSyncTimer = TickTimer.None;
        WinnerPlayer = PlayerRef.None;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        NetworkPlayerState.StateSpawned -= OnStateSpawned;
        NetworkPlayerState.StateDespawned -= OnStateDespawned;
        playerStates.Clear();
        invalidSquadWarnings.Clear();
        peakAliveUnits.Clear();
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

        if (CurrentState == MatchState.PlayerTurn || CurrentState == MatchState.RoundEnd)
        {
            if (!boardSyncTimer.IsRunning || boardSyncTimer.Expired(Runner))
            {
                boardSyncTimer = TickTimer.CreateFromSeconds(Runner, BoardSyncIntervalSeconds);
                BroadcastBoardState();
            }
        }

        switch (CurrentState)
        {
            case MatchState.Preparation:
                CheckAndStartMatch();
                break;
            case MatchState.EnergyRoll:
                CheckEnergyConfirmed();
                break;
            case MatchState.PlayerTurn:
                if (pendingAttackTurnEnd)
                {
                    if (pendingAttackTurnEndTimer.Expired(Runner))
                    {
                        pendingAttackTurnEnd = false;
                        pendingAttackTurnEndTimer = TickTimer.None;
                        PassTurnInternal();
                    }
                    break;
                }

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
        invalidSquadWarnings.Remove(state);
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
            NetworkPlayerState state = playerStates[i];
            if (state == null || !state.IsReady)
                return;

            if (!HasCompleteSquad(state))
            {
                if (invalidSquadWarnings.Add(state))
                    Debug.LogError($"[MatchNetworkController] Player '{state.Nickname}' cannot start: exactly {NetworkPlayerState.SquadSize} different characters are required.", this);
                return;
            }

            invalidSquadWarnings.Remove(state);
        }

        AutoSelectInitialCharacters();
        CurrentState = MatchState.MatchIntro;
        MatchIntroTimer = TickTimer.CreateFromSeconds(Runner, matchIntroDurationInSeconds);
    }


    private bool HasCompleteSquad(NetworkPlayerState state)
    {
        if (state == null) return false;

        HashSet<int> uniqueCharacterIndexes = new HashSet<int>();

        for (int i = 0; i < NetworkPlayerState.SquadSize; i++)
        {
            int characterIndex = state.Squad[i];
            if (characterIndex < 0 || !uniqueCharacterIndexes.Add(characterIndex))
                return false;

            if (cardCatalog != null && cardCatalog.GetCharacter(characterIndex) == null)
                return false;
        }

        return uniqueCharacterIndexes.Count == NetworkPlayerState.SquadSize;
    }

    private void AutoSelectInitialCharacters()
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            NetworkPlayerState state = playerStates[i];
            if (state == null) continue;

            ResolveBoards(state.HasInputAuthority, out PlayerBoard board, out _);
            int firstAlive = GetFirstAliveSlotIndex(board);

            if (state.ActiveSlot < 0 || !IsSlotAlive(board, state.ActiveSlot))
                state.ActiveSlot = firstAlive >= 0 ? firstAlive : 0;
        }
    }

    public void StartNewRound()
    {
        if (!HasStateAuthority || CurrentState == MatchState.GameOver) return;

        pendingAttackTurnEnd = false;
        pendingAttackTurnEndTimer = TickTimer.None;
        CurrentRound++;
        CurrentState = MatchState.EnergyRoll;
        isFirstTurnOfRound = true;
        MatchIntroTimer = TickTimer.None;
        RoundRestartTimer = TickTimer.None;

        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i] != null)
                playerStates[i].IsEnergyConfirmed = false;
        }

        RPC_BroadcastRoundStart(CurrentRound);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastRoundStart(int round)
    {
        if (round <= lastPassiveRoundApplied) return;
        lastPassiveRoundApplied = round;

        if (tokenPool != null) tokenPool.StartRound();

        List<PlayerBoard> boards = GetOrderedBoards();
        for (int i = 0; i < boards.Count; i++)
        {
            PlayerBoard board = boards[i];
            if (board == null || board.Slots == null) continue;

            CountAliveAndTrack(board);

            for (int j = 0; j < board.Slots.Count; j++)
            {
                CharacterUnit unit = board.Slots[j] != null ? board.Slots[j].Unit : null;
                if (unit != null && unit.IsAlive)
                    unit.OnRoundStart();
            }
        }

        if (HasStateAuthority)
        {
            AutoSwitchDeadActiveSlots();
            CheckMatchOver();
            BroadcastBoardState();
        }
    }

    private List<PlayerBoard> GetOrderedBoards()
    {
        orderedStates.Clear();
        orderedBoards.Clear();

        for (int i = 0; i < playerStates.Count; i++)
        {
            NetworkPlayerState state = playerStates[i];
            if (state != null && state.Object != null && state.Object.IsValid)
                orderedStates.Add(state);
        }

        orderedStates.Sort((a, b) => a.Object.InputAuthority.RawEncoded.CompareTo(b.Object.InputAuthority.RawEncoded));

        for (int i = 0; i < orderedStates.Count; i++)
        {
            ResolveBoards(orderedStates[i].HasInputAuthority, out PlayerBoard board, out _);
            if (board != null && !orderedBoards.Contains(board))
                orderedBoards.Add(board);
        }

        if (orderedBoards.Count < 2)
        {
            ResolveBoards(true, out PlayerBoard localBoard, out PlayerBoard opponentBoard);
            if (localBoard != null && !orderedBoards.Contains(localBoard)) orderedBoards.Add(localBoard);
            if (opponentBoard != null && !orderedBoards.Contains(opponentBoard)) orderedBoards.Add(opponentBoard);
        }

        return orderedBoards;
    }

    private void BroadcastBoardState()
    {
        if (!HasStateAuthority || !IsNetworkReady) return;

        for (int i = 0; i < playerStates.Count; i++)
        {
            NetworkPlayerState state = playerStates[i];
            if (state == null || state.Object == null || !state.Object.IsValid) continue;

            ResolveBoards(state.HasInputAuthority, out PlayerBoard board, out _);
            if (board == null || board.Slots == null) continue;

            int count = board.Slots.Count;
            int[] hp = new int[count];
            int[] shield = new int[count];

            for (int j = 0; j < count; j++)
            {
                CharacterUnit unit = GetUnitAt(board, j);
                if (unit == null || !unit.IsAlive) continue;
                hp[j] = Mathf.RoundToInt(unit.CurrentHp * 100f);
                shield[j] = Mathf.RoundToInt(unit.CurrentShield * 100f);
            }

            RPC_SyncBoardState(state.Object.Id, hp, shield);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_SyncBoardState(NetworkId stateId, int[] hp, int[] shield)
    {
        if (HasStateAuthority) return;
        if (hp == null || shield == null) return;

        NetworkObject stateObject = Runner.FindObject(stateId);
        if (stateObject == null) return;

        ResolveBoards(stateObject.HasInputAuthority, out PlayerBoard board, out _);
        if (board == null || board.Slots == null) return;

        int count = Mathf.Min(board.Slots.Count, Mathf.Min(hp.Length, shield.Length));
        for (int i = 0; i < count; i++)
        {
            CharacterUnit unit = GetUnitAt(board, i);
            if (unit == null || !unit.IsAlive) continue;
            unit.ApplyAuthoritativeState(hp[i], shield[i]);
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
        if (CurrentState != MatchState.PlayerTurn || sender != ActivePlayer || pendingAttackTurnEnd) return;
        PassTurnInternal();
    }

    private void PassTurnInternal()
    {
        if (CurrentState == MatchState.GameOver) return;

        pendingAttackTurnEnd = false;
        pendingAttackTurnEndTimer = TickTimer.None;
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

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestAbilityAndEndTurn(int attackerSlot, int targetSlot, int abilityIndex, bool targetIsAlly, RpcInfo info = default)
    {
        PlayerRef sender = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;
        if (pendingAttackTurnEnd) return;

        if (RequestAbilityInternal(sender, attackerSlot, targetSlot, abilityIndex, targetIsAlly)
            && CurrentState == MatchState.PlayerTurn)
        {
            pendingAttackTurnEnd = true;
            pendingAttackTurnEndTimer = TickTimer.CreateFromSeconds(Runner, attackResolveTurnDelay);
        }
    }

    private bool RequestAbilityInternal(PlayerRef sender, int attackerSlot, int targetSlot, int abilityIndex, bool targetIsAlly)
    {
        if (pendingAttackTurnEnd || CurrentState != MatchState.PlayerTurn || sender != ActivePlayer) return false;
        if (abilityIndex != 0) return false;
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return false;

        NetworkPlayerState attackerState = GetPlayerState(sender);
        NetworkPlayerState targetState = targetIsAlly ? attackerState : GetPlayerState(sender == p1 ? p2 : p1);
        if (attackerState == null || targetState == null || attackerState.Object == null || targetState.Object == null) return false;

        ResolveBoards(attackerState.HasInputAuthority, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        if (sourceBoard == null || otherBoard == null) return false;
        if (!IsSlotAlive(sourceBoard, attackerSlot)) return false;

        CharacterUnit source = sourceBoard.Slots[attackerSlot].Unit;
        if (source == null || !source.IsAlive || source.Data == null || source.Data.Ability == null)
            return false;

        AbilityData ability = source.Data.Ability;

        switch (ability.TargetType)
        {
            case AbilityTargetType.Self:
                if (!targetIsAlly) return false;
                break;
            case AbilityTargetType.AllyActive:
                if (!targetIsAlly || !IsSlotAlive(sourceBoard, targetSlot)) return false;
                break;
            case AbilityTargetType.EnemyActive:
                if (targetIsAlly) return false;
                if (!IsSlotAlive(otherBoard, targetSlot))
                {
                    targetSlot = GetFirstAliveSlotIndex(otherBoard);
                    if (targetSlot < 0) return false;
                }
                break;
            case AbilityTargetType.AllAllies:
                if (!targetIsAlly) return false;
                break;
            case AbilityTargetType.AllEnemies:
                if (targetIsAlly) return false;
                break;
        }

        if (attackerState.ActiveSlot != attackerSlot)
            attackerState.ActiveSlot = attackerSlot;

        RPC_BroadcastAbilityExecution(attackerState.Object.Id, attackerSlot, targetState.Object.Id, targetSlot, abilityIndex, targetIsAlly);
        return true;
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

        bool sourceIsLocal = attackerStateObject.HasInputAuthority;
        ResolveBoards(sourceIsLocal, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        if (!IsValidSlot(sourceBoard, attackerSlot)) return;

        CharacterUnit source = sourceBoard.Slots[attackerSlot].Unit;
        if (source == null || !source.IsAlive || source.Data == null || source.Data.Ability == null || abilityIndex != 0)
            return;

        AbilityData ability = source.Data.Ability;
        PlayerBoard mainTargetBoard = targetIsAlly ? sourceBoard : otherBoard;

        CharacterUnit selectedTarget = GetUnitAt(mainTargetBoard, targetSlot);
        if ((selectedTarget == null || !selectedTarget.IsAlive) && ability.TargetType == AbilityTargetType.EnemyActive)
            selectedTarget = GetFirstAliveUnit(otherBoard);

        List<CharacterUnit> effectTargets = ResolveAbilityTargets(
            ability.TargetType,
            source,
            selectedTarget,
            sourceBoard,
            otherBoard);

        if (sourceIsLocal && tokenPool != null)
            tokenPool.TryPay(ability.Cost);

        for (int i = 0; i < effectTargets.Count; i++)
        {
            CharacterUnit target = effectTargets[i];
            if (target != null && target.IsAlive)
                AbilityService.ApplyEffectsToTarget(source, target, ability, tokenPool, sourceIsLocal, deck, hand);
        }

        if (source != null && source.IsAlive && source.TryGetComponent<CharacterUnitView>(out CharacterUnitView attackerView))
            attackerView.PlayAttackAnimation();

        if (HasStateAuthority)
        {
            AutoSwitchDeadActiveSlots();
            CheckMatchOver();
            BroadcastBoardState();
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

        ResolveBoards(sourceState.HasInputAuthority, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        if (sourceBoard == null || otherBoard == null) return;

        if (!IsSlotAlive(sourceBoard, sourceState.ActiveSlot))
        {
            int firstAlive = GetFirstAliveSlotIndex(sourceBoard);
            if (firstAlive < 0) return;
            sourceState.ActiveSlot = firstAlive;
        }

        if (card is ActionCardData actionCard)
        {
            if (!actionCard.HasEffects) return;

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

        RPC_BroadcastPlayCard(sourceState.Object.Id, cardId, sourceState.ActiveSlot, targetSlot, targetIsAlly);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastPlayCard(NetworkId sourceStateId, NetworkString<_64> cardId, int sourceSlot, int targetSlot, bool targetIsAlly)
    {
        NetworkObject sourceStateObject = Runner.FindObject(sourceStateId);
        if (sourceStateObject == null) return;

        CardCatalog catalog = cardCatalog != null ? cardCatalog : CardCatalog.ResolveOrFallback(null, nameof(MatchNetworkController));
        if (catalog == null) return;

        CardData card = catalog.GetById(cardId.ToString());
        if (card == null) return;

        bool sourceIsLocal = sourceStateObject.HasInputAuthority;
        ResolveBoards(sourceIsLocal, out PlayerBoard sourceBoard, out PlayerBoard otherBoard);
        CharacterUnit source = GetUnitAt(sourceBoard, sourceSlot);
        if (source == null || !source.IsAlive) source = GetFirstAliveUnit(sourceBoard);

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
            BroadcastBoardState();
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

    private void ResolveBoards(bool sourceIsLocal, out PlayerBoard sourceBoard, out PlayerBoard otherBoard)
    {
        if (resolvedLocalBoard == null)
            resolvedLocalBoard = BoardLocator.ResolveLocal(injectedLocalBoard);

        if (resolvedOpponentBoard == null || resolvedOpponentBoard == resolvedLocalBoard)
            resolvedOpponentBoard = BoardLocator.ResolveOpponent(injectedOpponentBoard, resolvedLocalBoard);

        sourceBoard = sourceIsLocal ? resolvedLocalBoard : resolvedOpponentBoard;
        otherBoard = sourceIsLocal ? resolvedOpponentBoard : resolvedLocalBoard;
    }

    private void AutoSwitchDeadActiveSlots()
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            NetworkPlayerState state = playerStates[i];
            if (state == null) continue;

            ResolveBoards(state.HasInputAuthority, out PlayerBoard board, out _);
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
        if (CurrentState == MatchState.GameOver) return;
        if (!TryGetPlayers(out PlayerRef p1, out PlayerRef p2)) return;

        NetworkPlayerState p1State = GetPlayerState(p1);
        NetworkPlayerState p2State = GetPlayerState(p2);
        if (p1State == null || p2State == null) return;

        ResolveBoards(p1State.HasInputAuthority, out PlayerBoard p1Board, out _);
        ResolveBoards(p2State.HasInputAuthority, out PlayerBoard p2Board, out _);

        int p1Alive = CountAliveAndTrack(p1Board);
        int p2Alive = CountAliveAndTrack(p2Board);

        bool p1Out = WasDeployed(p1Board) && p1Alive == 0;
        bool p2Out = WasDeployed(p2Board) && p2Alive == 0;
        if (!p1Out && !p2Out) return;

        PlayerRef winner;
        if (p1Out && p2Out) winner = ActivePlayer;
        else winner = p1Out ? p2 : p1;

        WinnerPlayer = winner;
        CurrentState = MatchState.GameOver;
        pendingAttackTurnEnd = false;
        pendingAttackTurnEndTimer = TickTimer.None;
        RPC_BroadcastMatchEnd(winner);
    }

    private int CountAliveAndTrack(PlayerBoard board)
    {
        int count = CountAliveUnits(board);
        if (board != null)
        {
            peakAliveUnits.TryGetValue(board, out int peak);
            if (count > peak) peakAliveUnits[board] = count;
        }

        return count;
    }

    private bool WasDeployed(PlayerBoard board)
    {
        return board != null && peakAliveUnits.TryGetValue(board, out int peak) && peak > 0;
    }

    private static int CountAliveUnits(PlayerBoard board)
    {
        if (board == null || board.Slots == null) return 0;
        int count = 0;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            CharacterSlot slot = board.Slots[i];
            if (slot != null && slot.Unit != null && slot.Unit.IsAlive)
                count++;
        }

        return count;
    }

    private static bool IsSlotAlive(PlayerBoard board, int slotIndex)
    {
        if (board == null || board.Slots == null || slotIndex < 0 || slotIndex >= board.Slots.Count) return false;
        CharacterSlot slot = board.Slots[slotIndex];
        return slot != null && slot.Unit != null && slot.Unit.IsAlive;
    }

    private static int GetFirstAliveSlotIndex(PlayerBoard board)
    {
        if (board == null || board.Slots == null) return -1;
        for (int i = 0; i < board.Slots.Count; i++)
        {
            CharacterSlot slot = board.Slots[i];
            if (slot != null && slot.Unit != null && slot.Unit.IsAlive) return i;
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


#if UNITY_EDITOR
    public void DebugForceLocalWin()
    {
        if (!IsNetworkReady)
        {
            MatchResultController localResult = FindObjectOfType<MatchResultController>();
            if (localResult != null)
                localResult.ProcessMatchEnd(true);
            else
                Debug.LogWarning("[MatchDebug] MatchResultController was not found.", this);
            return;
        }

        if (HasStateAuthority)
            ForceDebugMatchEnd(Runner.LocalPlayer);
        else
            RPC_DebugForceLocalWin(Runner.LocalPlayer);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_DebugForceLocalWin(PlayerRef requestingPlayer, RpcInfo info = default)
    {
        PlayerRef winner = info.Source != PlayerRef.None ? info.Source : requestingPlayer;
        if (winner == PlayerRef.None && Runner != null)
            winner = Runner.LocalPlayer;
        ForceDebugMatchEnd(winner);
    }

    private void ForceDebugMatchEnd(PlayerRef winner)
    {
        if (!HasStateAuthority || CurrentState == MatchState.GameOver || winner == PlayerRef.None)
            return;

        WinnerPlayer = winner;
        CurrentState = MatchState.GameOver;
        pendingAttackTurnEnd = false;
        pendingAttackTurnEndTimer = TickTimer.None;
        RPC_BroadcastMatchEnd(winner);
    }
#endif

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
