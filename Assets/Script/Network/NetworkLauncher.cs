using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using Zenject;

public class NetworkLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    private const string TableName = "MainTable";

    public static NetworkLauncher Instance { get; private set; }

    [SerializeField] private int arenaBuildIndex = 1;
    [SerializeField] private int maxPlayers = 2;
    [SerializeField] private float minWaitSeconds = 6f;
    [SerializeField] private float maxWaitSeconds = 12f;

    public event Action<string> StatusChanged;
    public event Action<bool> SearchStateChanged;

    private DeckBuildingService deckBuildingService;
    private NetworkRunner runner;
    private GameObject runnerObject;
    private bool searching;
    private bool connected;
    private bool arenaLoading;
    private bool restarting;
    private bool transitionInProgress;
    private bool searchAfterMenuLoad;
    private int returnMenuBuildIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureDeckBuildingService();
    }

    [Inject]
    public void Construct(DeckBuildingService service)
    {
        deckBuildingService = service;
    }

    private void EnsureDeckBuildingService()
    {
        if (deckBuildingService != null) return;

        SceneContext sceneContext = FindObjectOfType<SceneContext>();
        if (sceneContext != null && sceneContext.Container != null)
        {
            try
            {
                sceneContext.Container.Inject(this);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[NetworkLauncher] SceneContext injection failed: {exception.Message}", this);
            }
        }

        if (deckBuildingService == null && ProjectContext.HasInstance)
        {
            try
            {
                ProjectContext.Instance.Container.Inject(this);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[NetworkLauncher] ProjectContext injection failed: {exception.Message}", this);
            }
        }
    }

    private bool TryValidateActiveDeck()
    {
        EnsureDeckBuildingService();

        if (deckBuildingService == null)
        {
            PublishValidationMessage("Не вдалося перевірити активну колоду. Перезапусти меню.");
            Debug.LogError("[NetworkLauncher] DeckBuildingService is unavailable. Matchmaking was blocked.", this);
            return false;
        }

        int characterCount = deckBuildingService.GetEquippedCharacterCount();
        int requiredCount = DeckBuildingService.MAX_CHARACTERS;

        if (characterCount != requiredCount)
        {
            string message = $"Для початку бою активна колода має містити рівно {requiredCount} персонажів. Зараз: {characterCount}/{requiredCount}. Додай відсутніх персонажів. Карти дії необов'язкові.";
            PublishValidationMessage(message);
            return false;
        }

        return true;
    }

    private void PublishValidationMessage(string message)
    {
        Debug.LogWarning($"[NetworkLauncher] {message}", this);
        StatusChanged?.Invoke(message);
    }

    public async void FindMatch()
    {
        if (searching) return;
        if (!TryValidateActiveDeck()) return;
        searching = true;
        arenaLoading = false;
        SearchStateChanged?.Invoke(true);

        while (searching)
        {
            if (!await Connect())
            {
                if (this == null) return;
                EndSearch();
                break;
            }

            if (this == null) return;

            if (!searching)
            {
                await ShutdownRunner();
                if (this == null) return;
                EndSearch();
                break;
            }

            if (runner == null)
            {
                EndSearch();
                break;
            }

            if (!runner.IsSharedModeMasterClient)
            {
                SetStatus("net_opponent_found_loading");
                break;
            }

            SetStatus("net_searching_opponent");
            float wait = UnityEngine.Random.Range(minWaitSeconds, maxWaitSeconds);
            for (float t = 0f; t < wait && searching && !arenaLoading; t += Time.unscaledDeltaTime)
            {
                if (this == null) return;
                await Task.Yield();
            }

            if (this == null) return;
            if (!searching || arenaLoading) break;

            SetStatus("net_continue_search");
            await ShutdownRunner();
            if (this == null) return;
        }
    }

    public async void CancelSearch()
    {
        if (!searching) return;
        searching = false;
        SetStatus("net_search_cancelled");

        if (connected)
            await ShutdownRunner();

        if (this == null) return;
        EndSearch();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnReturnMenuSceneLoaded;
        if (Instance == this)
            Instance = null;
        searching = false;
        StatusChanged = null;
        SearchStateChanged = null;
        ResetRunner();
    }

    private async Task<bool> Connect()
    {
        connected = false;

        runnerObject = new GameObject("NetworkRunner");
        runnerObject.transform.SetParent(transform);
        runner = runnerObject.AddComponent<NetworkRunner>();
        runner.AddCallbacks(this);
        var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();

        SetStatus("net_connecting");
        Debug.Log("[NetworkLauncher] Starting Photon Fusion in Shared Mode.", this);
        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.Shared,
            PlayerCount = maxPlayers,
            SceneManager = sceneManager
        });

        if (!result.Ok)
        {
            SetStatus("net_error", result.ShutdownReason);
            ResetRunner();
            return false;
        }

        connected = true;
        return true;
    }

    private async Task ShutdownRunner()
    {
        if (runner == null) return;
        restarting = true;
        await runner.Shutdown();
        ResetRunner();
        restarting = false;
    }

    public async void ReturnToMenu(int menuBuildIndex, bool beginSearchingAfterLoad)
    {
        if (transitionInProgress)
            return;

        transitionInProgress = true;
        searching = false;
        SearchStateChanged?.Invoke(false);

        if (runner != null)
            await ShutdownRunner();

        searchAfterMenuLoad = beginSearchingAfterLoad;
        returnMenuBuildIndex = menuBuildIndex;
        SceneManager.sceneLoaded -= OnReturnMenuSceneLoaded;
        SceneManager.sceneLoaded += OnReturnMenuSceneLoaded;
        SceneManager.LoadScene(returnMenuBuildIndex);
    }

    private void OnReturnMenuSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.buildIndex != returnMenuBuildIndex)
            return;

        SceneManager.sceneLoaded -= OnReturnMenuSceneLoaded;
        transitionInProgress = false;

        if (searchAfterMenuLoad)
        {
            searchAfterMenuLoad = false;
            StartCoroutine(BeginSearchAfterMenuAwake());
        }
    }

    private IEnumerator BeginSearchAfterMenuAwake()
    {
        yield return null;
        if (this != null && Instance == this)
            FindMatch();
    }

    private void ResetRunner()
    {
        if (runnerObject != null) Destroy(runnerObject);
        runner = null;
        runnerObject = null;
        connected = false;
    }

    private void EndSearch()
    {
        searching = false;
        SearchStateChanged?.Invoke(false);
    }

    private void SetStatus(string key, params object[] arguments)
    {
        string text = LocalizationSettings.StringDatabase.GetLocalizedString(
            TableName, key, null, FallbackBehavior.UseProjectSettings, arguments);

        Debug.Log($"[Network] {key}: {text}");
        StatusChanged?.Invoke(text);
    }

    public void OnPlayerJoined(NetworkRunner r, PlayerRef player)
    {
        if (!r.IsSharedModeMasterClient || arenaLoading) return;

        if (r.ActivePlayers.Count() >= maxPlayers)
        {
            arenaLoading = true;
            r.SessionInfo.IsOpen = false;
            SetStatus("net_opponent_found");
            r.LoadScene(SceneRef.FromIndex(arenaBuildIndex));
        }
    }

    public void OnPlayerLeft(NetworkRunner r, PlayerRef player)
        => Debug.Log($"Player {player} left");

    public void OnShutdown(NetworkRunner r, ShutdownReason reason)
    {
        if (restarting) return;
        bool wasSearching = searching;
        ResetRunner();
        EndSearch();
        if (wasSearching) SetStatus("net_disconnected", reason);
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}