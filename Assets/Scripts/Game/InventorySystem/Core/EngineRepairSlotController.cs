using UnityEngine;

public class EngineRepairSlotController : ContainerBase
{
    [SerializeField] private InventoryCell _repairSlot;

    public void Initialize(InventoryCell repairSlot, InventoryController playerInventory)
    {
        if (repairSlot == null
            || playerInventory == null
            || playerInventory.CallbacksController == null)
        {
            return;
        }

        _repairSlot = repairSlot;
        _callbacksController = playerInventory.CallbacksController;

        if (!inventoryCells.Contains(_repairSlot))
        {
            inventoryCells.Add(_repairSlot);
        }

        _repairSlot.Init(this);
    }

    public bool Contains(InventoryItem item, int amount)
    {
        return item != null
            && amount > 0
            && _repairSlot != null
            && _repairSlot.Item == item
            && _repairSlot.ItemsCount >= amount;
    }

    public bool TryConsume(InventoryItem item, int amount)
    {
        if (!Contains(item, amount))
        {
            return false;
        }

        _repairSlot.ItemsCount -= amount;
        if (_repairSlot.ItemsCount <= 0)
        {
            _repairSlot.SetInventoryItem(null);
        }

        _repairSlot.UpdateCellUI();
        return true;
    }

    public void ReturnItemsToPlayer(InventoryController playerInventory)
    {
        if (playerInventory == null
            || _repairSlot == null
            || _repairSlot.Item == null
            || _repairSlot.ItemsCount <= 0)
        {
            return;
        }

        InventoryItem item = _repairSlot.Item;
        int amount = _repairSlot.ItemsCount;

        // ContainerBase drops the amount that does not fit in the player inventory.
        playerInventory.AddItemsCount(item, amount, out _);

        _repairSlot.SetInventoryItem(null);
        _repairSlot.ItemsCount = 0;
        _repairSlot.UpdateCellUI();
    }
}
