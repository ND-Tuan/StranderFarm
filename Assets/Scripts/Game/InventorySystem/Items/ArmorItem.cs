
using UnityEngine;

//just an override of base item
[CreateAssetMenu(fileName = "ArmorItem", menuName = "ScriptableObjects/InventoryItems/ArmorItem", order = 2)]
public class ArmorItem : InventoryItem
{
    public float defensePoints = 5;
}
