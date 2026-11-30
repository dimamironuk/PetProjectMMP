using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

[RequireComponent(typeof(CharacterUnit))]
public class CharacterSelectable : MonoBehaviour, IPointerClickHandler
{
    [InjectOptional] private ActiveCharacterController controller;
    [InjectOptional] private CharacterSkillController skillController;

    private CharacterUnit unit;
    private PlayerBoard ownerBoard;

    private void Awake()
    {
        unit = GetComponent<CharacterUnit>();
        ownerBoard = GetComponentInParent<PlayerBoard>(true);

        if (controller == null)
            controller = FindObjectOfType<ActiveCharacterController>();

        if (skillController == null)
            skillController = FindObjectOfType<CharacterSkillController>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
            return;

        if (unit == null || !unit.IsAlive)
            return;

        if (skillController != null && skillController.HasSelection)
        {
            if (skillController.TryExecuteOnTarget(unit))
                return;
        }

        if (controller == null)
            controller = FindObjectOfType<ActiveCharacterController>();

        if (controller == null)
        {
            Debug.LogWarning("[CharacterSelectable] ActiveCharacterController was not found.", this);
            return;
        }

        controller.TrySelectCharacter(unit, ownerBoard);
    }
}
