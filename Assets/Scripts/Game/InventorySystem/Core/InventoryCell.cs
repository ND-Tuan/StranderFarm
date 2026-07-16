using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryCell : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
{
    [SerializeField] private Image _icon;
    [SerializeField] private Image _background;
    [SerializeField] private TextMeshProUGUI _itemsCountText;

    public Image Icon => _icon;

    public InventoryItem Item => _item;
    public int ItemsCount
    {
        get => _itemsCount;
        set
        {
            _itemsCount = value;
        }
    }

    private int _itemsCount;
    private InventoryItem _item;
    private ContainerBase _container;

    public void Init(ContainerBase container, Color? backgroundColor = null)
    {
        _container = container;
        if (backgroundColor.HasValue && _background != null)
        {
            _background.color = backgroundColor.Value;
        }
        UpdateCellUI();
    }

    public void SetInventoryItem(InventoryItem item)
    {
        _item = item;
    }

    public void UpdateCellUI()
    {
        DisplayItem(true);

        if (_item != null)
        {
            _icon.color = Color.white;
            _icon.sprite = _item.icon;

             //Debug.Log(_item.name + ": " + _itemsCount);
        }
        else
        {
            _itemsCount = 0;
            _icon.color = Color.clear;
            _icon.sprite = null;
        }

        _itemsCountText.text = _itemsCount > 1 ? _itemsCount.ToString() : string.Empty;

        if (_container != null && _container.IsInitialized)
            _container.NotifyCellsUpdate(this);
    }

    public void DisplayItem(bool display)
    {
        _icon.GameObject().SetActive(display);
        _itemsCountText.GameObject().SetActive(display);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if(_container == null) return;
        _container.onBeginDrag?.Invoke(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if(_container == null) return;
        _container.onDrag?.Invoke(this, eventData);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if(_container == null) return;
        _container.onDrop?.Invoke(this, eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if(_container == null) return;
        _container.onEndDrag?.Invoke(this, eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if(_container == null) return;
        _container.onClick?.Invoke(this, eventData);
    }

    internal void MigrateCell(StorageItem item)
    {
        _itemsCount = item.itemsCount;
        SetInventoryItem(item.item);
    }

    public virtual bool CanBeDropped(InventoryCell cell)
    {
        if (cell?.Item == null) return true;
        
        // Check if target container allows the item type
        if (_container != null && !_container.CanAddItemType(cell.Item))
        {
            return false;
        }
        
        return true;
    }
}
