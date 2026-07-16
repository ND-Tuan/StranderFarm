using System;
using System.Collections.Generic;
using UnityEngine;

public class Merchant : MonoBehaviour, IInteractable
{
    [Serializable]
    public class PurchaseOffer
    {
        public InventoryItem offerItem;
        public int amount;
        public InventoryItem priceItem;
        public int priceAmount;
    }

    [Header("Merchant")]
    [SerializeField] private string _merchantTypeName = "Merchant";

    [Header("Trade")]
    [SerializeField] private List<PurchaseOffer> _purchaseOffers = new List<PurchaseOffer>();

    public string InteractMessage => "Trade items";

    public string MerchantTypeName => string.IsNullOrWhiteSpace(_merchantTypeName)
        ? "Merchant"
        : _merchantTypeName.Trim();

    public IReadOnlyList<PurchaseOffer> PurchaseOffers => _purchaseOffers;

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;
        if (UIController.Instance != null)
        {
            UIController.Instance.DisplayMerchantScreen(this);
        }
    }

    public int GetOwnedCount(InventoryItem item)
    {
        return InventoryController.Instance != null
            ? InventoryController.Instance.GetItemCount(item)
            : 0;
    }

    public bool TryTrade(PurchaseOffer offer, int requestedAmount, out string message)
    {
        InventoryController inventory = InventoryController.Instance;
        if (inventory == null
            || offer == null
            || offer.offerItem == null
            || offer.priceItem == null
            || offer.amount <= 0
            || offer.priceAmount <= 0)
        {
            message = "Merchant is not configured.";
            return false;
        }

        int tradeCount = Mathf.Max(0, requestedAmount);
        if (tradeCount <= 0)
        {
            message = "Select an amount to trade.";
            return false;
        }

        int ownedPrice = inventory.GetItemCount(offer.priceItem);
        int requiredPrice = tradeCount * offer.priceAmount;
        if (ownedPrice < requiredPrice)
        {
            message = $"You need {requiredPrice} {offer.priceItem.itemName}.";
            return false;
        }

        int rewardAmount = tradeCount * offer.amount;
        if (inventory.GetAvailableSpaceAfterRemoving(offer.priceItem, requiredPrice, offer.offerItem) < rewardAmount)
        {
            message = $"Inventory has no room for {offer.offerItem.itemName}.";
            return false;
        }

        if (!inventory.TryRemoveItems(offer.priceItem, requiredPrice))
        {
            message = "The trade could not be completed.";
            return false;
        }

        inventory.AddItemsCount(offer.offerItem, rewardAmount, out int remaining);
        if (remaining > 0)
        {
            Debug.LogError($"Merchant failed to add {remaining} {offer.offerItem.itemName} after validating space.", this);
        }

        message = $"Traded {requiredPrice} {offer.priceItem.itemName} for {rewardAmount} {offer.offerItem.itemName}.";
        return true;
    }

    public bool TrySell(PurchaseOffer offer, int requestedAmount, out string message)
    {
        return TryTrade(offer, requestedAmount, out message);
    }
}
