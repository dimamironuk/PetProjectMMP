using Fusion;
using System;

public class NetworkPlayerState : NetworkBehaviour
{
    public static event Action<NetworkPlayerState> StateSpawned;
    public static event Action<NetworkPlayerState> StateDespawned;

    public const int SquadSize = 3;

    [Networked] public NetworkString<_32> Nickname { get; set; }
    [Networked] public int Trophies { get; set; }
    [Networked, Capacity(3)] public NetworkArray<int> Squad => default;
    [Networked] public NetworkBool IsReady { get; set; }
    [Networked] public NetworkBool IsEnergyConfirmed { get; set; }
    [Networked] public NetworkBool IsMyTurn { get; set; }
    [Networked] public int ActiveSlot { get; set; } = -1;

    public event Action ProfileUpdated;
    public event Action SquadUpdated;
    public event Action<int> ActiveSlotChanged;

    private int lastActiveSlot = -99;

    public override void Spawned()
    {
        StateSpawned?.Invoke(this);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        StateDespawned?.Invoke(this);
    }

    public override void Render()
    {
        if (ActiveSlot != lastActiveSlot)
        {
            lastActiveSlot = ActiveSlot;
            ActiveSlotChanged?.Invoke(ActiveSlot);
        }
    }

    public void Initialize(string nick, int trophies, int[] squadData)
    {
        if (HasStateAuthority)
        {
            SetDataInternal(nick, trophies, squadData);
        }
        else if (HasInputAuthority)
        {
            RpcSubmitPlayerData(nick, trophies, squadData);
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RpcSubmitPlayerData(string nick, int trophies, int[] squadData)
    {
        SetDataInternal(nick, trophies, squadData);
    }

    private void SetDataInternal(string nick, int trophies, int[] squadData)
    {
        Nickname = nick;
        Trophies = trophies;

        if (squadData != null)
        {
            for (int i = 0; i < squadData.Length && i < SquadSize; i++)
            {
                Squad.Set(i, squadData[i]);
            }
        }

        IsReady = true;
        SquadUpdated?.Invoke();
        ProfileUpdated?.Invoke();
    }

    public void SetEnergyConfirmed(bool confirmed)
    {
        if (HasStateAuthority)
        {
            IsEnergyConfirmed = confirmed;
        }
        else if (HasInputAuthority)
        {
            RPC_SetEnergyConfirmed(confirmed);
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_SetEnergyConfirmed(bool confirmed)
    {
        IsEnergyConfirmed = confirmed;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_SelectActiveCharacter(int slotIndex)
    {
        ActiveSlot = slotIndex;
    }
}