
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Item", menuName = "ScriptableObjects/InventoryItems/Item")]
public class InventoryItem : ScriptableObject
{
    public Sprite icon;
    public GameObject itemPrefab;
    public ItemType type;
    public string itemName;
    public string itemDescription;
    public int maxItemsCount = 8;

}

public enum ItemType
{
    Food,
    Tool,
    Material,
    Building,
    Crystal,
}
