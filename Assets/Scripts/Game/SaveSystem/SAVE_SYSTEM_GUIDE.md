# Hệ Thống Lưu Trữ Nâng Cao

## 📋 Tổng Quan

Hệ thống đã được nâng cấp để lưu trữ:
- ✅ **Inventory** - Lưu vào file `inventory_save.json`
- ✅ **World State** - Lưu vào file `world_save.json` (riêng biệt)
- ✅ Các vật thể trong thế giới (Soild, vân vân) - vị trí, trạng thái
- ✅ Tự động tạo lại vật thể từ dữ liệu khi load

## 🏗️ Kiến Trúc

### 1. **SaveableObject Base Class**
Tất cả vật thể muốn được lưu phải extend class này:

```csharp
public abstract class SaveableObject : MonoBehaviour, ISaveable
{
    protected virtual void Awake() 
    {
        // Tự động đăng ký với WorldStateManager
        worldStateManager.RegisterObject(GetObjectID(), this);
    }

    public abstract SaveableObjectData GetSaveData();      // Lấy dữ liệu để lưu
    public abstract void LoadFromSaveData(SaveableObjectData data); // Tải dữ liệu
    public abstract string GetObjectID();                   // ID duy nhất
}
```

### 2. **SaveableObjectPrefab - Mapping Prefab (ObjectType Tự Động)**
```csharp
public class SaveableObjectPrefab
{
    public GameObject prefab;    // Prefab để spawn (ObjectType auto-detect)
}

// ObjectType được tự động detect từ SaveableObject component
// Soild prefab → objectType = "Soild" (auto)
// Chest prefab → objectType = "Chest" (auto)
```

### 3. **Data Classes**

#### SaveableObjectData
```csharp
public class SaveableObjectData
{
    public string objectID;          // ID duy nhất
    public string objectType;        // "Soild", "Chest", etc.
    public float posX, posY, posZ;   // Vị trí
    public string stateData;         // JSON state data
    public float timeCreated;        // Thời điểm tạo
}
```

#### SoildData
```csharp
public class SoildData
{
    public bool isInUse;             // Đang trồng?
    public bool isMatured;           // Chín chưa?
    public string plantedCropName;   // Tên cây trồng
    public float growthProgress;     // 0-1 tiến độ
}
```

#### WorldSaveData
```csharp
public class WorldSaveData
{
    public List<SaveableObjectData> saveableObjects;
    public long saveTimestamp;
    public string gameVersion;
}
```

## 🔧 Setup

### Bước 1: Tạo Manager
1. Tạo GameObject "SaveManager"
2. Attach 3 scripts:
   - `SaveSystem`
   - `WorldStateManager`
   - `SaveLoadManager`

### Bước 2: Assign References

**SaveSystem:**
- `allInventoryItems[]` - Assign tất cả InventoryItems

**WorldStateManager:**
- `allInventoryItems[]` - Assign tất cả InventoryItems (để tìm crop khi load)
- `saveablePrefabs[]` - **Danh sách các prefab muốn lưu (ObjectType tự động detect):**
  - Chỉ cần assign prefab, objectType sẽ tự động lấy từ SaveableObject component
  - Ví dụ: Assign Soild prefab → objectType tự động = "Soild"
- `worldRoot` - Transform parent để spawn objects

**SaveLoadManager:**
- `saveSystem` - Assign SaveSystem
- `worldStateManager` - Assign WorldStateManager
- `inventoryContainer` - Assign InventoryController
- `containerName` - Tên inventory ("PlayerInventory")

### Bước 3: Extend SaveableObject (ví dụ Soild)

```csharp
public class Soild : SaveableObject
{
    // ... existing code ...

    public SaveableObjectData GetSaveData()
    {
        var soildData = new SoildData(_isInUse, _isMatured, _plantedCrop?.name, _growthProgress);
        string stateJson = JsonUtility.ToJson(soildData);
        return new SaveableObjectData(GetObjectID(), "Soild", transform.position, stateJson);
    }

    public void LoadFromSaveData(SaveableObjectData data)
    {
        var soildData = JsonUtility.FromJson<SoildData>(data.stateData);
        _isInUse = soildData.isInUse;
        _isMatured = soildData.isMatured;
        _growthProgress = soildData.growthProgress;
    }

    public string GetObjectID()
    {
        return $"Soild_{gameObject.name}_{transform.position.GetHashCode()}";
    }
}
```

## 💻 Cách Sử Dụng

### Quy Trình Load (Tự Động)

**Khi SaveLoadManager.Start():**

1. **WorldStateManager.LoadWorldState()**
   ```
   Đọc world_save.json
   └─ Với mỗi SaveableObjectData:
      ├─ Tìm prefab từ danh sách (dựa trên objectType)
      ├─ Spawn prefab tại vị trí
      ├─ GetComponent<SaveableObject>() từ spawned object
      ├─ Chạy LoadFromSaveData()
      └─ RegisterObject() - lưu SaveableObject để lần sau lưu
   ```

2. **SaveSystem.LoadInventory()** (sau 0.5s delay)
   ```
   Đọc inventory_save.json
   └─ Khôi phục items vào inventory cells
   ```

### Quy Trình Save (Tự Động mỗi 5 phút)

**Khi SaveLoadManager.SaveAll():**

1. **WorldStateManager.SaveWorldState()**
   ```
   Lặp qua registeredObjects Dictionary
   └─ Với mỗi SaveableObject:
      ├─ Chạy GetSaveData()
      └─ Thêm vào SaveableObjectData list
   
   Lưu vào world_save.json
   ```

2. **SaveSystem.SaveInventory()**
   ```
   Lặp qua inventory cells
   └─ Với mỗi cell có item:
      ├─ Lấy item name và count
      └─ Thêm vào save data
   
   Lưu vào inventory_save.json
   ```

### Đăng ký Objects Thủ Công

Nếu bạn tạo objects mới trong game (không từ load):

```csharp
public class GameManager : MonoBehaviour
{
    [SerializeField] private WorldStateManager worldStateManager;
    [SerializeField] private Soild[] allSoils;

    private void Start()
    {
        // Đăng ký tất cả Soild có sẵn trong scene
        foreach (var soil in allSoils)
        {
            worldStateManager.RegisterObject(soil.GetObjectID(), soil);
        }
    }

    // Hoặc khi tạo object mới
    public void CreateNewSoil(Vector3 position)
    {
        var newSoil = Instantiate(soildPrefab, position, Quaternion.identity);
        var saveable = newSoil.GetComponent<SaveableObject>();
        worldStateManager.RegisterObject(saveable.GetObjectID(), saveable);
    }
}
```

### Hoặc Tự Động Tìm

```csharp
public class WorldStateExample : MonoBehaviour
{
    public void AutoFindAllSoils()
    {
        var allSoils = FindObjectsOfType<Soild>();
        foreach (var soil in allSoils)
        {
            worldStateManager.RegisterObject(soil.GetObjectID(), soil);
        }
    }
}
```

## 📄 Định Dạng File JSON

### inventory_save.json
```json
{
    "containers": [
        {
            "containerName": "PlayerInventory",
            "items": [
                {"itemName": "Corn", "itemsCount": 5}
            ]
        }
    ]
}
```

### world_save.json
```json
{
    "saveableObjects": [
        {
            "objectID": "Soild_Soil(Clone)_12345",
            "objectType": "Soild",
            "posX": 10.0,
            "posY": 1.0,
            "posZ": 5.0,
            "stateData": "{\"isInUse\":true,\"isMatured\":false,\"plantedCropName\":\"Corn\",\"growthProgress\":0.5}",
            "timeCreated": 1234567890.0
        }
    ],
    "saveTimestamp": 633456789012345678,
    "gameVersion": "1.0"
}
```

## 🎮 Keyboard Shortcuts (SaveSystemExample)
- **S** = Lưu inventory
- **L** = Tải inventory
- **D** = Xóa inventory save
- **C** = Kiểm tra inventory save

## 🚀 Quy Trình Khi Game Bắt Đầu

1. **WorldStateManager.LoadWorldState()** - Tải world state
   - Đọc file `world_save.json`
   - Spawn lại tất cả Soild từ dữ liệu
   - Khôi phục trạng thái (isInUse, isMatured, progress)

2. **SaveLoadManager** (với delay 0.5s)
   - Đảm bảo tất cả init xong

3. **SaveSystem.LoadInventory()** - Tải inventory
   - Đọc file `inventory_save.json`
   - Khôi phục items vào cells

## 🔄 Tạo Vật Thể Mới

Khi tạo vật thể mới trong game:
1. Nó sẽ được **spawn thông thường**
2. Khi save - WorldStateManager sẽ **capture trạng thái**
3. Khi load - WorldStateManager sẽ **tạo lại từ save data**

**Không cần** xóa object cũ, vì:
- Nếu không đăng ký → Sẽ bị xóa khi load
- Nếu đăng ký → Sẽ được load từ save data

## 🐛 Debug

```csharp
// Hiển thị inventory save data
saveSystem.DebugShowAvailableItems();
saveSystem.DebugShowSaveData();

// Hiển thị world save data
worldStateManager.DebugShowWorldData();

// Hiển thị registered objects (đang được lưu)
worldStateManager.DebugShowRegisteredObjects();

// Hiển thị available prefabs (đã được cấu hình)
worldStateManager.DebugShowAvailablePrefabs();

// Kiểm tra save exists
bool hasSave = saveSystem.SaveExists();
bool hasWorldSave = worldStateManager.WorldSaveExists();
```

### Keyboard Shortcuts (WorldStateExample)
- **W** = Lưu world state
- **E** = Tải world state (spawn lại objects)
- **X** = Debug: Hiển thị world save data
- **V** = Debug: Hiển thị registered objects
- **B** = Debug: Hiển thị available prefabs
- **Z** = Xóa world save

## 📁 File Locations

- **Windows**: `%appdata%\Local\DefaultCompany\Farm\`
- **Android**: `/sdcard/Android/data/com.company.game/files/`

Hoặc dùng:
```csharp
SaveSystem.GetSavePath();
WorldStateManager.GetWorldSavePath();
```

## ⚠️ Lưu Ý Quan Trọng

1. **Extend SaveableObject** thay vì MonoBehaviour
   - SaveableObject.Awake() tự động gọi RegisterObject()
   - SaveableObject.OnDestroy() tự động gọi UnregisterObject()
   - Không cần gọi RegisterObject() thủ công

2. **ObjectType tự động detect** từ `SaveableObject.GetType().Name`
   - Soild.cs → objectType = "Soild"
   - Chest.cs → objectType = "Chest"
   - Không cần assign thủ công

3. **Danh sách Prefab**: WorldStateManager `saveablePrefabs[]`
   - Chỉ cần assign prefab
   - ObjectType sẽ tự động detect khi initialize

4. **ID duy nhất**: `GetObjectID()` phải trả về ID khác nhau cho mỗi object
   - Ví dụ: `Soild_SoilName_PositionHash`

5. **Thứ tự load**: World state phải load trước inventory
   - Trong SaveLoadManager, LoadWorldState() gọi trong Start()
   - LoadInventory() gọi sau 0.5s delay

6. **GetComponent SaveableObject**: Prefab PHẢI extend SaveableObject
   - WorldStateManager sẽ gọi `GetComponent<SaveableObject>()` khi load

7. **Dictionary registeredObjects**: Tự động được populate khi objects spawn
   - Không cần đăng ký thủ công (Awake() tự động)
   - Hoặc khi load (LoadFromSaveData xong → RegisterObject tự động)

8. **Parent Transform**: `worldRoot` để spawn objects
   - Nếu `null`, objects sẽ spawn ở world root

## 🎯 Use Cases

### 1. Trồng cây và lưu trạng thái
```csharp
// Khi người chơi trồng
soild.SetCrops(cornItem, 60f, growthMeshes);
worldStateManager.RegisterObject(soild.GetObjectID(), soild);

// Lúc lưu - trạng thái trồng sẽ được lưu
// Lúc load - Soild sẽ được tạo lại với cùng trạng thái
```

## 🎯 Use Cases

### 1. Thêm Loại Object Mới (ví dụ Chest)

**Bước 1: Extend SaveableObject**
```csharp
// Chest.cs - Extend SaveableObject để tự động register
public class Chest : SaveableObject
{
    [SerializeField] private MeshFilter _meshFilter;
    private ContainerBase _container;
    
    // SaveableObject.Awake() sẽ tự động gọi RegisterObject()
    
    public override SaveableObjectData GetSaveData()
    {
        var chestData = new ChestData(_container.inventoryCells.Count);
        string stateJson = JsonUtility.ToJson(chestData);
        
        // ObjectType tự động lấy từ tên class
        string objectType = this.GetType().Name; // "Chest"
        
        return new SaveableObjectData(
            GetObjectID(), 
            objectType,  // ← tự động = "Chest"
            transform.position, 
            stateJson
        );
    }

    public override void LoadFromSaveData(SaveableObjectData data)
    {
        var chestData = JsonUtility.FromJson<ChestData>(data.stateData);
        // ... restore container from chestData ...
    }

    public override string GetObjectID()
    {
        return $"Chest_{gameObject.name}_{transform.position.GetHashCode()}";
    }
}

[System.Serializable]
public class ChestData
{
    public int itemCount;
    // ... more fields ...
}
```

**Bước 2: Thêm vào WorldStateManager Inspector**
1. Mở SaveManager GameObject
2. WorldStateManager → saveablePrefabs array
3. Thêm element mới:
   - `prefab` = Chest prefab
   - ObjectType sẽ tự động = "Chest" (từ class name)

**Bước 3: Done!**
- Chest sẽ tự động được đăng ký (Awake())
- Chest sẽ tự động được lưu khi SaveWorldState()
- Chest sẽ tự động được spawn & restore khi LoadWorldState()
- **Không cần gọi RegisterObject() thủ công**

### 2. Trồng cây và lưu trạng thái (Soild)
```csharp
// Khi người chơi trồng
soild.SetCrops(cornItem, 60f, growthMeshes);

// GetComponent SaveableObject nếu chưa đăng ký
var saveable = soild.GetComponent<SaveableObject>();
worldStateManager.RegisterObject(saveable.GetObjectID(), saveable);

// Lúc lưu - SaveWorldState() sẽ:
// ├─ Gọi soild.GetSaveData()
// ├─ Lấy (_isInUse, _isMatured, _plantedCrop.name, _growthProgress)
// └─ Lưu vào world_save.json

// Lúc load - WorldStateManager sẽ:
// ├─ Tìm "Soild" prefab từ danh sách
// ├─ Spawn tại vị trí cũ
// ├─ GetComponent<SaveableObject>()
// ├─ Chạy LoadFromSaveData()
// └─ Khôi phục (_isInUse, _isMatured, _growthProgress)
```

### 3. Auto-save mỗi 5 phút
```csharp
// SaveLoadManager tự động xử lý
// Chỉ cần assign _autoSaveInterval = 300f (5 phút)

// SaveLoadManager.SaveAll():
// ├─ SaveInventory() → inventory_save.json
// └─ SaveWorldState() → world_save.json
```

### 4. Lưu & Tải Thủ Công
```csharp
// Lưu tất cả
saveLoadManager.SaveAll();           // Lưu cả inventory + world

// Tải tất cả
saveLoadManager.LoadInventory();
saveLoadManager.LoadWorldState();

// Xóa tất cả
saveLoadManager.DeleteAllSaves();
```
