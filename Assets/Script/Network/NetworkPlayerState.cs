using Fusion;
using System;
using UnityEngine;

public class NetworkPlayerState : NetworkBehaviour
{
    public static event Action<NetworkPlayerState> StateSpawned;
    public static event Action<NetworkPlayerState> StateDespawned;

    public const int SquadSize = 3;

    [Networked] public NetworkString<_32> Nickname { get; set; }
    [Networked] public int Trophies { get; set; }
    [Networked] public int AvatarIndex { get; set; } = -1;
    [Networked, Capacity(3)] public NetworkArray<int> Squad => default;
    [Networked, Capacity(3)] public NetworkArray<int> SquadLevels => default;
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
        Initialize(nick, trophies, squadData, null);
    }

    public void Initialize(string nick, int trophies, int[] squadData, int[] squadLevels)
    {
        int avatar = PlayerProfileStore.AvatarIndex;

        if (HasStateAuthority)
        {
            SetDataInternal(nick, trophies, squadData, squadLevels, avatar);
        }
        else if (HasInputAuthority)
        {
            RpcSubmitPlayerData(nick, trophies, squadData, squadLevels, avatar);
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RpcSubmitPlayerData(string nick, int trophies, int[] squadData, int[] squadLevels, int avatar)
    {
        SetDataInternal(nick, trophies, squadData, squadLevels, avatar);
    }

    private void SetDataInternal(string nick, int trophies, int[] squadData, int[] squadLevels, int avatar)
    {
        Nickname = nick;
        Trophies = trophies;
        AvatarIndex = avatar;

        for (int i = 0; i < SquadSize; i++)
        {
            int cardIndex = squadData != null && i < squadData.Length ? squadData[i] : -1;
            int level = squadLevels != null && i < squadLevels.Length ? Mathf.Max(1, squadLevels[i]) : 1;
            Squad.Set(i, cardIndex);
            SquadLevels.Set(i, level);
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
