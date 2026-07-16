using UnityEngine;

public class ItemObject : MonoBehaviour
{
    [SerializeField] protected LayerMask interactLayerMask;
    protected Vector3 interactPos;
    public InventoryCell inventoryCell;


    protected virtual void Update()
    {
        DemolitionSystem.HandleToggleInput();

        if (DemolitionSystem.IsActive)
        {
            if (Input.GetMouseButtonDown(0))
            {
                DemolitionSystem.TryDemolishFromView();
            }

            return;
        }

        interactPos = PlayerInteract.Instance.GetSelectedGridPosition(interactLayerMask);

        if (Input.GetMouseButtonDown(1)) // Right-click
        {
            RightClickBehaviour();
        }
        else if (Input.GetMouseButtonDown(0)) // Left-click
        {
            LeftClickBehaviour();
        }
    }


    protected virtual void RightClickBehaviour()
    {
        // To be overridden by derived classes for specific right-click behavior
    }

    protected virtual void LeftClickBehaviour()
    {
        // To be overridden by derived classes for specific left-click behavior
    }

    protected virtual void OnEnable()
    {
        // To be overridden by derived classes for specific behavior when the item is enabled  
    }

    protected virtual void OnDisable()
    {
       PlayerInteract.Instance.ClearPreview();
    }

}
