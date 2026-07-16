using UnityEngine;

public class Hand : MonoBehaviour
{
    [SerializeField] protected LayerMask interactLayerMask;
    protected Vector3 interactPos;

    public static Hand Instance { get; private set; }
    public HandMode CurrentMode { get; private set; } = HandMode.Interact;
    public static bool IsInteractMode => Instance == null || Instance.CurrentMode == HandMode.Interact;
    public static bool IsConnectMode => Instance != null && Instance.CurrentMode == HandMode.Connect;

    private void Awake()
    {
        Instance = this;
        ApplyMode(HandMode.Interact);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            if (Input.GetKeyDown(KeyCode.X)) ToggleMode(HandMode.Demolish);
            else if (Input.GetKeyDown(KeyCode.C)) ToggleMode(HandMode.Connect);
        }

        if (Input.GetMouseButtonDown(1)) // Right-click
        {
            RightClickBehaviour();
        }
        else if (Input.GetMouseButtonDown(0)) // Left-click
        {
            LeftClickBehaviour();
        }
    }

    private void RightClickBehaviour()
    {
        if(Cursor.lockState != CursorLockMode.Locked)  return;

        if (PlayerInteract.Instance != null
            && PlayerInteract.Instance.TryGetInteractable(interactLayerMask, out IInteractable interactable))
        {
            interactable.TakeAction();
        }
    }

    private void LeftClickBehaviour()
    {
        if(Cursor.lockState != CursorLockMode.Locked)  return;

        if (CurrentMode == HandMode.Demolish)
        {
            DemolitionSystem.TryDemolishFromView();
            return;
        }

        if (PlayerInteract.Instance != null
            && PlayerInteract.Instance.TryGetInteractable(interactLayerMask, out IInteractable interactable))
        {
            interactable.TakeAction();
        }
    }

    private void ToggleMode(HandMode requestedMode)
    {
        ApplyMode(CurrentMode == requestedMode ? HandMode.Interact : requestedMode);
    }

    private void ApplyMode(HandMode mode)
    {
        CurrentMode = mode;
        bool demolish = mode == HandMode.Demolish;
        bool connect = mode == HandMode.Connect;

        DemolitionSystem.SetModeActive(demolish);
        UIController.Instance?.SetHandMode(mode);
        ObserverPattern.Observer.PostEvent(EvenID.HandModeChanged, mode);
        ObserverPattern.Observer.PostEvent(EvenID.ConnectModeVisualChanged, connect);

        if (mode != HandMode.Interact && PlayerInteract.Instance != null)
        {
            PlayerInteract.Instance.ClearPreview();
        }
    }

}
