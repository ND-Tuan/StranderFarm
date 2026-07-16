
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryItemInfo : MonoBehaviour
{
    public static InventoryItemInfo Instance { get; private set; }

    [SerializeField] private CellsCallbacksController _callbacksController;
    [SerializeField] private RectTransform _infoPanel;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _itemDescription;
    [SerializeField] private Image _icon;

    private InventoryCell _currentCell;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        _infoPanel.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (_callbacksController == null)
        {
            return;
        }

        _callbacksController.onClick += OnClick;
        _callbacksController.onBeginDrag += OnBeginDrag;
    }

    private void OnDisable()
    {
        if (_callbacksController == null)
        {
            return;
        }

        _callbacksController.onClick -= OnClick;
        _callbacksController.onBeginDrag -= OnBeginDrag;
    }

    private void OnClick(InventoryCell cell, PointerEventData eventData)
    {
        Logic(cell);

        if (cell?.Item != null)
        {
           //ShowCommands(cell);
        }
    }

    private void OnBeginDrag(InventoryCell cell, PointerEventData eventData)
    {
        Logic(null);
    }

    public void ShowItem(InventoryItem item)
    {
        _currentCell = null;

        if (item != null)
        {
            _infoPanel.gameObject.SetActive(true);
            _icon.sprite = item.icon;
            _itemName.text = item.itemName;
            _itemDescription.text = item.itemDescription;
        }
        else
        {
            _infoPanel.gameObject.SetActive(false);
        }
    }

    private void Logic(InventoryCell cell)
    {
        _currentCell = cell;

        if (cell != null && cell.Item != null)
        {
            _infoPanel.gameObject.SetActive(true);
            _icon.sprite = cell.Item.icon;
            _itemName.text = cell.Item.itemName;
            _itemDescription.text = cell.Item.itemDescription;
        }
        else
        {
            _infoPanel.gameObject.SetActive(false);
        }
    }
}
