using System.Collections.Generic;

[System.Serializable]
public class InventoryItemData
{
    public string itemName;
    public int itemsCount;

    public InventoryItemData(string name, int count)
    {
        itemName = name;
        itemsCount = count;
    }
}

[System.Serializable]
public class ContainerData
{
    public string containerName;
    public List<InventoryItemData> items = new List<InventoryItemData>();

    public ContainerData(string name)
    {
        containerName = name;
    }
}

[System.Serializable]
public class InventorySaveData
{
    public List<ContainerData> containers = new List<ContainerData>();
}
