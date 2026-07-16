using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class TestInventoryItemsAdder : MonoBehaviour
{
    [SerializeField] private AddingItem[] addingItems;
    [SerializeField] private ContainerBase container;


    private Dictionary<KeyCode, InventoryItem> keyMap = new Dictionary<KeyCode, InventoryItem>();

    private void Start()
    {
        foreach (var entry in addingItems)
        {
            keyMap[entry.key] = entry.item;
           
        }
    }

    private void Update()
    {
        foreach (var key in keyMap.Keys)
        {
            if (Input.GetKeyDown(key))
            {
                var item = keyMap[key];
                container.AddItemsCount(item, 1, out var left);
                if (left > 0)
                    Debug.Log($"Not enough space! {left} items left!");
            }
        }
    }

    [System.Serializable]
    public class AddingItem
    {
        public InventoryItem item;
        public KeyCode key;
    }
}
