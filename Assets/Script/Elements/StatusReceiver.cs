using System.Collections.Generic;
using UnityEngine;

public class StatusReceiver : MonoBehaviour
{
    private readonly List<ElementData> active = new();
    public IReadOnlyList<ElementData> ActiveElements => active;

    public void ApplyElement(
        ElementData incoming,
        CharacterUnit source = null,
        ITokenPool tokenPool = null,
        IDeck deck = null,
        IHand hand = null,
        bool isSourceLocal = true)
    {
    }
}
