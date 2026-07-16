using System.Collections.Generic;
using ObserverPattern;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//just an example of quick slots for your game
public class QuickSlotsController : MonoBehaviour
{
    [SerializeField] private Scrollbar _quickSlotSelected;
    [SerializeField] private TextMeshProUGUI _currentItemName;
    [SerializeField] private GameObject _currentItemNameGO;
    [SerializeField] private List<InventoryCell> _quickSlotCells = new List<InventoryCell>();
    public List<InventoryCell> _inventoryCells = new List<InventoryCell>();
    private int _currentSelected = 0;
    [SerializeField] private Transform _handTransform;

    private GameObject _currentItem;

    void Update()
    {
        if (Input.anyKeyDown)
        {
            for (int i = 0; i < Input.inputString.Length; i++)
            {
                if (char.IsDigit(Input.inputString[i]))
                {
                    if (int.TryParse(Input.inputString[i].ToString(), out var num))
                    {
                        num -= 1;
                        if (num >= 0 && num < _quickSlotCells.Count)
                        {
                            _currentSelected = num;
                            if (_quickSlotCells[num].Item != null)
                            {
                                // Debug.Log("Item Selected: " + _quickSlotCells[num].Item.itemName);
                            }
                            UpdateHand();
                        }
                    }
                }
            }
        }

        if(Input.mouseScrollDelta.y > 0)
        {
            _currentSelected +=1;
            if (_currentSelected >= _quickSlotCells.Count)
                _currentSelected = 0;

            UpdateHand();
        }
        else if(Input.mouseScrollDelta.y < 0)
        {
            _currentSelected -= 1;
            if (_currentSelected < 0)
                _currentSelected = _quickSlotCells.Count - 1;

            UpdateHand();
        }

        _quickSlotSelected.value = _currentSelected / (_quickSlotCells.Count - 1f);

        //drop item from quick slot
        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (_quickSlotCells[_currentSelected].Item != null)
            {
                Observer.PostEvent(EvenID.DropFromInventory, new object[] { _inventoryCells[_currentSelected], 1 });
            }
        }
        
       
    }


    public void UpdateQuickSlots(List<InventoryCell> cells)
    {
        if(cells == null || cells.Count < _quickSlotCells.Count) return;

        _inventoryCells = cells;

        for (int i = 0; i < _quickSlotCells.Count; i++)
        {
            _quickSlotCells[i].SetInventoryItem(cells[i].Item);
            _quickSlotCells[i].ItemsCount = cells[i].ItemsCount;
            _quickSlotCells[i].UpdateCellUI();
        }

        UpdateHand();
       
    }

    private void UpdateHand()
    {
        _currentItem?.SetActive(false);
        if(_quickSlotCells[_currentSelected].Item != null)
        {
            _currentItemNameGO.SetActive(true);
            _currentItemName.text = _quickSlotCells[_currentSelected].Item.itemName;

            GameObject item = PoolManager.Instance.Get(_quickSlotCells[_currentSelected].Item.itemPrefab);
            item.transform.SetParent(_handTransform);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;

            ItemObject itemObject = item.GetComponent<ItemObject>();
            if (itemObject != null)            {
                itemObject.inventoryCell = _inventoryCells[_currentSelected];
            }
            
            item.SetActive(true);
            _currentItem = item;
        }
        else
        {
            _currentItemNameGO.SetActive(false);
        }


        
    }
}
