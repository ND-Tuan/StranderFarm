using UnityEngine;

public class DropItem : MonoBehaviour
{
    [SerializeField] private InventoryItem _inventoryItem;
    [SerializeField] private GameObject _model;
    [SerializeField] private GameObject _dropBeam;

    public int itemCount {get; private set;}

    public bool _dropFromPlayer;
    [SerializeField, Min(0f)] private float _playerDropPickupDelay = 1.5f;
    private bool _canBePickedUp;
    private float _pickupAllowedTime;

    [SerializeField] private Rigidbody _rb;


    private Vector3 _modelStartLocalPos;
    private float _bobTimer;

    [SerializeField] private float _bobSpeed = 2f;
    [SerializeField] private float _bobHeight = 0.15f;
    [SerializeField] private float _rotationSpeed = 90f;

    void OnEnable()
    {
        // Reset khi lấy từ pool
        _bobTimer = 0f;

        // Lưu lại localPosition chuẩn
        _modelStartLocalPos = _model.transform.localPosition;
    }

    void Update()
    {
        if (_rb.linearVelocity.sqrMagnitude > 0.1f) return;

        // Bobbing (local space → không phụ thuộc world movement)
        _bobTimer += Time.deltaTime * _bobSpeed;
        float yOffset = Mathf.Sin(_bobTimer) * _bobHeight;

        Vector3 offset = new Vector3(0, yOffset, 0);

        _model.transform.localPosition = _modelStartLocalPos + offset;
        if (_dropBeam != null)
            _dropBeam.transform.localPosition = _modelStartLocalPos + offset;

        // Rotate model (không xoay root để tránh ảnh hưởng physics)
        _model.transform.Rotate(Vector3.up, _rotationSpeed * Time.deltaTime, Space.Self);
    }

    public void SetItem(InventoryItem item, int count, bool fromPlayer = false)
    {
        if (item == null) return;
        ResetItem();
        _inventoryItem = item;
        itemCount = count;
        _dropFromPlayer = fromPlayer;
        _canBePickedUp = !fromPlayer;
        _pickupAllowedTime = fromPlayer ? Time.time + _playerDropPickupDelay : Time.time;
        
        _bobTimer = 0f;
    }

    public InventoryItem PickUp()
    {
        if (!_canBePickedUp && Time.time >= _pickupAllowedTime)
        {
            _canBePickedUp = true;
        }

        if (!_canBePickedUp || _inventoryItem == null || itemCount <= 0)
        {
            return null;
        }

        InventoryItem pickedItem = _inventoryItem;
        return pickedItem;
    }

    public void AllowPickup()
    {
        _canBePickedUp = true;
    }

    public void ResetPickupProtection()
    {
        _canBePickedUp = false;
    }

    private void ResetItem()
    {
        _inventoryItem = null;
        _dropFromPlayer = false;
        _canBePickedUp = false;
        _pickupAllowedTime = 0f;
    }
}
