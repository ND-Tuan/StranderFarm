using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MerchantUI : BasePanelController
{

    [SerializeField] private TextMeshProUGUI _merchantNameText;

    [Header("Offer List")]
    [SerializeField] private Transform _offersContainer;
    [SerializeField] private MerchantOfferSlot _offerSlotPrefab;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private List<MerchantOfferSlot> _offerSlots = new List<MerchantOfferSlot>();

    [Header("Selected Offer")]
    [SerializeField] private Image _selectedOfferIcon;
    [SerializeField] private Image _selectedPriceIcon;
    [SerializeField] private TextMeshProUGUI _selectedOfferAmountText;
    [SerializeField] private TextMeshProUGUI _selectedPriceAmountText;
    [SerializeField] private TextMeshProUGUI _selectedQuantityText;
    [SerializeField] private Button _increaseButton;
    [SerializeField] private Button _decreaseButton;
    [SerializeField] private Button _tradeButton;
   

    private readonly List<MerchantOfferSlot> _activePooledOfferSlots = new List<MerchantOfferSlot>();
    private Merchant _merchant;
    private Merchant.PurchaseOffer _selectedOffer;
    private int _selectedQuantity = 1;

    private void Awake()
    {
        if (_increaseButton != null)
        {
            _increaseButton.onClick.AddListener(IncreaseQuantity);
        }

        if (_decreaseButton != null)
        {
            _decreaseButton.onClick.AddListener(DecreaseQuantity);
        }

        if (_tradeButton != null)
        {
            _tradeButton.onClick.AddListener(TradeSelectedOffer);
        }
    }

    public override void Show(object[] data = null)
    {
        base.Show(data);

        _merchant = data != null && data.Length > 0 ? data[0] as Merchant : null;
        RefreshMerchantName();

        if (_messageText != null)
        {
            _messageText.text = string.Empty;
        }

        BuildOfferList();
        SelectFirstOffer();
        Refresh();
    }

    public override void Hide()
    {
        ClearSlots();
        _merchant = null;
        _selectedOffer = null;
        RefreshMerchantName();
        base.Hide();
    }

    public void Refresh()
    {
        if (_merchant == null)
        {
            ClearSlots();
            return;
        }

        IReadOnlyList<Merchant.PurchaseOffer> offers = _merchant.PurchaseOffers;
        List<MerchantOfferSlot> activeSlots = GetActiveOfferSlots();
        for (int i = 0; i < activeSlots.Count; i++)
        {
            MerchantOfferSlot slot = activeSlots[i];
            if (slot == null)
            {
                continue;
            }

            if (i < offers.Count && offers[i]?.offerItem != null && offers[i]?.priceItem != null)
            {
                slot.Show(this, offers[i]);
            }
            else
            {
                slot.Hide();
            }
        }

        ClampSelectedQuantity();
        RefreshSelectedOffer();
    }

    public void Sell(Merchant.PurchaseOffer offer, int amount)
    {
        Trade(offer, amount);
    }

    public void Trade(Merchant.PurchaseOffer offer, int amount)
    {
        if (_merchant == null)
        {
            return;
        }

        _merchant.TryTrade(offer, amount, out string message);
        if (_messageText != null)
        {
            _messageText.text = message;
        }

        Refresh();
    }

    public void SelectOffer(Merchant.PurchaseOffer offer)
    {
        if (offer == null)
        {
            return;
        }

        bool changedOffer = _selectedOffer != offer;
        _selectedOffer = offer;
        if (changedOffer)
        {
            _selectedQuantity = 1;
        }
        _selectedQuantity = Mathf.Clamp(_selectedQuantity, 1, Mathf.Max(1, GetMaxTradeCount(offer)));
        RefreshSelectedOffer();
    }

    private void ClearSlots()
    {
        _selectedOffer = null;
        _selectedQuantity = 1;

        foreach (MerchantOfferSlot slot in _offerSlots)
        {
            if (slot != null)
            {
                slot.Hide();
            }
        }

        ReturnActivePooledSlots();

        RefreshSelectedOffer();
    }

    private void BuildOfferList()
    {
        if (_merchant == null)
        {
            ClearSlots();
            return;
        }

        IReadOnlyList<Merchant.PurchaseOffer> offers = _merchant.PurchaseOffers;
        if (_offersContainer != null && _offerSlotPrefab != null)
        {
            BuildPooledSlots(offers);
        }
    }

    private void BuildPooledSlots(IReadOnlyList<Merchant.PurchaseOffer> offers)
    {
        ReturnActivePooledSlots();

        if (PoolManager.Instance == null)
        {
            Debug.LogError($"{name} requires a PoolManager to spawn merchant offer slots.", this);
            return;
        }

        for (int i = 0; i < offers.Count; i++)
        {
            GameObject slotObject = PoolManager.Instance.Get(_offerSlotPrefab.gameObject);
            slotObject.transform.SetParent(_offersContainer, false);
            slotObject.transform.localScale = Vector3.one;

            MerchantOfferSlot slot = slotObject.GetComponent<MerchantOfferSlot>();
            if (slot == null)
            {
                Debug.LogError($"{_offerSlotPrefab.name} requires a MerchantOfferSlot component.", _offerSlotPrefab);
                slotObject.SetActive(false);
                continue;
            }

            _activePooledOfferSlots.Add(slot);
        }
    }

    private List<MerchantOfferSlot> GetActiveOfferSlots()
    {
        return _activePooledOfferSlots.Count > 0 ? _activePooledOfferSlots : _offerSlots;
    }

    private void ReturnActivePooledSlots()
    {
        foreach (MerchantOfferSlot slot in _activePooledOfferSlots)
        {
            if (slot != null)
            {
                slot.Hide();
            }
        }

        _activePooledOfferSlots.Clear();
    }

    private void SelectFirstOffer()
    {
        _selectedOffer = null;
        _selectedQuantity = 1;

        if (_merchant != null && _merchant.PurchaseOffers.Count > 0)
        {
            foreach (Merchant.PurchaseOffer offer in _merchant.PurchaseOffers)
            {
                if (offer != null && offer.offerItem != null && offer.priceItem != null)
                {
                    _selectedOffer = offer;
                    break;
                }
            }
        }
    }

    private void IncreaseQuantity()
    {
        _selectedQuantity++;
        ClampSelectedQuantity();
        RefreshSelectedOffer();
    }

    private void DecreaseQuantity()
    {
        _selectedQuantity--;
        ClampSelectedQuantity();
        RefreshSelectedOffer();
    }

    private void SetMinQuantity()
    {
        _selectedQuantity = 1;
        ClampSelectedQuantity();
        RefreshSelectedOffer();
    }

    private void SetMaxQuantity()
    {
        _selectedQuantity = GetMaxTradeCount(_selectedOffer);
        ClampSelectedQuantity();
        RefreshSelectedOffer();
    }

    private void TradeSelectedOffer()
    {
        Trade(_selectedOffer, _selectedQuantity);
    }

    private void ClampSelectedQuantity()
    {
        if (_selectedOffer == null)
        {
            _selectedQuantity = 1;
            return;
        }

        _selectedQuantity = Mathf.Clamp(_selectedQuantity, 1, Mathf.Max(1, GetMaxTradeCount(_selectedOffer)));
    }

    private int GetMaxTradeCount(Merchant.PurchaseOffer offer)
    {
        InventoryController inventory = InventoryController.Instance;
        if (inventory == null
            || offer == null
            || offer.offerItem == null
            || offer.priceItem == null
            || offer.amount <= 0
            || offer.priceAmount <= 0)
        {
            return 0;
        }

        int affordableCount = inventory.GetItemCount(offer.priceItem) / offer.priceAmount;
        int maxBySpace = inventory.GetAvailableSpaceAfterRemoving(
            offer.priceItem,
            affordableCount * offer.priceAmount,
            offer.offerItem
        ) / offer.amount;

        return Mathf.Max(0, Mathf.Min(affordableCount, maxBySpace));
    }

    private void RefreshSelectedOffer()
    {
        bool hasOffer = _selectedOffer != null
            && _selectedOffer.offerItem != null
            && _selectedOffer.priceItem != null;


        if (_tradeButton != null)
        {
            _tradeButton.interactable = hasOffer && GetMaxTradeCount(_selectedOffer) >= _selectedQuantity;
        }

        if (_increaseButton != null)
        {
            _increaseButton.interactable = hasOffer && _selectedQuantity < GetMaxTradeCount(_selectedOffer);
        }

        if (_decreaseButton != null)
        {
            _decreaseButton.interactable = hasOffer && _selectedQuantity > 1;
        }

        if (!hasOffer)
        {
            SetSelectedText(string.Empty, string.Empty, string.Empty);
            return;
        }

        if (_selectedOfferIcon != null)
        {
            _selectedOfferIcon.sprite = _selectedOffer.offerItem.icon;
        }

        if (_selectedPriceIcon != null)
        {
            _selectedPriceIcon.sprite = _selectedOffer.priceItem.icon;
        }

        int offerAmount = _selectedOffer.amount * _selectedQuantity;
        int priceAmount = _selectedOffer.priceAmount * _selectedQuantity;
        SetSelectedText(
            offerAmount.ToString(),
            priceAmount.ToString(),
            _selectedQuantity.ToString()
        );
    }

    private void SetSelectedText(string offerAmount, string priceAmount, string quantity)
    {
        if (_selectedOfferAmountText != null)
        {
            _selectedOfferAmountText.text = offerAmount;
        }

        if (_selectedPriceAmountText != null)
        {
            _selectedPriceAmountText.text = priceAmount;
        }

        if (_selectedQuantityText != null)
        {
            _selectedQuantityText.text = quantity;
        }
    }

    private void RefreshMerchantName()
    {
        if (_merchantNameText != null)
        {
            _merchantNameText.text = _merchant != null
                ? _merchant.MerchantTypeName
                : string.Empty;
        }
    }
}
