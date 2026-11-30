using Fusion;
using UnityEngine;

public class MatchSpawner : MonoBehaviour
{
    [SerializeField] private NetworkPlayerState playerStatePrefab;

    private void Start()
    {
        if (playerStatePrefab == null)
        {
            Debug.LogError("MatchSpawner: player state prefab is not assigned", this);
            return;
        }

        var prefab = playerStatePrefab.GetComponent<NetworkObject>();
        if (prefab == null)
        {
            Debug.LogError("MatchSpawner: prefab has no NetworkObject", this);
            return;
        }

        NetworkRunner runner = FindObjectOfType<NetworkRunner>();
        if (runner == null || !runner.IsRunning || !runner.IsSharedModeMasterClient)
            return;

        foreach (PlayerRef player in runner.ActivePlayers)
            runner.SpawnAsync(prefab, inputAuthority: player);
    }
}
