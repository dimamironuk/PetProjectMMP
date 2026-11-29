using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

[RequireComponent(typeof(CharacterUnit))]
public class CharacterSelectable : MonoBehaviour, IPointerClickHandler
{
    [Inject] private IBoard board;
    [Inject] private ActiveCharacterController controller;
    [InjectOptional] private CharacterSkillController skillController;

    private CharacterUnit unit;

    private void Awake()
    {
        unit = GetComponent<CharacterUnit>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (unit == null || !unit.IsAlive) return;

        if (skillController != null && skillController.HasSelection)
        {
            skillController.TryExecuteOnTarget(unit);
            return;
        }

        if (board == null || !board.HasUnit(unit)) return;
        controller.OnSlotClicked(board.IndexOf(unit));
    }
}
