using UnityEngine;

[CreateAssetMenu(fileName = "NewElement", menuName = "CyberCardGame/Dynamic/Element Data")]
public class ElementData : ScriptableObject
{
    [Header("Element Settings")]
    public string elementName;
    public Color elementColor = Color.cyan;
    public Sprite elementIcon;
    [TextArea] public string description;

    [Header("Inventory and Shop")]
    [Min(1)] public int maxInventoryAmount = 999;
    [Min(1)] public int shopPurchaseAmount = 10;
    [Min(1)] public int shopCoinPrice = 100;
}
