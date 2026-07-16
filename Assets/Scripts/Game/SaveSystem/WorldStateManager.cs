using UnityEngine;
using UnityEngine.AddressableAssets;
using System.IO;
using System.Collections.Generic;
using System.Linq;

// Quản lý lưu/tải trạng thái thế giới (Soild, vật thể, etc.)
// Mapping giữa GUID → prefab, auto-load từ Addressables label
public class WorldStateManager : MonoBehaviour
{
    private static string worldSavePath;
    private const string WORLD_SAVE_FILENAME = "world_save.json";
    [SerializeField] private AssetReferenceGameObject[] saveablePrefabs; 
    [SerializeField] private string autoLoadLabel = "Saveable";
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private Transform worldRoot; // Parent transform để spawn objects

    // Dictionary lưu trữ SaveableObject objects đã tạo
    private Dictionary<string, SaveableObject> registeredObjects = new Dictionary<string, SaveableObject>();
    // Dictionary cache prefab từ Addressables (GUID → Prefab)
    [SerializeField] private Dictionary<string, GameObject> prefabDictionary = new Dictionary<string, GameObject>();

    private Dictionary<string, InventoryItem> inventoryItemDictionary = new Dictionary<string, InventoryItem>();

    public List<SaveableObject> loadedObjectsData = new List<SaveableObject>();

    private void OnEnable()
    {
        InitializeSavePath();
        ResolveDayNightCycle();
        InitializePrefabDictionary();
        InitializeInventoryItemDictionary();
    }

    private void ResolveDayNightCycle()
    {
        if (dayNightCycle == null)
        {
            dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        }
    }

    private void InitializeSavePath()
    {
        worldSavePath = Path.Combine(Application.persistentDataPath, WORLD_SAVE_FILENAME);
    }

    // Tạo dictionary mapping AssetGUID → Prefab
    private void InitializePrefabDictionary()
    {
        prefabDictionary.Clear();
        var prefabRefs = CollectPrefabReferences();
        LoadPrefabsIntoDictionary(prefabRefs);
    }

    // Thu thập AssetReferences từ tay + auto-load từ label
    private List<AssetReferenceGameObject> CollectPrefabReferences()
    {
        List<AssetReferenceGameObject> prefabRefs = new List<AssetReferenceGameObject>();

        // Prefab kéo tay
        if (saveablePrefabs != null)
        {
            prefabRefs.AddRange(saveablePrefabs);
        }

        // Auto load từ label
        var locationsHandle = Addressables.LoadResourceLocationsAsync(
                autoLoadLabel,
                typeof(GameObject));

        locationsHandle.WaitForCompletion();

        if (locationsHandle.Result != null)
        {
            foreach (var location in locationsHandle.Result)
            {
                var assetRef = new AssetReferenceGameObject(location.PrimaryKey);

                // Tránh duplicate
                bool exists = prefabRefs.Exists(x =>
                    x.AssetGUID == assetRef.AssetGUID);

                if (!exists)
                {
                    prefabRefs.Add(assetRef);
                }
            }
        }

        Addressables.Release(locationsHandle);

        return prefabRefs;
    }

    // Load từng prefab từ AssetReferences vào dictionary
    private void LoadPrefabsIntoDictionary(List<AssetReferenceGameObject> prefabRefs)
    {
        if (prefabRefs.Count == 0)
        {
            Debug.LogWarning("[WorldStateManager] No saveable prefabs found!");
            return;
        }

        Debug.Log($"[WorldStateManager] Found {prefabRefs.Count} prefab references");

        foreach (var assetRef in prefabRefs)
        {
            try
            {
                var assetHandle = Addressables.LoadAssetAsync<GameObject>(assetRef);
                GameObject prefab = assetHandle.WaitForCompletion();

                if (prefab != null)
                {
                    var saveable = prefab.GetComponent<SaveableObject>();

                    if (saveable != null)
                    {
                        string prefabName = prefab.name;

                        prefabDictionary[prefabName] = prefab;

                        Debug.Log($"[WorldStateManager] Registered: {prefabName}");
                    }
                    else
                    {
                        Debug.LogWarning($"[WorldStateManager] {prefab.name} doesn't have SaveableObject component!");
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[WorldStateManager] Failed to load asset {assetRef.AssetGUID}: {e.Message}");
            }
        }

        Debug.Log($"[WorldStateManager] Loaded {prefabDictionary.Count} saveable prefabs");
    }
    

    // Khởi tạo dictionary inventory items
    private void InitializeInventoryItemDictionary()
    {
        inventoryItemDictionary.Clear();

        foreach (var item in GameManager.Instance.GetAllInventoryItems())
        {
            if (item != null)
            {
                inventoryItemDictionary[item.itemName] = item;
                Debug.Log($"[WorldStateManager] Registered inventory item: {item.itemName}");
            }
        }
    }

    // Đăng ký object muốn được lưu
    public void RegisterObject(string objectID, SaveableObject saveable)
    {
        if (!registeredObjects.ContainsKey(objectID))
        {
            registeredObjects[objectID] = saveable;
            Debug.Log($"[WorldStateManager] Registered object: {objectID}");
            loadedObjectsData.Add(saveable);
        }
    }

    // Hủy đăng ký object
    public void UnregisterObject(string objectID)
    {
        if (registeredObjects.ContainsKey(objectID))
        {
            SaveableObject saveable = registeredObjects[objectID];
            registeredObjects.Remove(objectID);
            loadedObjectsData.Remove(saveable);
            Debug.Log($"[WorldStateManager] Unregistered object: {objectID}");
        }
    }

    // Lưu toàn bộ world state
    public void SaveWorldState()
    {
        var worldData = new WorldSaveData();

        ResolveDayNightCycle();
        if (dayNightCycle != null)
        {
            worldData.hasSavedWorldTime = true;
            worldData.currentDay = dayNightCycle.CurrentDay;
            worldData.currentHour = dayNightCycle.CurrentHour;
        }

        foreach (var kvp in registeredObjects)
        {
            var objectID = kvp.Key;
            var saveable = kvp.Value;
            
            if (saveable != null)
            {
                var objData = saveable.GetSaveData();
                worldData.saveableObjects.Add(objData);
                Debug.Log($"[WorldStateManager] Saved: {objectID}");
            }
        }

        string json = JsonUtility.ToJson(worldData, true);
        File.WriteAllText(worldSavePath, json);

        Debug.Log($"[WorldStateManager] World state saved to: {worldSavePath}");
        Debug.Log($"[WorldStateManager] Total objects saved: {worldData.saveableObjects.Count}");
    }

    // Tải world state
    public void LoadWorldState()
    {
        if (!File.Exists(worldSavePath))
        {
            Debug.LogWarning($"[WorldStateManager] World save file not found: {worldSavePath}");
            return;
        }

        try
        {
            string json = File.ReadAllText(worldSavePath);
            var worldData = JsonUtility.FromJson<WorldSaveData>(json);

            ResolveDayNightCycle();
            if (worldData.hasSavedWorldTime && dayNightCycle != null)
            {
                dayNightCycle.SetTime(worldData.currentDay, worldData.currentHour);
                Debug.Log($"[WorldStateManager] Restored world time: day {worldData.currentDay}, hour {worldData.currentHour:0.00}");
            }

            Debug.Log($"[WorldStateManager] Loading world state...");
            Debug.Log($"[WorldStateManager] Total objects to load: {worldData.saveableObjects.Count}");

            foreach (var objData in worldData.saveableObjects)
            {
                if(!string.IsNullOrEmpty(objData.InvetoryItemName))
                {
                    // Nếu object này có liên kết với inventory item, tìm item đó để truyền vào LoadSaveableObject
                    if (inventoryItemDictionary.TryGetValue(objData.InvetoryItemName, out InventoryItem inventoryItem))
                    {
                        LoadSaveableObject(objData, inventoryItem);
                    }
                    else
                    {
                        Debug.LogWarning($"[WorldStateManager] Inventory item not found for: {objData.InvetoryItemName}. Loading object without item reference.");
                        LoadSaveableObject(objData);
                    }
                }
                else
                {
                    LoadSaveableObject(objData);
                }
            }

            Debug.Log($"[WorldStateManager] World state loaded successfully!");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[WorldStateManager] Error loading world state: {e.Message}");
        }
    }

    // Tải một object duy nhất từ save data
    private void LoadSaveableObject(SaveableObjectData objData, InventoryItem inventoryItem = null)
    {
        Debug.Log($"[WorldStateManager] Loading object: {objData.objectID} (GUID: {objData.objectType})");

        // Tìm prefab từ dictionary
        if (!prefabDictionary.TryGetValue(objData.objectType, out GameObject prefab))
        {
            Debug.LogError($"[WorldStateManager] Prefab not found for GUID: {objData.objectType}");
            return;
        }

        // Spawn object tại vị trí
        var position = objData.GetPosition();
        var rotation = objData.GetRotation();
        var spawnedObject = PoolManager.Instance.Get(prefab);
        spawnedObject.transform.SetParent(null);
        spawnedObject.transform.SetPositionAndRotation(position, rotation);
        spawnedObject.SetActive(true);

        // GetComponent SaveableObject
        var saveable = spawnedObject.GetComponent<SaveableObject>();
        if (saveable == null)
        {
            Debug.LogError($"[WorldStateManager] SaveableObject component not found on spawned object from GUID: {objData.objectType}");
            return;
        }

        // Tải dữ liệu
        saveable.LoadFromSaveData(objData, inventoryItem);

        // Đăng ký object để lưu sau này
        string objectID = objData.objectID;
        RegisterObject(objectID, saveable);

        Debug.Log($"[WorldStateManager] ✓ Object loaded at position: {position}");
    }

    // Kiểm tra có world save tồn tại
    public bool WorldSaveExists()
    {
        return File.Exists(worldSavePath);
    }

    // Xóa world save
    public void DeleteWorldSave()
    {
        if (File.Exists(worldSavePath))
        {
            File.Delete(worldSavePath);
            Debug.Log("[WorldStateManager] World save file deleted!");
        }
    }

    // Lấy đường dẫn world save file
    public static string GetWorldSavePath()
    {
        if (string.IsNullOrEmpty(worldSavePath))
        {
            worldSavePath = Path.Combine(Application.persistentDataPath, WORLD_SAVE_FILENAME);
        }
        return worldSavePath;
    }
}
