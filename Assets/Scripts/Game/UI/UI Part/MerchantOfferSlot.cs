using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MerchantOfferSlot : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
{
    [SerializeField] private Image _offericon;
    [SerializeField] private Image _priceicon;
    [SerializeField] private TextMeshProUGUI _offerAmountText;
    [SerializeField] private TextMeshProUGUI _priceAmountText;
    [SerializeField] private Button _selectButton;


    private MerchantUI _screen;
    private Merchant.PurchaseOffer _offer;

    private void Awake()
    {
        AutoBindMissingReferences();

        if (_selectButton == null)
        {
            _selectButton = GetComponent<Button>();
        }

        if (_selectButton != null)
        {
            _selectButton.onClick.AddListener(Select);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_selectButton == null)
        {
            Select();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left
            || (_selectButton != null && !_selectButton.interactable))
        {
            return;
        }

        // Select on press so a ScrollRect cannot intermittently cancel the
        // Button click when the pointer moves slightly before release.
        Select();
    }

    public void Show(MerchantUI screen, Merchant.PurchaseOffer offer)
    {
        _screen = screen;
        _offer = offer;
        gameObject.SetActive(true);

        if (_offericon != null && _priceicon != null)
        {
            _offericon.sprite = offer.offerItem.icon;
            _priceicon.sprite = offer.priceItem.icon;
        }

        if (_offerAmountText != null && _priceAmountText != null)
        {
            _offerAmountText.text = $"{offer.amount}x {offer.offerItem.itemName}";
            _priceAmountText.text = $"{offer.priceAmount}x {offer.priceItem.itemName}";
        }

        

    }

    public void Show(Merchant.PurchaseOffer offer)
    {
        Show(null, offer);
    }

    public void Hide()
    {
        _screen = null;
        _offer = null;
        gameObject.SetActive(false);
    }

    private void Select()
    {
        _screen?.SelectOffer(_offer);
    }

    private void AutoBindMissingReferences()
    {
        if (_offericon != null
            && _priceicon != null
            && _offerAmountText != null
            && _priceAmountText != null)
        {
            return;
        }

        CraftingSlot[] slots = GetComponentsInChildren<CraftingSlot>(true);
        if (slots.Length > 0)
        {
            if (_offericon == null)
            {
                _offericon = slots[0].icon;
            }

            if (_offerAmountText == null)
            {
                _offerAmountText = slots[0].quantityText;
            }
        }

        if (slots.Length > 1)
        {
            if (_priceicon == null)
            {
                _priceicon = slots[1].icon;
            }

            if (_priceAmountText == null)
            {
                _priceAmountText = slots[1].quantityText;
            }
        }
    }
}
