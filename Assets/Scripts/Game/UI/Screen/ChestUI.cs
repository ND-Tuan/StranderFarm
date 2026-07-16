using UnityEngine;

public class ChestUI :  BasePanelController
{
    [SerializeField] private StorageController _storageController;
    private ChestOpener _chestOpener;

    public override void Show(object[] data = null)
    {
        base.Show(data);

        if (data == null || data.Length == 0)
        {
            return;
        }

        _chestOpener = data[0] as ChestOpener;
        if (_chestOpener != null && _chestOpener.Chest != null)
        {
            _chestOpener.Chest.ProceedStorage(_storageController);
        }
    }

    public override void Hide()
    {
        if (_storageController != null && _storageController.CurrentChest != null)
        {
            _storageController.CloseStorage();
        }

        if (_chestOpener != null)
        {
            _chestOpener.CloseLid();
            _chestOpener = null;
        }

        base.Hide();
    }
    
}
