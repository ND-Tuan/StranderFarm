using UnityEngine;
using UnityEngine.Serialization;

public class Engine : MonoBehaviour, IInteractable
{
    [FormerlySerializedAs("requiredItem")]
    [SerializeField] private InventoryItem _requiredRepairItem;
    [SerializeField, Min(1)] private int _requiredRepairItemCount = 1;

    public string InteractMessage => IsRepaired ? "Inspect engine" : "Repair engine";
    public InventoryItem RequiredRepairItem => _requiredRepairItem;
    public int RequiredRepairItemCount => Mathf.Max(1, _requiredRepairItemCount);
    public bool IsRepaired { get; private set; }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode || UIController.Instance == null)
        {
            return;
        }

        UIController.Instance.DisplayEngineRepairScreen(this);
    }

    public bool TryRepair(InventoryItem submittedItem, int submittedAmount)
    {
        if (IsRepaired
            || _requiredRepairItem == null
            || submittedItem != _requiredRepairItem
            || submittedAmount < RequiredRepairItemCount)
        {
            return false;
        }

        IsRepaired = true;
        return true;
    }
}
