using UnityEngine;

public class EngineRepairUI : BasePanelController
{
    [SerializeField] private InventoryCell _inventoryCell;
    [SerializeField] private EngineRepairSlotController _repairSlotController;
    [SerializeField] private GameObject _repairPanel;
    [SerializeField] private GameObject _repairedPanel;

    private Engine _engine;

    public override void Show(object[] data = null)
    {
        base.Show(data);
        _engine = data != null && data.Length > 0 ? data[0] as Engine : null;
        InitializeRepairSlot();
        RefreshRepairPanels();
    }

    public override void Hide()
    {
        _repairSlotController?.ReturnItemsToPlayer(InventoryController.Instance);
        _engine = null;
        base.Hide();
    }

    public void RepairEngine()
    {
        if (_engine == null || _engine.IsRepaired || _repairSlotController == null)
        {
            RefreshRepairPanels();
            return;
        }

        InventoryItem requiredItem = _engine.RequiredRepairItem;
        int requiredAmount = _engine.RequiredRepairItemCount;
        if (!_repairSlotController.Contains(requiredItem, requiredAmount)
            || !_engine.TryRepair(requiredItem, requiredAmount))
        {
            RefreshRepairPanels();
            return;
        }

        _repairSlotController.TryConsume(requiredItem, requiredAmount);
        RefreshRepairPanels();
    }

    private void InitializeRepairSlot()
    {
        InventoryController playerInventory = InventoryController.Instance;
        if (_inventoryCell == null)
        {
            _inventoryCell = GetComponentInChildren<InventoryCell>(true);
        }

        if (_inventoryCell == null || playerInventory == null)
        {
            return;
        }

        if (_repairSlotController == null)
        {
            _repairSlotController = GetComponent<EngineRepairSlotController>();
        }

        if (_repairSlotController == null)
        {
            _repairSlotController = gameObject.AddComponent<EngineRepairSlotController>();
        }

        _repairSlotController.Initialize(_inventoryCell, playerInventory);
    }

    private void RefreshRepairPanels()
    {
        bool repaired = _engine != null && _engine.IsRepaired;
        if (_repairPanel != null)
        {
            _repairPanel.SetActive(!repaired);
        }

        if (_repairedPanel != null)
        {
            _repairedPanel.SetActive(repaired);
        }
    }
}
