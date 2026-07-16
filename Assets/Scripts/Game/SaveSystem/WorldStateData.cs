using System.Collections.Generic;
using UnityEngine;

// Dữ liệu của một object có thể lưu được
[System.Serializable]
public class SaveableObjectData
{
    public string objectID;
    public string objectType;
    public string InvetoryItemName; // Nếu object này là item trong inventory, lưu tên item để dễ dàng khôi phục
    public float posX;
    public float posY;
    public float posZ;
    public float rotX;
    public float rotY;
    public float rotZ;
    public float rotW;
    public string stateData; // JSON string chứa dữ liệu trạng thái cụ thể
    public float timeCreated;

    public SaveableObjectData(string id, string type, string inventoryItemName, Vector3 position, string state)
        : this(id, type, inventoryItemName, position, Quaternion.identity, state)
    {
    }

    public SaveableObjectData(string id, string type, string inventoryItemName, Vector3 position, Quaternion rotation, string state)
    {
        objectID = id;
        objectType = type;
        InvetoryItemName = inventoryItemName;
        posX = position.x;
        posY = position.y;
        posZ = position.z;
        rotX = rotation.x;
        rotY = rotation.y;
        rotZ = rotation.z;
        rotW = rotation.w;
        stateData = state;
        timeCreated = Time.time;
    }

    public Vector3 GetPosition() => new Vector3(posX, posY, posZ);

    public Quaternion GetRotation()
    {
        bool hasSavedRotation = Mathf.Abs(rotX) > Mathf.Epsilon
                                || Mathf.Abs(rotY) > Mathf.Epsilon
                                || Mathf.Abs(rotZ) > Mathf.Epsilon
                                || Mathf.Abs(rotW) > Mathf.Epsilon;

        return hasSavedRotation ? new Quaternion(rotX, rotY, rotZ, rotW) : Quaternion.identity;
    }
}

// Dữ liệu riêng cho Soild
[System.Serializable]
public class SoildData
{
    public bool isInUse;
    public bool isMatured;
    public float timeLeftToGrow;
    public float wetTimeRemaining;
    public float wettingTimeRemaining;
    public float irrigationBonusPercent;

    public SoildData(bool inUse, bool matured, float timeLeft, float wetRemaining = 0f,
        float wettingRemaining = 0f, float irrigationBonus = 0f)
    {
        isInUse = inUse;
        isMatured = matured;
        timeLeftToGrow = timeLeft;
        wetTimeRemaining = wetRemaining;
        wettingTimeRemaining = wettingRemaining;
        irrigationBonusPercent = irrigationBonus;
    }
}

[System.Serializable]
public class SerializedStorageItem
{
    public string itemName;
    public int itemsCount;

    public SerializedStorageItem() { }
    
    public SerializedStorageItem(StorageItem item)
    {
        itemName = item.item != null ? item.item.itemName : "";
        itemsCount = item.itemsCount;
    }
}

[System.Serializable]
public class ChestData
{
    public SerializedStorageItem[] storageItems;

    public ChestData() { }

    public ChestData(List<StorageItem> items)
    {
        storageItems = new SerializedStorageItem[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            storageItems[i] = new SerializedStorageItem(items[i]);
        }
    }
}

[System.Serializable]
public class NoteData
{
    public SerializedStorageItem[] storageItems;
    public int[] linkModes;
    public string droneOutputObjectID;

    public NoteData() { }

    public NoteData(List<StorageItem> items, List<Note.NoteMode> modes, string outputObjectID = null)
    {
        storageItems = new SerializedStorageItem[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            storageItems[i] = new SerializedStorageItem(items[i]);
        }

        linkModes = new int[Note.LinkCount];
        for (int i = 0; i < Note.LinkCount; i++)
        {
            linkModes[i] = i < modes.Count ? (int)modes[i] : (int)Note.NoteMode.Off;
        }
        droneOutputObjectID = outputObjectID;
    }
}

[System.Serializable]
public class WorldSaveData
{
    public List<SaveableObjectData> saveableObjects = new List<SaveableObjectData>();
    public bool hasSavedWorldTime;
    public int currentDay;
    public float currentHour;
    public long saveTimestamp;
    public string gameVersion = "1.0";

    public WorldSaveData()
    {
        saveTimestamp = System.DateTime.Now.Ticks;
    }
}
