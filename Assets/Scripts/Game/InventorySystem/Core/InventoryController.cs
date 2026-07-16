using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryController : ContainerBase
{
    [SerializeField] private QuickSlotsController _quickSlotsController;
    public static InventoryController Instance { get; private set; }
    public override Action<InventoryCell, PointerEventData> onEndDrag => (cell, eventData) =>
    {
        base.onEndDrag?.Invoke(cell, eventData);
        _quickSlotsController.UpdateQuickSlots(inventoryCells);
    };


    protected override void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        base.Awake();
        ObserverPattern.Observer.AddListener(EvenID.AddToInventory, OnAddToInventory);
        ObserverPattern.Observer.AddListener(EvenID.DropFromInventory, OnRemoveFromInventory);
    }


    public override void AddItemsCount(InventoryItem item, int count, out int remaining)
    {
        base.AddItemsCount(item, count, out remaining);

        _quickSlotsController.UpdateQuickSlots(inventoryCells);
    }

   
    public override void NotifyCellsUpdate(InventoryCell cell)
    {
        base.NotifyCellsUpdate(cell);
        _quickSlotsController.UpdateQuickSlots(inventoryCells);
    }


    private void OnAddToInventory(object[] data)
    {
        if (data.Length < 2) return;

        var item = data[0] as InventoryItem;
        if (item == null) return;

        if (data[1] is int count)
        {
            AddItemsCount(item, count, out _);
        }
    }

    private void OnRemoveFromInventory(object[] data)
    {
        var cell = data[0] as InventoryCell;
        int amount = (int)data[1];

        if (cell == null || amount <= 0) return;

        cell.ItemsCount = Math.Max(0, cell.ItemsCount - amount);

        Debug.Log($"OnRemoveFromInventory called with cell: {cell.Item}, amount: {cell.ItemsCount}");

        if (cell.ItemsCount <= 0)
        {
            cell.SetInventoryItem(null);
            Debug.Log($"Cell is now empty after removing items.");
        }
        cell.UpdateCellUI();
        
        _quickSlotsController.UpdateQuickSlots(inventoryCells);
    }

    public void UsingItem(int amount, InventoryCell cell = null, InventoryItem item = null)
    {
        // Nếu cell được cung cấp, sử dụng trực tiếp
        if (cell != null)
        {
            OnRemoveFromInventory(new object[] { cell, amount });
            return;
        }

        // Nếu cell là null nhưng item được cung cấp, tìm cell chứa item đó
        if (item != null)
        {
            var targetCell = FindCellWithItem(item);
            if (targetCell != null)
            {
                OnRemoveFromInventory(new object[] { targetCell, amount });
                return;
            }
        }

        Debug.LogWarning("UsingItem: Phải cung cấp cell hoặc item");
    }

    public int GetItemCount(InventoryItem item)
    {
        if (item == null)
        {
            return 0;
        }

        int total = 0;
        foreach (InventoryCell cell in inventoryCells)
        {
            if (cell.Item == item)
            {
                total += cell.ItemsCount;
            }
        }

        return total;
    }

    public void ClearAllItems()
    {
        foreach (InventoryCell cell in inventoryCells)
        {
            cell.SetInventoryItem(null);
            cell.ItemsCount = 0;
            cell.UpdateCellUI();
        }

        if (_quickSlotsController != null)
        {
            _quickSlotsController.UpdateQuickSlots(inventoryCells);
        }
    }

    public void RemoveRandomItemStacks(int minStacks, int maxStacks)
    {
        List<InventoryCell> filledCells = new List<InventoryCell>();
        foreach (InventoryCell cell in inventoryCells)
        {
            if (cell.Item != null && cell.ItemsCount > 0)
            {
                filledCells.Add(cell);
            }
        }

        if (filledCells.Count == 0)
        {
            return;
        }

        int stacksToRemove = Mathf.Clamp(
            UnityEngine.Random.Range(minStacks, maxStacks + 1),
            0,
            filledCells.Count
        );

        for (int i = 0; i < stacksToRemove; i++)
        {
            int randomIndex = UnityEngine.Random.Range(0, filledCells.Count);
            InventoryCell cell = filledCells[randomIndex];
            filledCells.RemoveAt(randomIndex);

            cell.SetInventoryItem(null);
            cell.ItemsCount = 0;
            cell.UpdateCellUI();
        }

        if (_quickSlotsController != null)
        {
            _quickSlotsController.UpdateQuickSlots(inventoryCells);
        }
    }

    public int GetAvailableSpace(InventoryItem item)
    {
        if (item == null || !CanAddItemType(item))
        {
            return 0;
        }

        int availableSpace = 0;
        foreach (InventoryCell cell in inventoryCells)
        {
            if (cell.Item == item)
            {
                availableSpace += Mathf.Max(0, item.maxItemsCount - cell.ItemsCount);
            }
            else if (cell.Item == null)
            {
                availableSpace += item.maxItemsCount;
            }
        }

        return availableSpace;
    }

    public int GetAvailableSpaceAfterRemoving(
        InventoryItem itemToRemove,
        int removeAmount,
        InventoryItem itemToAdd
    )
    {
        int availableSpace = GetAvailableSpace(itemToAdd);
        if (itemToRemove == null || itemToAdd == null || itemToRemove == itemToAdd || removeAmount <= 0)
        {
            return availableSpace;
        }

        int remainingRemoval = removeAmount;
        foreach (InventoryCell cell in inventoryCells)
        {
            if (cell.Item != itemToRemove || cell.ItemsCount <= 0)
            {
                continue;
            }

            if (remainingRemoval >= cell.ItemsCount)
            {
                availableSpace += itemToAdd.maxItemsCount;
            }

            remainingRemoval -= Mathf.Min(remainingRemoval, cell.ItemsCount);
            if (remainingRemoval <= 0)
            {
                break;
            }
        }

        return availableSpace;
    }

    public bool TryRemoveItems(InventoryItem item, int amount)
    {
        if (item == null || amount <= 0 || GetItemCount(item) < amount)
        {
            return false;
        }

        int remaining = amount;
        foreach (InventoryCell cell in inventoryCells)
        {
            if (cell.Item != item || cell.ItemsCount <= 0)
            {
                continue;
            }

            int toRemove = Mathf.Min(remaining, cell.ItemsCount);
            OnRemoveFromInventory(new object[] { cell, toRemove });
            remaining -= toRemove;

            if (remaining <= 0)
            {
                return true;
            }
        }

        return false;
    }
}
