using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

[RequireComponent(typeof(CharacterUnit))]
public class CharacterSelectable : MonoBehaviour, IPointerClickHandler
{
    [Inject] private IBoard board;
    [Inject] private ActiveCharacterController controller;

    private CharacterUnit unit;

    private void Awake() => unit = GetComponent<CharacterUnit>();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!board.HasUnit(unit)) return;
        controller.OnSlotClicked(board.IndexOf(unit));
    }
}