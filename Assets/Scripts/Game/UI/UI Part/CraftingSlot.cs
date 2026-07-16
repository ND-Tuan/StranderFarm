using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class CraftingSlot : MonoBehaviour, IPointerClickHandler
{
    public Image slotBackground;
    public Image icon;
    public TextMeshProUGUI quantityText;

    private InventoryItem _item;

    public void SetItem(Sprite itemIcon, int available, int needed)
    {
        SetItem(null, itemIcon, available, needed);
    }

    public void SetItem(InventoryItem item, Sprite itemIcon, int available, int needed)
    {
        _item = item;

        if (icon != null)
            icon.sprite = itemIcon;
        
        
        if (quantityText != null)
        {
            quantityText.text = $"[ {available}/{needed} ]";
            quantityText.color = available >= needed ? UIController.Instance.greenColor : UIController.Instance.redColor;
        }

        gameObject.SetActive(true);
    }

    public void SetResult(Sprite itemIcon,  int quantity)
    {
        SetResult(null, itemIcon, quantity);
    }

    public void SetResult(InventoryItem item, Sprite itemIcon,  int quantity)
    {
        _item = item;

        if (icon != null)
            icon.sprite = itemIcon;
        
        if (quantityText != null)
            quantityText.text = $"x{quantity}";

        gameObject.SetActive(true);
    }

    public void SetInfoItem(InventoryItem item)
    {
        _item = item;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_item == null || InventoryItemInfo.Instance == null)
        {
            return;
        }

        InventoryItemInfo.Instance.ShowItem(_item);
    }

    public void Clear()
    {
        _item = null;

        if (icon != null)
            icon.sprite = null;
        if (quantityText != null)
            quantityText.text = "";
        gameObject.SetActive(false);
    }
}
