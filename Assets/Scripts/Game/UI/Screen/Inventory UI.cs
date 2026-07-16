using UnityEngine;
using UnityEngine.Events;

public class InventoryUI : BasePanelController
{
    private bool _opened = false;
    
    public UnityEvent<bool> onOpen;

    public override void Show(object[] data = null)
    {
        if (_opened) return;
        
        _opened = true;
        onOpen?.Invoke(_opened);
        base.Show(data);
    }

    public override void Hide()
    {
        if (!_opened) return;
        
        _opened = false;
        onOpen?.Invoke(_opened);
        base.Hide();
    }

    public bool IsOpen => _opened;
}
