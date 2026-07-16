# Hệ Thống Lưu Trữ Inventory + World State (Nâng Cao)

## 📋 Tổng Quan

Hệ thống lưu trữ hoàn chỉnh cho inventory và world state:
- ✅ **Inventory** - Lưu vào `inventory_save.json`
- ✅ **World State** - Lưu vào `world_save.json` (riêng biệt)
- ✅ **Saveable Objects** - Tự động spawn & restore từ dữ liệu
- ✅ **Dynamic Prefab Loading** - Danh sách prefab tập trung
- ✅ **SaveableObject Base Class** - Dễ dàng mở rộng cho objects mới
- ✅ **Auto-Save** - Tự động lưu mỗi 5 phút

## 🏗️ Kiến Trúc

### Hai Loại Dữ Liệu:

1. **Inventory Save** (`inventory_save.json`)
   - Lưu items trong containers
   - Định dạng: List<Container> → List<Items>

2. **World State** (`world_save.json`)
   - Lưu objects trong thế giới (Soild, Chest, etc.)
   - Định dạng: List<SaveableObject> → vị trí + trạng thái

## 🚀 Quick Start

### Setup:
1. **Tạo GameObject "SaveManager"** với 3 components:
   - SaveSystem
   - WorldStateManager
   - SaveLoadManager

2. **Assign SaveableObjectPrefabs** trong WorldStateManager:
   - Chỉ cần assign prefab, objectType tự động detect
   - **Không cần ghi objectType thủ công**
   - Ví dụ: Assign Soild_Prefab → objectType tự động = "Soild"

3. **Đảm bảo prefabs extend SaveableObject**

4. **Game tự động:**
   - Objects tự động register khi Awake()
   - Load world → Spawn objects từ save
   - ObjectType tự động match từ SaveableObject.GetType().Name
   - Load inventory → Restore items
   - Auto-save mỗi 5 phút

### Thêm Object Type Mới:
```csharp
// 1. Extend SaveableObject (thay vì MonoBehaviour)
public class Chest : SaveableObject 
{
    public override SaveableObjectData GetSaveData()
    {
        string objectType = this.GetType().Name; // "Chest" ← auto
        // ...
        return new SaveableObjectData(GetObjectID(), objectType, transform.position, stateJson);
    }
    public override void LoadFromSaveData(SaveableObjectData data) { ... }
    public override string GetObjectID() { ... }
}

// 2. Assign Chest_Prefab vào saveablePrefabs
// (objectType tự động = "Chest", RegisterObject() tự động gọi)

// 3. Done! Tự động được lưu & load
```

## 📁 Files

| File | Mục Đích |
|------|----------|
| [SaveableObject.cs](SaveableObject.cs) | Base class cho saveable objects (auto-register) |
| [SaveSystem.cs](SaveSystem.cs) | Lưu/tải inventory |
| [WorldStateManager.cs](WorldStateManager.cs) | Lưu/tải world objects |
| [SaveLoadManager.cs](SaveLoadManager.cs) | Điều phối cả 2 systems |
| [SaveableObject.cs](SaveableObject.cs) | Base class cho saveable objects (auto-register) |
| [WorldStateData.cs](WorldStateData.cs) | Data classes |
| [WorldStateExample.cs](WorldStateExample.cs) | Ví dụ sử dụng |
| [SAVE_SYSTEM_GUIDE.md](SAVE_SYSTEM_GUIDE.md) | Hướng dẫn chi tiết |

## 💻 Cách Dùng

### Debug Objects:
```csharp
// Keyboard
W = Save world | E = Load world | X = Debug data
V = Show registered | B = Show prefabs | Z = Delete save

// Code
worldStateManager.DebugShowWorldData();
worldStateManager.DebugShowRegisteredObjects();
worldStateManager.DebugShowAvailablePrefabs();
```

### Tạo Object Mới:
```csharp
var newSoil = Instantiate(soildPrefab, pos, Quaternion.identity);
var saveable = newSoil.GetComponent<SaveableObject>();
worldStateManager.RegisterObject(saveable.GetObjectID(), saveable);
```

## 🎯 Workflow

```
Game Start
├─ WorldStateManager.LoadWorldState()
│  ├─ Đọc world_save.json
│  ├─ Với mỗi SaveableObjectData:
│  │  ├─ Tìm prefab từ danh sách
│  │  ├─ Spawn tại vị trí cũ
│  │  ├─ GetComponent<SaveableObject>()
│  │  ├─ LoadFromSaveData()
│  │  └─ RegisterObject() (tự động)
│  └─ ✓ World restored
│
├─ SaveLoadManager.LoadInventory() (0.5s sau)
│  ├─ Đọc inventory_save.json
│  ├─ Restore items vào cells
│  └─ ✓ Inventory restored
│
└─ Every 5 minutes
   ├─ SaveWorldState() → world_save.json
   └─ SaveInventory() → inventory_save.json
```

## ⚠️ Lưu Ý

1. Tất cả saveable objects phải **extend SaveableObject**
2. ObjectType được **tự động detect** từ `SaveableObject.GetType().Name`
   - **Không cần ghi thủ công**
3. `GetObjectID()` phải return **unique ID** cho mỗi instance
4. RegisterObject() được gọi **tự động** trong SaveableObject.Awake()
5. World state tự động load lúc game start
6. Inventory load sau 0.5s delay để đảm bảo init

## 📖 Chi Tiết

Xem [SAVE_SYSTEM_GUIDE.md](SAVE_SYSTEM_GUIDE.md) để hiểu rõ hơn.

## 🔧 Các Class Chính

### 1. **InventoryData.cs** - Data Classes

```csharp
// Lưu trữ một item trong inventory
public class InventoryItemData
{
    public string itemName;
    public int itemsCount;
}

// Lưu trữ một container (inventory)
public class ContainerData
{
    public string containerName;
    public List<InventoryItemData> items;
}

// Dữ liệu toàn bộ save
public class InventorySaveData
{
    public List<ContainerData> containers;
}
```

### 2. **SaveSystem.cs** - Hệ Thống Lưu Trữ Chính

**Phương thức chính:**

| Phương thức | Mô tả |
|------------|-------|
| `SaveInventory()` | Lưu một inventory vào file JSON |
| `LoadInventory()` | Tải inventory từ file JSON |
| `LoadInventoryByName()` | Tải inventory theo tên container |
| `SaveMultipleContainers()` | Lưu nhiều containers cùng lúc |
| `DeleteSave()` | Xóa file save |
| `SaveExists()` | Kiểm tra xem có save tồn tại |
| `GetSavePath()` | Lấy đường dẫn file save |

### 3. **SaveLoadManager.cs** - Quản Lý Tự Động

Tự động lưu inventory:
- Khi game khởi động → Tải inventory từ save
- Mỗi 5 phút → Lưu inventory tự động
- Khi game đóng → Lưu inventory lần cuối

## 💻 Cách Sử Dụng

### Setup trong Unity:

1. **Tạo SaveSystem trong Scene:**
   - Tạo GameObject mới (ví dụ: "SaveManager")
   - Attach `SaveSystem` script
   - Assign danh sách tất cả InventoryItems vào field `allInventoryItems`

2. **Sử dụng SaveLoadManager (tự động):**
   - Attach `SaveLoadManager` script vào cùng GameObject
   - Assign `SaveSystem` reference
   - Assign `InventoryContainer` reference (InventoryController)
   - Tùy chỉnh `_containerName` và `_autoSaveInterval` nếu cần

3. **Hoặc sử dụng SaveSystem trực tiếp:**

```csharp
// Lưu inventory
saveSystem.SaveInventory(inventoryController, "PlayerInventory");

// Tải inventory
saveSystem.LoadInventory(inventoryController);

// Tải inventory cụ thể theo tên
saveSystem.LoadInventoryByName(inventoryController, "PlayerInventory");

// Lưu nhiều containers
var containers = new List<ContainerBase> { chest1, chest2, playerInventory };
var names = new List<string> { "Chest1", "Chest2", "PlayerInventory" };
saveSystem.SaveMultipleContainers(containers, names);
```

### Dùng keyboard shortcuts (trong SaveSystemExample):

- **S** = Lưu inventory
- **L** = Tải inventory
- **D** = Xóa save
- **C** = Kiểm tra save tồn tại

## 📄 Định Dạng File JSON

Ví dụ file `inventory_save.json`:

```json
{
  "containers": [
    {
      "containerName": "PlayerInventory",
      "items": [
        {
          "itemName": "Item",
          "itemsCount": 5
        },
        {
          "itemName": "Food Item",
          "itemsCount": 3
        }
      ]
    }
  ]
}
```

## 📝 Lưu Ý Quan Trọng

1. **File lưu ở đâu?**
   - Windows: `%appdata%\Unity\[Company Name]\[Project Name]\inventory_save.json`
   - Android: `/sdcard/Android/data/[package]/files/inventory_save.json`
   - Hoặc dùng `SaveSystem.GetSavePath()` để lấy đường dẫn chính xác

2. **Items phải được assign trong Inspector:**
   - Tất cả InventoryItems cần được assign vào `allInventoryItems` array trong SaveSystem
   - Tên item trong JSON phải khớp với tên ScriptableObject

3. **Clear inventory trước load:**
   - Hệ thống tự động clear inventory trước khi tải
   - Nếu có quá nhiều items trong save, chỉ tải số items bằng số cells hiện có

4. **Error Handling:**
   - Nếu item không tìm thấy → Log warning, bỏ qua item đó
   - Nếu save file không tồn tại → Log warning, không load

## 🎯 Use Cases

### 1. Lưu Inventory Chính
```csharp
saveSystem.SaveInventory(InventoryController.Instance, "PlayerInventory");
```

### 2. Lưu Tất Cả Chests
```csharp
var chests = new List<ContainerBase> { chest1, chest2, chest3 };
var names = new List<string> { "Chest1", "Chest2", "Chest3" };
saveSystem.SaveMultipleContainers(chests, names);
```

### 3. Tải Inventory Cụ Thể
```csharp
saveSystem.LoadInventoryByName(InventoryController.Instance, "PlayerInventory");
```

### 4. Auto-Save mỗi 5 phút
```csharp
// Dùng SaveLoadManager - tự động xử lý
```

## 🐛 Troubleshooting

| Problem | Solution |
|---------|----------|
| Items không load | Kiểm tra tên items trong JSON khớp với tên ScriptableObject |
| Save file không được tạo | Kiểm tra Application.persistentDataPath có quyền ghi |
| Inventory bị trống sau load | Kiểm tra `allInventoryItems` array có được assign đúng |
| Auto-save không hoạt động | Kiểm tra SaveLoadManager có được attach trên GameObject |

## 📚 Tham Khảo Thêm

- `SaveSystemExample.cs` - Các ví dụ sử dụng đơn giản
- `SaveLoadManager.cs` - Xem cách triển khai auto-save
