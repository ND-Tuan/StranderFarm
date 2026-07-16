using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StorageController : ContainerBase
{
    private Chest _currentChest;
    private bool _isLoadingFromChest;
    public Chest CurrentChest => _currentChest;

    
    public void OpenStorage(Chest chest)
    {
        if(_currentChest == chest) return;
           
        SaveToChest();
        _currentChest = chest;
        
        LoadCellsToUI(_currentChest.GetCells());
        
    }

    public void UpdateStorage(Chest chest)
    {
        if (_currentChest != chest) return;

        LoadCellsToUI(_currentChest.GetCells());
    }

    private void LoadCellsToUI(List<StorageItem> cells)
    {
        _isLoadingFromChest = true;

        try
        {
            if (cells != null)
            {
                for (int i = 0; i < inventoryCells.Count; i++)
                {
                    if (i < cells.Count)
                        inventoryCells[i].MigrateCell(cells[i]);
                    else
                        inventoryCells[i].SetInventoryItem(null);
                }
            }

            foreach (var cell in inventoryCells)
            {
                cell.UpdateCellUI();
            }
        }
        finally
        {
            _isLoadingFromChest = false;
        }
    }

    public void CloseStorage()
    {
        if (_currentChest == null)
        {
            return;
        }

        SaveToChest();
        _currentChest._storageController = null;
        _currentChest = null;
    }

    public void SaveToChest()
    {
        if (_currentChest == null) return;

        _currentChest.SaveItems(inventoryCells.Select(s => new StorageItem
        {
            item = s.Item,
            itemsCount = s.ItemsCount
        }).ToList());
    }

    public override void NotifyCellsUpdate(InventoryCell cell)
    {
        if (_isLoadingFromChest)
        {
            return;
        }
        
        base.NotifyCellsUpdate(cell);

        if (_currentChest != null)
        {
            SaveToChest();
            _currentChest.ExecuteUpdate();
        }
    }
}
