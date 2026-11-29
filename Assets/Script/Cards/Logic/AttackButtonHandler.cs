using UnityEngine;
using UnityEngine.UI;
using Zenject;

[RequireComponent(typeof(Button))]
public class AttackButtonHandler : MonoBehaviour
{
    private Button button;

    [InjectOptional] private MatchNetworkController matchController;
    [InjectOptional] private ITokenPool tokenPool;

    private PlayerBoard localBoard;
    private PlayerBoard opponentBoard;
    private NetworkPlayerState localState;
    private NetworkPlayerState opponentState;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnAttackClick);
    }

    private void OnAttackClick()
    {
        if (matchController == null || matchController.Runner == null) return;
        if (matchController.CurrentState != MatchState.PlayerTurn) return;
        if (matchController.Runner.LocalPlayer != matchController.ActivePlayer) return;

        FindNetworkStatesAndBoards();

        if (localBoard == null || opponentBoard == null) return;

        int mySlot = (localState != null && localState.ActiveSlot >= 0 && IsSlotAlive(localBoard, localState.ActiveSlot))
            ? localState.ActiveSlot
            : GetFirstAliveSlotIndex(localBoard);

        int enemySlot = (opponentState != null && opponentState.ActiveSlot >= 0 && IsSlotAlive(opponentBoard, opponentState.ActiveSlot))
            ? opponentState.ActiveSlot
            : GetFirstAliveSlotIndex(opponentBoard);

        if (mySlot < 0) return;

        CharacterUnit attacker = localBoard.Slots[mySlot].Unit;
        if (attacker == null || !attacker.IsAlive || attacker.Data == null || attacker.Data.Ability == null) return;

        AbilityData ability = attacker.Data.Ability;
        bool targetIsAlly;
        int targetSlot;

        switch (ability.TargetType)
        {
            case AbilityTargetType.Self:
                targetIsAlly = true;
                targetSlot = mySlot;
                break;
            case AbilityTargetType.AllyActive:
                targetIsAlly = true;
                targetSlot = mySlot;
                break;
            case AbilityTargetType.AllAllies:
                targetIsAlly = true;
                targetSlot = -1;
                break;
            case AbilityTargetType.AllEnemies:
                targetIsAlly = false;
                targetSlot = -1;
                break;
            case AbilityTargetType.EnemyActive:
            default:
                if (enemySlot < 0) return;
                targetIsAlly = false;
                targetSlot = enemySlot;
                break;
        }

        if (tokenPool != null)
        {
            if (!tokenPool.CanPay(ability.Cost)) return;
            if (!tokenPool.TryPay(ability.Cost)) return;
        }

        matchController.RPC_RequestAbility(mySlot, targetSlot, 0, targetIsAlly);
        matchController.RPC_RequestEndTurn();
    }

    private static bool IsSlotAlive(PlayerBoard board, int slotIndex)
    {
        if (board == null || board.Slots == null || slotIndex < 0 || slotIndex >= board.Slots.Count) return false;
        var slot = board.Slots[slotIndex];
        return slot != null && !slot.IsEmpty && slot.Unit != null && slot.Unit.IsAlive;
    }

    private void FindNetworkStatesAndBoards()
    {
        if (localState == null || opponentState == null)
        {
            foreach (var state in FindObjectsOfType<NetworkPlayerState>())
            {
                if (state.HasInputAuthority) localState = state;
                else opponentState = state;
            }
        }

        if (localBoard == null || opponentBoard == null)
        {
            var boards = FindObjectsOfType<PlayerBoard>();
            foreach (var b in boards)
            {
                if (b.gameObject.name.Contains("Enemy") || b.gameObject.name.Contains("Opponent"))
                    opponentBoard = b;
                else
                    localBoard = b;
            }
        }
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
}