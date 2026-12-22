using UnityEngine;
using Zenject;

[DefaultExecutionOrder(100)]
public class ArenaNetworkBinder : MonoBehaviour
{
    [Header("Controllers & Boards")]
    [SerializeField] private ActiveCharacterController controller;
    [SerializeField] private PlayerBoard opponentBoard;

    [Header("UI Profiles")]
    [SerializeField] private PlayerProfileUI localProfileUI;
    [SerializeField] private PlayerProfileUI opponentProfileUI;

    [InjectOptional] private IBoard board;
    [InjectOptional] private IPlayerDataService playerData;
    [InjectOptional] private CardCatalog catalog;
    [InjectOptional] private CardInventoryService inventoryService;

    private NetworkPlayerState local;
    private NetworkPlayerState opponent;

    private string lastOpponentNick = "";
    private int lastOpponentTrophies = -1;
    private bool opponentSquadSpawned = false;
    private string spawnedSignature = "";
    private MatchNetworkController matchController;

    private void OnEnable()
    {
        if (playerData != null)
            playerData.DataChanged += OnLocalDataChanged;
    }

    private void OnDisable()
    {
        if (playerData != null)
            playerData.DataChanged -= OnLocalDataChanged;
    }

    private void Start()
    {
        NetworkPlayerState.StateSpawned += Register;

        foreach (var state in FindObjectsOfType<NetworkPlayerState>())
            Register(state);
    }

    private void OnDestroy()
    {
        NetworkPlayerState.StateSpawned -= Register;
    }

    private float nextOpponentRefreshTime;

    private void Update()
    {
        if (Time.unscaledTime < nextOpponentRefreshTime)
            return;

        nextOpponentRefreshTime = Time.unscaledTime + 0.2f;
        UpdateOpponentData();
    }

    private void Register(NetworkPlayerState state)
    {
        if (state == null) return;

        if (state.HasInputAuthority)
        {
            if (local == state) return;
            local = state;
            InitializeLocal();
        }
        else
        {
            if (opponent == state) return;
            opponent = state;
        }

        if (controller != null)
        {
            controller.BindNetworkStates(local, opponent);
        }
    }

    private void OnLocalDataChanged()
    {
        InitializeLocal();
    }

    private void InitializeLocal()
    {
        if (local == null) return;
        if (IsMatchLocked()) return;

        string nick = playerData != null ? playerData.Nickname : "Player";
        int trophies = playerData != null ? playerData.Trophies : 0;

        local.Initialize(nick, trophies, ReadSquad(), ReadSquadLevels());

        if (localProfileUI != null)
        {
            localProfileUI.SetAvatar(PlayerProfileStore.AvatarIndex);
            localProfileUI.UpdateProfile(nick, trophies);
        }
    }

    private int lastOpponentAvatar = -99;

    private void UpdateOpponentData()
    {
        if (opponent == null) return;

        string currentNick = opponent.Nickname.ToString();
        int currentTrophies = opponent.Trophies;

        if (!string.IsNullOrEmpty(currentNick) && (currentNick != lastOpponentNick || currentTrophies != lastOpponentTrophies))
        {
            lastOpponentNick = currentNick;
            lastOpponentTrophies = currentTrophies;

            if (opponentProfileUI != null)
            {
                opponentProfileUI.UpdateProfile(currentNick, currentTrophies);
            }
        }

        if (opponentProfileUI != null && opponent.AvatarIndex != lastOpponentAvatar)
        {
            lastOpponentAvatar = opponent.AvatarIndex;
            opponentProfileUI.SetAvatar(lastOpponentAvatar);
        }

        if (!opponent.IsReady || opponentBoard == null || catalog == null) return;
        if (!TryBuildOpponentSignature(out string signature)) return;
        if (signature == spawnedSignature) return;
        if (opponentSquadSpawned && IsMatchLocked()) return;

        spawnedSignature = signature;
        opponentSquadSpawned = true;
        opponentBoard.ClearAll();
        SpawnOpponentSquad();
    }

    private bool TryBuildOpponentSignature(out string signature)
    {
        signature = string.Empty;
        if (opponent == null) return false;

        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        bool any = false;

        for (int i = 0; i < NetworkPlayerState.SquadSize; i++)
        {
            int cardIndex = opponent.Squad[i];
            if (cardIndex < 0) continue;

            int level = opponent.SquadLevels[i];
            if (level < 1) return false;

            any = true;
            builder.Append(cardIndex).Append(':').Append(level).Append(';');
        }

        signature = builder.ToString();
        return any;
    }

    private bool IsMatchLocked()
    {
        if (matchController == null)
            matchController = FindObjectOfType<MatchNetworkController>();

        if (matchController == null || !matchController.IsNetworkReady)
            return false;

        MatchState state = matchController.CurrentState;
        return state != MatchState.Preparation && state != MatchState.MatchIntro;
    }

    private void SpawnOpponentSquad()
    {
        if (opponent == null || opponentBoard == null || catalog == null) return;

        for (int i = 0; i < NetworkPlayerState.SquadSize; i++)
        {
            int cardIndex = opponent.Squad[i];
            if (cardIndex >= 0)
            {
                var cardData = catalog.GetCharacter(cardIndex);
                if (cardData != null)
                {
                    opponentBoard.TryDeploy(cardData, Mathf.Max(1, opponent.SquadLevels[i]));
                }
            }
        }
    }

    private int[] ReadSquad()
    {
        var squad = new[] { -1, -1, -1 };
        if (board == null || catalog == null || board.Characters == null) return squad;

        int index = 0;
        foreach (var unit in board.Characters)
        {
            if (index >= squad.Length) break;
            if (unit != null && unit.Data != null)
            {
                squad[index++] = catalog.IndexOf(unit.Data);
            }
        }

        return squad;
    }

    private int[] ReadSquadLevels()
    {
        int[] levels = { 1, 1, 1 };
        if (board == null || inventoryService == null || board.Characters == null) return levels;

        int index = 0;
        foreach (CharacterUnit unit in board.Characters)
        {
            if (index >= levels.Length) break;
            if (unit == null || unit.Data == null) continue;

            string cardId = CardInventoryService.GetValidCardId(unit.Data);
            UserCardState cardState = inventoryService.GetCardState(cardId);
            levels[index++] = cardState != null ? Mathf.Max(1, cardState.Level) : 1;
        }

        return levels;
    }
}
