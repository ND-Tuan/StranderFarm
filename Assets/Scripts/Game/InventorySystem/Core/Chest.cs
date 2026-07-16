using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//it's a chest for storing items
public class Chest : SaveableObject
{
    [SerializeField, Min(1)] private int capacity = 8;
    private List<StorageItem> _storageItems = new List<StorageItem>();

    public StorageController _storageController;

    public System.Action callback;

    public int Capacity => capacity;

    protected override void OnEnable()
    {
        EnsureSlotCount();
        base.OnEnable();
    }

    public void SetCapacity(int slotCount)
    {
        capacity = Mathf.Max(1, slotCount);
        EnsureSlotCount();
    }

    /// <summary>Moves one item atomically, respecting slot and stack limits.</summary>
    public bool TryTransferOneTo(Chest destination)
    {
        if (destination == null || destination == this)
        {
            return false;
        }

        EnsureSlotCount();
        destination.EnsureSlotCount();

        for (int sourceIndex = 0; sourceIndex < _storageItems.Count; sourceIndex++)
        {
            StorageItem source = _storageItems[sourceIndex];
            if (source == null || source.item == null || source.itemsCount <= 0)
            {
                continue;
            }

            int destinationIndex = destination.FindDestinationSlot(source.item);
            if (destinationIndex < 0)
            {
                continue;
            }

            StorageItem target = destination._storageItems[destinationIndex];
            if (target.item == null)
            {
                target.item = source.item;
                target.itemsCount = 0;
            }

            target.itemsCount++;
            source.itemsCount--;
            if (source.itemsCount <= 0)
            {
                source.item = null;
                source.itemsCount = 0;
            }

            UpdateStorage();
            destination.UpdateStorage();
            ExecuteUpdate();
            destination.ExecuteUpdate();
            return true;
        }

        return false;
    }

    public void ProceedStorage(StorageController storageController)
    {
        storageController.OpenStorage(this);
        _storageController = storageController;
    }

    public void UpdateStorage()
    {
        if (_storageController != null)
        {
            _storageController.UpdateStorage(this);
        }
    }

    public void SaveItems(List<StorageItem> storageItems)
    {
        _storageItems = storageItems ?? new List<StorageItem>();
        EnsureSlotCount();
        //here you can save the items to a file
    }
    

    internal List<StorageItem> GetCells()
    {
        EnsureSlotCount();
        return _storageItems;
    }

    private int FindDestinationSlot(InventoryItem item)
    {
        int emptyIndex = -1;
        for (int i = 0; i < _storageItems.Count; i++)
        {
            StorageItem slot = _storageItems[i];
            if (slot.item == item && slot.itemsCount < item.maxItemsCount)
            {
                return i;
            }

            if (emptyIndex < 0 && (slot.item == null || slot.itemsCount <= 0))
            {
                emptyIndex = i;
            }
        }

        return emptyIndex;
    }

    /// <summary>Adds the full amount or nothing when there is not enough room.</summary>
    public bool TryAddItems(InventoryItem item, int count)
    {
        if (item == null || count <= 0)
        {
            return false;
        }

        EnsureSlotCount();
        int freeSpace = 0;
        for (int i = 0; i < _storageItems.Count; i++)
        {
            StorageItem slot = _storageItems[i];
            if (slot.item == item)
            {
                freeSpace += Mathf.Max(0, item.maxItemsCount - slot.itemsCount);
            }
            else if (slot.item == null || slot.itemsCount <= 0)
            {
                freeSpace += item.maxItemsCount;
            }
        }

        if (freeSpace < count)
        {
            return false;
        }

        int remaining = count;
        while (remaining > 0)
        {
            int slotIndex = FindDestinationSlot(item);
            StorageItem slot = _storageItems[slotIndex];
            if (slot.item == null)
            {
                slot.item = item;
                slot.itemsCount = 0;
            }

            int added = Mathf.Min(remaining, item.maxItemsCount - slot.itemsCount);
            slot.itemsCount += added;
            remaining -= added;
        }

        UpdateStorage();
        ExecuteUpdate();
        return true;
    }

    /// <summary>Drops every stored stack into the world and clears the chest.</summary>
    public void DropAllItems(Vector3 dropPosition)
    {
        EnsureSlotCount();
        bool changed = false;

        for (int i = 0; i < _storageItems.Count; i++)
        {
            StorageItem slot = _storageItems[i];
            if (slot == null || slot.item == null || slot.itemsCount <= 0)
            {
                continue;
            }

            float angle = i * Mathf.PI * (3f - Mathf.Sqrt(5f));
            float radius = 0.45f + 0.08f * Mathf.Sqrt(i);
            Vector3 stackDropPosition = dropPosition + new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius
            );

            ObserverPattern.Observer.PostEvent(
                EvenID.DropIteam,
                new object[] { slot.item, slot.itemsCount, stackDropPosition, true, false }
            );

            slot.item = null;
            slot.itemsCount = 0;
            changed = true;
        }

        if (!changed) return;
        UpdateStorage();
        ExecuteUpdate();
    }

    private void EnsureSlotCount()
    {
        if (_storageItems == null)
        {
            _storageItems = new List<StorageItem>();
        }

        while (_storageItems.Count < capacity)
        {
            _storageItems.Add(new StorageItem());
        }

        // Never truncate non-empty data when an old save contains more slots.
        while (_storageItems.Count > capacity)
        {
            int last = _storageItems.Count - 1;
            StorageItem slot = _storageItems[last];
            if (slot != null && slot.item != null && slot.itemsCount > 0)
            {
                break;
            }
            _storageItems.RemoveAt(last);
        }
    }

    public override SaveableObjectData GetSaveData()
    {
        var chestData = new ChestData(_storageItems);
        string stateJson = JsonUtility.ToJson(chestData, true);

        var objData = new SaveableObjectData(
            GetObjectID(),
            GetObjectType(),
            null,
            transform.position,
            transform.rotation,
            stateJson
        );

        return objData;
    }

    public override void LoadFromSaveData(SaveableObjectData data, InventoryItem inventoryItem)
    {
        objectID = data.objectID;
        ChestData chestData = JsonUtility.FromJson<ChestData>(data.stateData);
        _storageItems.Clear();

        if (chestData.storageItems != null)
        {
            var allItems = GameManager.Instance.GetAllInventoryItems();
            
            foreach (var serializedItem in chestData.storageItems)
            {
                if (!string.IsNullOrEmpty(serializedItem.itemName))
                {
                    InventoryItem foundItem = allItems.FirstOrDefault(item => item.itemName == serializedItem.itemName);
                    
                    if (foundItem != null)
                    {
                        _storageItems.Add(new StorageItem 
                        { 
                            item = foundItem, 
                            itemsCount = serializedItem.itemsCount 
                        });
                    }
                    else
                    {
                        Debug.LogWarning($"[Chest] Item not found: {serializedItem.itemName}");
                    }
                }
            }
        }

        EnsureSlotCount();
    }

    public void ExecuteUpdate()
    {
        callback?.Invoke();
    }
}
