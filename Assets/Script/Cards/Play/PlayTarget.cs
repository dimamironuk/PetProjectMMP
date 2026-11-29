public readonly struct PlayTarget
{
    public CharacterSlot Slot { get; }
    public CharacterUnit Unit { get; }
    public bool IsAlly { get; }
    public int TargetSlot { get; }

    private PlayTarget(CharacterSlot slot, CharacterUnit unit, bool isAlly, int targetSlot)
    {
        Slot = slot;
        Unit = unit;
        IsAlly = isAlly;
        TargetSlot = targetSlot;
    }

    public static PlayTarget None => new PlayTarget(null, null, true, -1);
    public static PlayTarget OnSlot(CharacterSlot slot) => new PlayTarget(slot, null, true, -1);
    public static PlayTarget OnUnit(CharacterUnit unit) => new PlayTarget(null, unit, false, -1);
    public static PlayTarget OnUnit(CharacterUnit unit, bool isAlly, int targetSlot) => new PlayTarget(null, unit, isAlly, targetSlot);
}
