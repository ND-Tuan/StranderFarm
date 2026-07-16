
using System;
using UnityEngine;

public class ItemDrop : MonoBehaviour
{
   

    private void HandleDrop(InventoryCell cell, object arg2)
    {
        Debug.LogError($"{cell.Item.itemName} dropped");
        cell.ItemsCount = 0;
        cell.SetInventoryItem(null);
        cell.UpdateCellUI();
    }
}
