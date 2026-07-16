using UnityEngine;

public static class DemolitionSystem
{
    private const float DemolitionRange = 5f;
    private static bool _isActive;

    public static bool IsActive => _isActive;

    public static void HandleToggleInput() { }

    public static void SetModeActive(bool active) => SetActive(active);

    public static bool TryDemolishFromView()
    {
        if (!_isActive)
        {
            return false;
        }

        Camera camera = GameManager.Instance != null ? GameManager.Instance.MainCamera : null;
        if (camera == null)
        {
            return false;
        }

        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, DemolitionRange, ~0, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        SaveableObject saveableObject = hit.collider.GetComponentInParent<SaveableObject>();
        if (saveableObject == null || saveableObject.IsPreviewObject)
        {
            return false;
        }

        if (!saveableObject.CanBeDemolished)
        {
            Debug.LogWarning($"Cannot demolish {saveableObject.name}: InventoryItem is not assigned.", saveableObject);
            return false;
        }

        if (saveableObject.TryGetDemolitionDrop(out InventoryItem item, out int amount)
            && item != null
            && amount > 0)
        {
            ObserverPattern.Observer.PostEvent(
                EvenID.DropIteam,
                new object[] { item, amount, saveableObject.transform.position + Vector3.up, true, false }
            );
        }

        Chest[] chests = saveableObject.GetComponentsInChildren<Chest>(true);
        Vector3 contentsDropPosition = saveableObject.transform.position + Vector3.up * 1.25f;
        for (int i = 0; i < chests.Length; i++)
        {
            chests[i].DropAllItems(contentsDropPosition);
        }

        saveableObject.PrepareForDemolition();
        saveableObject.UnregisterFromWorldState();
        saveableObject.ResetObjectID();
        saveableObject.gameObject.SetActive(false);

        ObserverPattern.Observer.PostEvent(
            EvenID.BuildingDemolished,
            new object[] { saveableObject }
        );
        return true;
    }

    private static void SetActive(bool active)
    {
        _isActive = active;

        if (_isActive && PlayerInteract.Instance != null)
        {
            PlayerInteract.Instance.ClearPreview();
        }

    }
}
