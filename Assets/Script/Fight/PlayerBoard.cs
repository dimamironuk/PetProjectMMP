using System.Collections.Generic;
using UnityEngine;

public class PlayerBoard : MonoBehaviour, IBoard
{
    [SerializeField] private CharacterSlot[] slots;

    public IReadOnlyList<CharacterSlot> Slots => slots;

    public IEnumerable<CharacterUnit> Characters
    {
        get
        {
            foreach (var slot in slots)
            {
                if (slot == null || slot.Unit == null || !slot.Unit.IsAlive) continue;
                yield return slot.Unit;
            }
        }
    }

    public int IndexOf(CharacterUnit unit)
    {
        if (unit == null || slots == null) return -1;

        for (int i = 0; i < slots.Length; i++)
            if (slots[i] != null && slots[i].Unit == unit) return i;

        return -1;
    }

    private void Awake()
    {
        if (HasMissingSlots()) slots = GetComponentsInChildren<CharacterSlot>(true);

        if (slots.Length == 0)
            Debug.LogError("PlayerBoard: no CharacterSlot found in children", this);
    }

    public void SetActiveCharacterSlot(int slotIndex)
    {
        if (slots == null) return;

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null || slot.Unit == null) continue;

            var view = slot.Unit.GetComponent<CharacterUnitView>();
            if (view != null)
            {
                view.SetActiveState(i == slotIndex);
            }
        }
    }

    public bool TryDeploy(CharacterCardData data, int level = 1)
        => TryGetFreeSlot(out var slot) && slot.Place(data, level) != null;

    public bool HasSlot(CharacterSlot slot)
    {
        if (slot == null || slots == null) return false;

        foreach (var candidate in slots)
            if (candidate == slot) return true;

        return false;
    }

    public bool HasUnit(CharacterUnit unit)
    {
        if (unit == null || slots == null) return false;

        foreach (var slot in slots)
            if (slot != null && slot.Unit == unit) return true;

        return false;
    }

    public bool TryGetFreeSlot(out CharacterSlot slot)
    {
        if (slots == null)
        {
            slot = null;
            return false;
        }

        foreach (var candidate in slots)
        {
            if (candidate == null || !candidate.IsEmpty) continue;
            slot = candidate;
            return true;
        }

        slot = null;
        return false;
    }

    private bool HasMissingSlots()
    {
        if (slots == null || slots.Length == 0) return true;

        foreach (var slot in slots)
            if (slot == null) return true;

        return false;
    }
}