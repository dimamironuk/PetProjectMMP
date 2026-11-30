using System.Collections.Generic;

public interface IBoard
{
    IEnumerable<CharacterUnit> Characters { get; }
    bool TryGetFreeSlot(out CharacterSlot slot);
    bool TryDeploy(CharacterCardData data, int level = 1);
    bool HasSlot(CharacterSlot slot);
    bool HasUnit(CharacterUnit unit);
    int IndexOf(CharacterUnit unit);
    void ClearAll();
}
