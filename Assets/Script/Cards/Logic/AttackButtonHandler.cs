using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

[RequireComponent(typeof(Button))]
public class AttackButtonHandler : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float clickLockSeconds = 0.6f;

    [InjectOptional] private MatchNetworkController matchController;
    [InjectOptional] private ITokenPool tokenPool;
    [InjectOptional(Id = BoardIds.Local)] private PlayerBoard injectedLocalBoard;
    [InjectOptional(Id = BoardIds.Opponent)] private PlayerBoard injectedOpponentBoard;

    private Button button;
    private float lockedUntil;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnAttackClick);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(OnAttackClick);
    }

    private void OnAttackClick()
    {
        if (Time.unscaledTime < lockedUntil) return;

        if (matchController == null)
            matchController = FindObjectOfType<MatchNetworkController>();

        if (matchController == null || !matchController.IsNetworkReady) return;
        if (!matchController.IsLocalPlayersTurn) return;

        NetworkPlayerState localState = null;
        NetworkPlayerState opponentState = null;
        NetworkPlayerState[] states = FindObjectsByType<NetworkPlayerState>(FindObjectsSortMode.None);
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i] == null) continue;
            if (states[i].HasInputAuthority) localState = states[i];
            else opponentState = states[i];
        }

        PlayerBoard localBoard = BoardLocator.ResolveLocal(injectedLocalBoard);
        PlayerBoard opponentBoard = BoardLocator.ResolveOpponent(injectedOpponentBoard, localBoard);
        if (localBoard == null || opponentBoard == null) return;

        int mySlot = localState != null ? localState.ActiveSlot : -1;
        if (!IsSlotAlive(localBoard, mySlot))
            mySlot = GetFirstAliveSlotIndex(localBoard);
        if (mySlot < 0) return;

        int enemySlot = opponentState != null && IsSlotAlive(opponentBoard, opponentState.ActiveSlot)
            ? opponentState.ActiveSlot
            : GetFirstAliveSlotIndex(opponentBoard);

        CharacterUnit attacker = localBoard.Slots[mySlot].Unit;
        if (attacker == null || !attacker.IsAlive || attacker.Data == null || attacker.Data.Ability == null) return;

        AbilityData ability = attacker.Data.Ability;
        bool targetIsAlly;
        int targetSlot;

        switch (ability.TargetType)
        {
            case AbilityTargetType.Self:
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

        if (tokenPool != null && !tokenPool.CanPay(ability.Cost))
        {
            PlayDeniedFeedback();
            return;
        }

        lockedUntil = Time.unscaledTime + clickLockSeconds;
        matchController.RPC_RequestAbilityAndEndTurn(mySlot, targetSlot, 0, targetIsAlly);
    }

    private void PlayDeniedFeedback()
    {
        transform.DOKill(true);
        transform.DOShakePosition(0.25f, new Vector3(8f, 0f, 0f), 18, 90f, false, true).SetUpdate(true);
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
}
