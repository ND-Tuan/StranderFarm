using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class SaveSystem : MonoBehaviour
{
    private static string savePath;
    private const string SAVE_FILENAME = "inventory_save.json";

    // Reference để tìm kiếm InventoryItem ScriptableObjects

    private InventorySaveData _currentSaveData;

    private void OnEnable()
    {
        InitializeSavePath();
    }

    private void InitializeSavePath()
    {
        savePath = Path.Combine(Application.persistentDataPath, SAVE_FILENAME);
    }

    // Thêm một container vào dữ liệu sẽ lưu
    public void AddContainerToSave(ContainerBase container, string containerName)
    {
        if (_currentSaveData == null)
        {
            _currentSaveData = new InventorySaveData();
        }

        var containerData = new ContainerData(containerName);

        foreach (var cell in container.inventoryCells)
        {
            if (cell.Item != null && cell.ItemsCount > 0)
            {
                var itemData = new InventoryItemData(cell.Item.name, cell.ItemsCount);
                containerData.items.Add(itemData);
            }
        }

        _currentSaveData.containers.Add(containerData);
    }

    // Lưu tất cả containers đã thêm vào một file JSON duy nhất
    public void SaveAll()
    {
        if (_currentSaveData == null || _currentSaveData.containers.Count == 0)
        {
            Debug.LogWarning("No containers to save!");
            return;
        }

        string json = JsonUtility.ToJson(_currentSaveData, true);
        File.WriteAllText(savePath, json);

        Debug.Log($"All data saved to: {savePath}");
    }

    // Lưu nhanh từ một container duy nhất
    public void SaveInventory(ContainerBase container, string containerName = "Inventory")
    {
        _currentSaveData = new InventorySaveData();
        AddContainerToSave(container, containerName);
        SaveAll();
    }

    // Lưu dữ liệu từ nhiều containers cùng một lúc
    public void SaveMultipleContainers(List<ContainerBase> containers, List<string> containerNames)
    {
        if (containers.Count != containerNames.Count)
        {
            Debug.LogError("Số lượng containers không khớp với số lượng tên!");
            return;
        }

        _currentSaveData = new InventorySaveData();

        for (int i = 0; i < containers.Count; i++)
        {
            AddContainerToSave(containers[i], containerNames[i]);
        }

        SaveAll();
    }


    // Tải dữ liệu từ JSON vào inventory container
    public void LoadInventory(ContainerBase container)
    {
        if (!File.Exists(savePath))
        {
            Debug.LogWarning($"Save file not found: {savePath}");
            return;
        }

        try
        {
            string json = File.ReadAllText(savePath);
            var saveData = JsonUtility.FromJson<InventorySaveData>(json);

            if (saveData.containers.Count == 0)
            {
                Debug.LogWarning("No containers found in save file!");
                return;
            }

            // Lấy container đầu tiên
            var containerData = saveData.containers[0];
            LoadContainerData(container, containerData);

            Debug.Log("Inventory loaded successfully!");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error loading inventory: {e.Message}");
        }
    }

    // Tải toàn bộ dữ liệu từ file JSON
    public InventorySaveData LoadAllData()
    {
        if (!File.Exists(savePath))
        {
            Debug.LogWarning($"Save file not found: {savePath}");
            return null;
        }

        try
        {
            string json = File.ReadAllText(savePath);
            var saveData = JsonUtility.FromJson<InventorySaveData>(json);
            Debug.Log($"Loaded {saveData.containers.Count} containers from file");
            return saveData;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error loading data: {e.Message}");
            return null;
        }
    }

    // Tải inventory theo tên container cụ thể
    public void LoadInventoryByName(ContainerBase container, string containerName)
    {
        var saveData = LoadAllData();
        if (saveData == null) return;

        ContainerData targetContainer = null;
        foreach (var containerData in saveData.containers)
        {
            if (containerData.containerName == containerName)
            {
                targetContainer = containerData;
                break;
            }
        }

        if (targetContainer == null)
        {
            Debug.LogWarning($"Container not found: {containerName}");
            return;
        }

        LoadContainerData(container, targetContainer);
        Debug.Log($"Inventory '{containerName}' loaded successfully!");
    }

    // Tải dữ liệu cho một container cụ thể
    private void LoadContainerData(ContainerBase container, ContainerData containerData)
    {
        Debug.Log($"[SaveSystem] Starting to load container: {containerData.containerName}");
        Debug.Log($"[SaveSystem] Total items to load: {containerData.items.Count}");
        Debug.Log($"[SaveSystem] Total cells available: {container.inventoryCells.Count}");
        
    
        foreach (var itemInArray in GameManager.Instance.GetAllInventoryItems())
        {
            Debug.Log($"  - {itemInArray.name}");
        }

        // Clear inventory HOÀN TOÀN
        Debug.Log("[SaveSystem] Clearing all cells...");
        foreach (var cell in container.inventoryCells)
        {
            cell.SetInventoryItem(null);
            cell.ItemsCount = 0;
            // Force init cell nếu chưa được init
            if (cell.Item == null)
            {
                Debug.Log("[SaveSystem] Cell cleared successfully");
            }
        }

        // Tải items
        int cellIndex = 0;
        foreach (var itemData in containerData.items)
        {
            Debug.Log($"[SaveSystem] Loading item: {itemData.itemName} (count: {itemData.itemsCount})");
            
            var item = FindInventoryItemByName(itemData.itemName);
            
            if (item == null)
            {
                Debug.LogError($"[SaveSystem] ✗ Item NOT found: {itemData.itemName}");
                continue;
            }

            if (cellIndex >= container.inventoryCells.Count)
            {
                Debug.LogWarning($"[SaveSystem] ✗ No more empty cells for item: {itemData.itemName}");
                continue;
            }

            var cell = container.inventoryCells[cellIndex];
            cell.SetInventoryItem(item);
            cell.ItemsCount = itemData.itemsCount;
            Debug.Log($"[SaveSystem] ✓ Loaded: {itemData.itemName} into cell {cellIndex}, count: {itemData.itemsCount}");
            cellIndex++;
        }

        // Cập nhật UI cho tất cả cells
        Debug.Log("[SaveSystem] Updating all cells UI...");
        foreach (var cell in container.inventoryCells)
        {
            cell.UpdateCellUI();
        }
        
        Debug.Log($"[SaveSystem] ✓ Load complete. Successfully loaded {cellIndex} items");
    }

    // Tìm InventoryItem bằng tên
    private InventoryItem FindInventoryItemByName(string itemName)
    {
        foreach (var item in GameManager.Instance.GetAllInventoryItems())
        {
            if (item != null && item.name == itemName)
            {
                return item;
            }
        }
        return null;
    }
   // Debug: Hiển thị tất cả items có sẵn

    // Xóa file save
    public void DeleteSave()
    {
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
            _currentSaveData = null;
            Debug.Log("Save file deleted!");
        }
    }

    // Kiểm tra xem có file save tồn tại hay không
    public bool SaveExists()
    {
        return File.Exists(savePath);
    }

    // Lấy đường dẫn file save
    public static string GetSavePath()
    {
        if (string.IsNullOrEmpty(savePath))
        {
            savePath = Path.Combine(Application.persistentDataPath, SAVE_FILENAME);
        }
        return savePath;
    }

    // Xóa dữ liệu cache
    public void ClearSaveData()
    {
        _currentSaveData = null;
    }
}
