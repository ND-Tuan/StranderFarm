using UnityEngine;

public class RoverUpgradeSlotController : ContainerBase
{
    [SerializeField] private InventoryCell _upgradeSlot;

    public InventoryCell UpgradeSlot => _upgradeSlot;

    public void Initialize(InventoryCell upgradeSlot, InventoryController playerInventory)
    {
        if (upgradeSlot == null
            || playerInventory == null
            || playerInventory.CallbacksController == null)
        {
            return;
        }

        _upgradeSlot = upgradeSlot;
        _callbacksController = playerInventory.CallbacksController;

        if (!inventoryCells.Contains(_upgradeSlot))
        {
            inventoryCells.Add(_upgradeSlot);
        }

        _upgradeSlot.Init(this);
    }

    public bool Contains(InventoryItem item, int amount)
    {
        return item != null
            && amount > 0
            && _upgradeSlot != null
            && _upgradeSlot.Item == item
            && _upgradeSlot.ItemsCount >= amount;
    }

    public bool TryConsume(InventoryItem item, int amount)
    {
        if (!Contains(item, amount))
        {
            return false;
        }

        _upgradeSlot.ItemsCount -= amount;
        if (_upgradeSlot.ItemsCount <= 0)
        {
            _upgradeSlot.SetInventoryItem(null);
        }

        _upgradeSlot.UpdateCellUI();
        return true;
    }

    public void ReturnItemsToPlayer(InventoryController playerInventory)
    {
        if (playerInventory == null
            || _upgradeSlot == null
            || _upgradeSlot.Item == null
            || _upgradeSlot.ItemsCount <= 0)
        {
            return;
        }

        InventoryItem item = _upgradeSlot.Item;
        int amount = _upgradeSlot.ItemsCount;

        // InventoryController/ContainerBase drops any amount that cannot fit.
        playerInventory.AddItemsCount(item, amount, out _);

        _upgradeSlot.SetInventoryItem(null);
        _upgradeSlot.ItemsCount = 0;
        _upgradeSlot.UpdateCellUI();
    }
}
