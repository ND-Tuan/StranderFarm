using UnityEngine;

// Lớp cha cho tất cả objects có thể lưu/tải; Tự động đăng ký với WorldStateManager khi spawn
public abstract class SaveableObject : MonoBehaviour
{
    [SerializeField] protected string objectID;
    [SerializeField] private InventoryItem inventoryItem;
    protected WorldStateManager worldStateManager;
    protected bool isPreviewObject = false; // Dùng để phân biệt object thật và preview (nếu cần)

    public bool IsPreviewObject => isPreviewObject;
    public InventoryItem InventoryItem => inventoryItem;
    public virtual bool CanBeDemolished => inventoryItem != null;

    public virtual bool TryGetDemolitionDrop(out InventoryItem item, out int amount)
    {
        item = inventoryItem;
        amount = item != null ? 1 : 0;
        return item != null;
    }

    public virtual void PrepareForDemolition() { }

    protected virtual void OnEnable()
    {
        

        // Tìm WorldStateManager trong scene
        if (worldStateManager == null)
        {
            worldStateManager = FindObjectOfType<WorldStateManager>();
        }

        // Tự động đăng ký
        Invoke(nameof(Register), 0.5f); // Đảm bảo đăng ký sau khi mọi thứ đã init (đặc biệt với pooling objects)
    }


    protected virtual void OnDestroy()
    {
        // Hủy đăng ký khi destroy
        if (worldStateManager != null)
        {
            worldStateManager.UnregisterObject(GetObjectID());
            Debug.Log($"[SaveableObject] Auto-unregistered: {GetObjectID()}");
        }
    }

    private void Register()
    {
        if(isPreviewObject) return; // Không đăng ký nếu là preview object

        if (worldStateManager != null)
        {
            worldStateManager.RegisterObject(GetObjectID(), this);
            Debug.Log($"[SaveableObject] Registered: {GetObjectID()}");
        }
        else
        {
            Debug.LogWarning($"[SaveableObject] WorldStateManager not found for: {gameObject.name}");
        }
    }

    // Lấy AssetGUID của prefab sinh object này
    protected string GetObjectType()
    {
        return this.gameObject.name.Split('(')[0].Trim();;  // Fallback to class name nếu không có GUID
    }


    // Lấy dữ liệu để lưu
    public virtual SaveableObjectData GetSaveData()
    {
         var objData = new SaveableObjectData(
            GetObjectID(),
            GetObjectType(),
            null,
            transform.position,
            transform.rotation,
            null
        );

        return objData;
    }

    // Tải dữ liệu đã lưu
    public virtual void LoadFromSaveData(SaveableObjectData data, InventoryItem inventoryItem)
    {
        objectID = data.objectID;
    }

    // Lấy ID duy nhất của object
    public string GetObjectID()
    {
        // Nếu chưa có ID, tạo mới (cho pooling objects)
        if (string.IsNullOrEmpty(objectID))
        {
            objectID = System.Guid.NewGuid().ToString();
        }
        return objectID;
    }

    public virtual void SetPreviewMode(bool isPreview)
    {
        isPreviewObject = isPreview;
    }

    public void UnregisterFromWorldState()
    {
        if (worldStateManager != null)
        {
            worldStateManager.UnregisterObject(GetObjectID());
        }
    }

    public void ResetObjectID()
    {
        objectID = null;
    }
}
