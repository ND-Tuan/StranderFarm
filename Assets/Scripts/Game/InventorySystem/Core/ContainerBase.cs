using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ContainerBase : MonoBehaviour
{
    public List<InventoryCell> inventoryCells = new List<InventoryCell>();
    [SerializeField] protected CellsCallbacksController _callbacksController;
    [SerializeField] protected List<ItemType> allowedItemTypes = new List<ItemType>();

    public Action<InventoryCell, PointerEventData> onBeginDrag => _callbacksController.onBeginDrag;
    public Action<InventoryCell, PointerEventData> onDrag => _callbacksController.onDrag;
    public virtual Action<InventoryCell, PointerEventData> onEndDrag => _callbacksController.onEndDrag;
    public Action<InventoryCell, PointerEventData> onDrop => _callbacksController.onDrop;
    public Action<InventoryCell, PointerEventData> onClick => _callbacksController.onClick;

    private bool _isInitialized = false;
    public bool IsInitialized => _isInitialized;
    public CellsCallbacksController CallbacksController => _callbacksController;

    protected virtual void Awake()
    {
        // Initialize with all item types if empty (default behavior)
        if (allowedItemTypes.Count == 0)
        {
            allowedItemTypes.AddRange(System.Enum.GetValues(typeof(ItemType)) as ItemType[]);
        }

        foreach (var cell in inventoryCells)
        {
            cell.Init(this);
        }

        _isInitialized = true;
    }

    public void AddInventoryCell(InventoryCell cell) => inventoryCells.Add(cell);

    public bool TryGetEmptyCell(out InventoryCell cell)
    {
        foreach (var c in inventoryCells)
        {
            if (c.Item == null)
            {
                cell = c;
                return true;
            }
        }
        cell = null;
        return false;
    }

    public bool TryGetCellWithFreeSpace(InventoryItem item, out InventoryCell cell)
    {
        foreach (var c in inventoryCells)
        {
            if (c.Item == item && c.ItemsCount < item.maxItemsCount)
            {
                cell = c;
                return true;
            }
        }
        cell = null;
        return false;
    }

    protected bool IsItemTypeAllowed(InventoryItem item)
    {
        return allowedItemTypes.Contains(item.type);
    }

    public bool CanAddItemType(InventoryItem item)
    {
        if (item == null) return false;
        return IsItemTypeAllowed(item);
    }

    public virtual void AddItemsCount(InventoryItem item, int count, out int remaining)
    {
        remaining = count;

        // Check if item type is allowed
        if (!IsItemTypeAllowed(item))
        {
            ObserverPattern.Observer.PostEvent(EvenID.DropIteam, new object[] { item, count });
            return;
        }

        while (remaining > 0)
        {
            if (TryGetCellWithFreeSpace(item, out var cell))
            {
                remaining = FillExistingCell(cell, item, remaining);
            }
            else if (TryGetEmptyCell(out cell))
            {
                remaining = FillNewCell(cell, item, remaining);
            }
            else 
            {
                // Inventory is full, drop remaining items
                ObserverPattern.Observer.PostEvent(EvenID.DropIteam, new object[] { item, remaining });
                remaining = 0;
                break;
            }
        }
    }

    private int FillExistingCell(InventoryCell cell, InventoryItem item, int availableCount)
    {
        int spaceLeft = item.maxItemsCount - cell.ItemsCount;
        int amountToAdd = Mathf.Min(spaceLeft, availableCount);

        cell.ItemsCount = cell.ItemsCount + amountToAdd;
        cell.UpdateCellUI();

        return availableCount - amountToAdd;
    }

    private int FillNewCell(InventoryCell cell, InventoryItem item, int availableCount)
    {
        int amountToAdd = Mathf.Min(item.maxItemsCount, availableCount);

        cell.SetInventoryItem(item);
        cell.ItemsCount = amountToAdd;
        cell.UpdateCellUI();

        return availableCount - amountToAdd;
    }

    protected InventoryCell FindCellWithItem(InventoryItem item)
    {
        foreach (var cell in inventoryCells)
        {
            if (cell.Item == item && cell.ItemsCount > 0)
            {
                return cell;
            }
        }
        return null;
    }

    public virtual void NotifyCellsUpdate(InventoryCell cell)
    {
        
    }
}
