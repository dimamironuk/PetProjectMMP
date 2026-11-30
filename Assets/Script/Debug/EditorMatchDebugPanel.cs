using UnityEngine;
using Zenject;

public class EditorMatchDebugPanel : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField, Min(1)] private int coinsPerClick = 1000;
    [SerializeField] private Vector2 panelPosition = new Vector2(12f, 12f);
    [SerializeField, Min(160f)] private float panelWidth = 220f;

    [InjectOptional] private IPlayerDataService playerDataService;
    private MatchNetworkController matchController;
    private bool attemptedResolve;

    public void Initialize(MatchNetworkController controller)
    {
        matchController = controller;
        ResolveDependencies();
    }

    private void Start()
    {
        ResolveDependencies();
    }

    private void ResolveDependencies()
    {
        if (playerDataService != null)
        {
            if (matchController == null)
                matchController = GetComponent<MatchNetworkController>();
            return;
        }

        if (attemptedResolve)
            return;

        attemptedResolve = true;
        SceneContext sceneContext = FindObjectOfType<SceneContext>();
        if (sceneContext != null && sceneContext.Container != null)
            sceneContext.Container.Inject(this);

        if (playerDataService == null && ProjectContext.HasInstance)
            ProjectContext.Instance.Container.Inject(this);

        if (matchController == null)
            matchController = GetComponent<MatchNetworkController>();
    }

    private void OnGUI()
    {
        if (!Application.isPlaying)
            return;

        GUILayout.BeginArea(new Rect(panelPosition.x, panelPosition.y, panelWidth, 142f), GUI.skin.box);
        GUILayout.Label("EDITOR TEST TOOLS");
        GUILayout.Label(playerDataService != null ? $"Coins: {playerDataService.Coins}" : "Coins: service not resolved");

        if (GUILayout.Button($"+ {coinsPerClick} COINS", GUILayout.Height(34f)))
            AddTestCoins();

        if (GUILayout.Button("FORCE WIN MATCH", GUILayout.Height(34f)))
            ForceWinMatch();

        GUILayout.EndArea();
    }

    private void AddTestCoins()
    {
        ResolveDependencies();
        if (playerDataService == null)
        {
            Debug.LogError("[MatchDebug] IPlayerDataService was not resolved. Check ProjectInstaller binding.", this);
            return;
        }

        playerDataService.AddCoins(coinsPerClick);
        Debug.Log($"[MatchDebug] Added {coinsPerClick} coins. New balance: {playerDataService.Coins}.", this);
    }

    private void ForceWinMatch()
    {
        if (matchController == null)
            matchController = GetComponent<MatchNetworkController>();
        if (matchController == null)
            matchController = FindObjectOfType<MatchNetworkController>();

        if (matchController != null)
        {
            matchController.DebugForceLocalWin();
            return;
        }

        MatchResultController resultController = FindObjectOfType<MatchResultController>();
        if (resultController != null)
        {
            resultController.ProcessMatchEnd(true);
            return;
        }

        Debug.LogError("[MatchDebug] MatchNetworkController and MatchResultController were not found.", this);
    }
#endif
}
