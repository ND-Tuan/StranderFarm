using System.Collections.Generic;
using UnityEngine;

public class DropNPickupHandler : MonoBehaviour
{
    [SerializeField] private GameObject _dropItemPrefab;
    [SerializeField] private Collider[] _dropItemColliders = new Collider[10];
    private int _dropItemCollidersCount;
    [SerializeField] private LayerMask _dropLayerMask;
    [SerializeField] private LayerMask _groundLayerMask;
    [SerializeField] private float _pickupDistance = 2f;
    [SerializeField, Min(0f)] private float _dropGroundOffset = 0.35f;
    [SerializeField, Min(0.1f)] private float _groundRaycastHeight = 4f;
    [SerializeField, Min(0.1f)] private float _groundRaycastDistance = 20f;

    private HashSet<DropItem> _itemsInRadius = new HashSet<DropItem>();
    private HashSet<DropItem> _itemsInRadiusLastFrame = new HashSet<DropItem>();


    void Awake()
    {
        if (_dropLayerMask.value == 0 && _dropItemPrefab != null)
        {
            _dropLayerMask = 1 << _dropItemPrefab.layer;
            Debug.LogWarning(
                $"{name} had no drop layer mask configured. Using {_dropItemPrefab.layer} from {_dropItemPrefab.name}.",
                this
            );
        }

        if (_groundLayerMask.value == 0)
        {
            int terrainLayer = LayerMask.NameToLayer("Terrian");
            if (terrainLayer >= 0)
            {
                _groundLayerMask = 1 << terrainLayer;
            }
        }

        ObserverPattern.Observer.AddListener(EvenID.DropFromInventory, OnDropFromInventory);
        ObserverPattern.Observer.AddListener(EvenID.DropIteam, DropIteam);
    }

    void Update()
    {
        _dropItemCollidersCount = Physics.OverlapSphereNonAlloc(transform.position, _pickupDistance, _dropItemColliders, _dropLayerMask);

        // Track items currently in radius
        _itemsInRadiusLastFrame.Clear();
        _itemsInRadiusLastFrame.UnionWith(_itemsInRadius);
        _itemsInRadius.Clear();

        for (int i = 0; i < _dropItemCollidersCount; i++)
        {
            var dropItem = _dropItemColliders[i].GetComponent<DropItem>();
            if (dropItem != null)
            {
                _itemsInRadius.Add(dropItem);
            }
        }

        // Items that left the radius can now be picked up if they return
        foreach (var item in _itemsInRadiusLastFrame)
        {
            if (!_itemsInRadius.Contains(item) && item != null)
            {
                item.AllowPickup();
            }
        }

        if (_dropItemCollidersCount > 0)
        {
            PickupItems();
        }
    }

    private void PickupItems()
    {
        for (int i = 0; i < _dropItemCollidersCount; i++)
        {
            var dropItem = _dropItemColliders[i].GetComponent<DropItem>();
            if (dropItem != null)
            {
                InventoryItem item = dropItem.PickUp();

                if (item == null) continue;

                ObserverPattern.Observer.PostEvent(EvenID.AddToInventory, new object[] { item, dropItem.itemCount });
                _itemsInRadius.Remove(dropItem);
                dropItem.gameObject.SetActive(false);
            }

            _dropItemColliders[i] = null;
        }
    }

    public void OnDropFromInventory(object[] data)
    {
        InventoryCell inventoryCell = data[0] as InventoryCell;
        int count = (int)data[1];

        if (inventoryCell == null) return;
        Debug.Log("Dropped item from cell: " + inventoryCell.gameObject.name);
        InventoryItem inventoryItem = inventoryCell.Item;
        

        DropIteam(new object[] { inventoryItem, count });
    }

    private void DropIteam (object[] data)
    {
        InventoryItem item = data[0] as InventoryItem;
        int count = (int)data[1];
        Vector3 dropPosition = transform.position + Vector3.up * 1f;
        bool protectPickup = true;
        bool addImpulse = true;

        if (data.Length > 2 && data[2] is Vector3 position)
        {
            dropPosition = position;
        }

        if (data.Length > 3 && data[3] is bool pickupProtection)
        {
            protectPickup = pickupProtection;
        }

        if (data.Length > 4 && data[4] is bool shouldAddImpulse)
        {
            addImpulse = shouldAddImpulse;
        }

        GameObject Item = PoolManager.Instance.Get(_dropItemPrefab);
        if (Item != null)
        {
            dropPosition = GetGroundedDropPosition(dropPosition);
            Item.transform.position = dropPosition;

            DropItem dropItemComponent = Item.GetComponent<DropItem>();
            if (dropItemComponent != null)
            {
                dropItemComponent.SetItem(item, count, protectPickup);
            }

            Item.SetActive(true);
            Item.transform.SetParent(null);

            Rigidbody rigidbody = Item.GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                rigidbody.linearVelocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;

                if (addImpulse)
                {
                    Camera gameplayCamera = GameManager.Instance != null ? GameManager.Instance.MainCamera : null;
                    Vector3 dropDirection = gameplayCamera != null ? gameplayCamera.transform.forward : transform.forward;
                    rigidbody.AddForce(dropDirection * 5f, ForceMode.Impulse);
                }
            }
        } 
    }

    private Vector3 GetGroundedDropPosition(Vector3 position)
    {
        Vector3 rayOrigin = position + Vector3.up * _groundRaycastHeight;
        float rayDistance = _groundRaycastHeight + _groundRaycastDistance;

        if (_groundLayerMask.value != 0
            && Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance, _groundLayerMask, QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * _dropGroundOffset;
        }

        return position;
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _pickupDistance);
    }
}
