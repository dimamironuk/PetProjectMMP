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

    [Header("Matchmaking")]
    [SerializeField] private int arenaBuildIndex = 1;
    [SerializeField] private int maxPlayers = 2;
    [SerializeField] private float minWaitSeconds = 6f;
    [SerializeField] private float maxWaitSeconds = 12f;
    [SerializeField, Min(0f)] private float joinGraceSeconds = 0.35f;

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

        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);

        EnsureDeckBuildingService(false);
    }

    [Inject]
    public void Construct(DeckBuildingService service)
    {
        deckBuildingService = service;
    }

    private void EnsureDeckBuildingService(bool forceRefresh)
    {
        if (deckBuildingService != null && !forceRefresh)
            return;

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
        EnsureDeckBuildingService(true);

        if (deckBuildingService == null)
        {
            PublishValidationMessage("Не вдалося перевірити активну колоду. Перезапусти меню.");
            Debug.LogError("[NetworkLauncher] DeckBuildingService is unavailable. Matchmaking was blocked.", this);
            return false;
        }

        int characterCount = deckBuildingService.GetEquippedCharacterCount();
        int requiredCount = DeckBuildingService.MAX_CHARACTERS;

        Debug.Log($"[NetworkLauncher] Active deck characters: {characterCount}/{requiredCount}.", this);

        if (characterCount != requiredCount)
        {
            PublishValidationMessage($"Для бою потрібні рівно {requiredCount} персонажі. Зараз: {characterCount}/{requiredCount}. Карти дії необов'язкові.");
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
        if (searching)
        {
            Debug.LogWarning("[NetworkLauncher] FindMatch ignored: search is already active.", this);
            return;
        }

        if (transitionInProgress)
        {
            Debug.LogWarning("[NetworkLauncher] FindMatch ignored: menu transition is active.", this);
            return;
        }

        if (!TryValidateActiveDeck())
            return;

        searching = true;
        arenaLoading = false;
        SearchStateChanged?.Invoke(true);

        try
        {
            await SearchLoop();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);

            if (this != null)
            {
                await ShutdownRunner();
                EndSearch();
                StatusChanged?.Invoke(exception.Message);
            }
        }
    }

    private async Task SearchLoop()
    {
        while (searching)
        {
            bool started = await Connect();
            if (!started)
            {
                if (this == null)
                    return;

                EndSearch();
                return;
            }

            if (this == null)
                return;

            if (!searching)
            {
                await ShutdownRunner();
                if (this == null)
                    return;

                EndSearch();
                return;
            }

            if (runner == null || !runner.IsRunning)
            {
                EndSearch();
                return;
            }

            // AutoHostOrClient: one client becomes Server/Host, the other joins as Client.
            if (!runner.IsServer)
            {
                SetStatus("net_opponent_found_loading");
                return;
            }

            SetStatus("net_searching_opponent");

            float waitSeconds = UnityEngine.Random.Range(
                Mathf.Min(minWaitSeconds, maxWaitSeconds),
                Mathf.Max(minWaitSeconds, maxWaitSeconds));

            float elapsed = 0f;
            while (elapsed < waitSeconds && searching && !arenaLoading)
            {
                if (this == null || runner == null || !runner.IsRunning)
                    return;

                // Do not let the host's retry timer shut down a room after the second player joined.
                if (TryStartArena(runner))
                    return;

                elapsed += Time.unscaledDeltaTime;
                await Task.Yield();
            }

            if (this == null)
                return;

            if (!searching || arenaLoading)
                return;

            // Final check closes the race between the matchmaking timer and OnPlayerJoined.
            if (TryStartArena(runner))
                return;

            if (runner != null && runner.IsRunning && runner.IsServer)
            {
                // Close the room first, then give already-accepted joins one short frame window.
                try
                {
                    runner.SessionInfo.IsOpen = false;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"[NetworkLauncher] Could not close timed-out room: {exception.Message}", this);
                }

                float graceElapsed = 0f;
                while (graceElapsed < joinGraceSeconds && searching && !arenaLoading)
                {
                    if (TryStartArena(runner))
                        return;

                    graceElapsed += Time.unscaledDeltaTime;
                    await Task.Yield();
                }

                if (TryStartArena(runner))
                    return;
            }

            if (!searching || arenaLoading)
                return;

            SetStatus("net_continue_search");
            await ShutdownRunner();
        }
    }

    private async Task<bool> Connect()
    {
        connected = false;
        arenaLoading = false;

        runnerObject = new GameObject("NetworkRunner");
        DontDestroyOnLoad(runnerObject);

        runner = runnerObject.AddComponent<NetworkRunner>();
        runner.AddCallbacks(this);

        NetworkSceneManagerDefault sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();

        SetStatus("net_connecting");

        StartGameResult result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.AutoHostOrClient,
            PlayerCount = maxPlayers,
            Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
            SceneManager = sceneManager
        });

        if (!result.Ok)
        {
            SetStatus("net_error", result.ShutdownReason);
            ResetRunner();
            return false;
        }

        connected = true;
        Debug.Log($"[NetworkLauncher] AutoHostOrClient connected. IsServer={runner.IsServer}, LocalPlayer={runner.LocalPlayer}.", this);
        return true;
    }

    private bool TryStartArena(NetworkRunner activeRunner)
    {
        if (activeRunner == null || !activeRunner.IsRunning || !activeRunner.IsServer || arenaLoading)
            return false;

        if (activeRunner.ActivePlayers.Count() < maxPlayers)
            return false;

        arenaLoading = true;

        try
        {
            activeRunner.SessionInfo.IsOpen = false;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[NetworkLauncher] Could not close the full room: {exception.Message}", this);
        }

        SetStatus("net_opponent_found");
        Debug.Log($"[NetworkLauncher] Starting arena for {activeRunner.ActivePlayers.Count()} players.", this);

        activeRunner.LoadScene(SceneRef.FromIndex(arenaBuildIndex));
        return true;
    }

    public async void CancelSearch()
    {
        if (!searching)
            return;

        searching = false;
        SetStatus("net_search_cancelled");

        if (runner != null)
            await ShutdownRunner();

        if (this == null)
            return;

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

    private async Task ShutdownRunner()
    {
        NetworkRunner activeRunner = runner;

        if (activeRunner == null)
        {
            ResetRunner();
            return;
        }

        restarting = true;

        try
        {
            if (activeRunner.IsRunning)
                await activeRunner.Shutdown();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[NetworkLauncher] Runner shutdown warning: {exception.Message}", this);
        }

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

        if (this == null)
            return;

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
        if (runnerObject != null)
        {
            Destroy(runnerObject);
        }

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
            TableName,
            key,
            null,
            FallbackBehavior.UseProjectSettings,
            arguments);

        Debug.Log($"[Network] {key}: {text}");
        StatusChanged?.Invoke(text);
    }

    public void OnPlayerJoined(NetworkRunner r, PlayerRef player)
    {
        Debug.Log($"[NetworkLauncher] Player joined: {player}. IsServer={r.IsServer}, ActivePlayers={r.ActivePlayers.Count()}.", this);

        if (r.IsServer)
            TryStartArena(r);
    }

    public void OnPlayerLeft(NetworkRunner r, PlayerRef player)
    {
        Debug.Log($"[NetworkLauncher] Player left: {player}. ActivePlayers={r.ActivePlayers.Count()}.", this);

        if (r.IsServer && searching && !arenaLoading && r.ActivePlayers.Count() < maxPlayers)
            SetStatus("net_searching_opponent");
    }

    public void OnShutdown(NetworkRunner r, ShutdownReason reason)
    {
        if (restarting)
            return;

        if (runner != null && r != runner)
            return;

        bool wasSearching = searching;
        ResetRunner();
        EndSearch();

        if (wasSearching)
            SetStatus("net_disconnected", reason);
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

    public void OnSceneLoadDone(NetworkRunner loadedRunner)
    {
        Debug.Log($"[NetworkLauncher] Network scene load completed. Active scene build index: {SceneManager.GetActiveScene().buildIndex}.", this);
    }

    public void OnSceneLoadStart(NetworkRunner loadingRunner) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}
