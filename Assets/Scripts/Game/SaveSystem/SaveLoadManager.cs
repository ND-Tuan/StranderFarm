using System.Collections;
using UnityEngine;

public class SaveLoadManager : MonoBehaviour
{
    [SerializeField] private SaveSystem _saveSystem;
    [SerializeField] private WorldStateManager _worldStateManager;
    [SerializeField] private PlayerDataManager _playerDataManager;
    [SerializeField] private ContainerBase _inventoryContainer;
    [SerializeField] private string _containerName = "PlayerInventory";
    [SerializeField] private float _autoSaveInterval = 300f;
    [SerializeField] private float _delayBeforeLoad = 0.5f;

    [Header("Initial Loading")]
    [SerializeField] private LoadingScreenUI _loadingScreen;
    [SerializeField, Min(0f)] private float _minimumLoadingTime = 1f;

    public bool _isAutoSaving = false;
    public bool IsInitialLoadComplete { get; private set; }
    private bool _isShuttingDown;

    private IEnumerator Start()
    {
        IsInitialLoadComplete = false;
        ResolveReferences();

        Debug.Log("[SaveLoadManager] Starting initial load");

        if (_loadingScreen == null)
        {
            _loadingScreen = FindFirstObjectByType<LoadingScreenUI>();
        }

        if (_loadingScreen == null)
        {
            _loadingScreen = LoadingScreenUI.CreateRuntimeLoadingScreen();
        }

        LockPlayerInput(true);
        _loadingScreen.Show("Loading saved data...", 0f);

        float loadingStartedAt = Time.realtimeSinceStartup;

        // Wait until every scene object's Start() has run before applying saved transforms.
        yield return null;
        LockPlayerInput(true);

        if (_playerDataManager != null && _playerDataManager.PlayerSaveExists())
        {
            Debug.Log("[SaveLoadManager] Player save exists, loading...");
            _loadingScreen.SetProgress(0.2f, "Loading player...");
            LoadPlayerData();
            yield return null;
        }
        else
        {
            Debug.Log("[SaveLoadManager] No player save found");
            _loadingScreen.SetProgress(0.2f, "No player save found");
        }

        if (_worldStateManager != null && _worldStateManager.WorldSaveExists())
        {
            Debug.Log("[SaveLoadManager] World save exists, loading...");
            _loadingScreen.SetProgress(0.55f, "Restoring world...");
            LoadWorldState();
            yield return null;
        }
        else
        {
            Debug.Log("[SaveLoadManager] No world save found");
            _loadingScreen.SetProgress(0.55f, "No world save found");
        }

        if (_saveSystem != null && _saveSystem.SaveExists())
        {
            Debug.Log("[SaveLoadManager] Inventory save exists, loading...");
            _loadingScreen.SetProgress(0.8f, "Loading inventory...");
            yield return new WaitForSecondsRealtime(_delayBeforeLoad);
            LoadInventory();
        }
        else
        {
            Debug.Log("[SaveLoadManager] No inventory save found");
            _loadingScreen.SetProgress(0.8f, "No inventory save found");
        }

        _loadingScreen.SetProgress(1f, "Ready");
        float remainingLoadingTime = _minimumLoadingTime - (Time.realtimeSinceStartup - loadingStartedAt);
        if (remainingLoadingTime > 0f)
        {
            yield return new WaitForSecondsRealtime(remainingLoadingTime);
        }

        _loadingScreen.Hide();
        LockPlayerInput(false);
        IsInitialLoadComplete = true;

        StartCoroutine(AutoSaveCoroutine());
    }

    private void ResolveReferences()
    {
        if (_saveSystem == null)
        {
            _saveSystem = GetComponent<SaveSystem>();
        }

        if (_worldStateManager == null)
        {
            _worldStateManager = GetComponent<WorldStateManager>();
        }

        if (_playerDataManager == null && GameManager.Instance != null)
        {
            _playerDataManager = GameManager.Instance.PlayerDataManager;
        }
    }

    private void OnDestroy()
    {
        // SaveAll can be called from an explicit quit/menu flow when needed.
    }

    private void OnApplicationQuit()
    {
        SaveBeforeSceneUnload();
    }

    private void OnDisable()
    {
        _isShuttingDown = true;
        StopAllCoroutines();
    }

    public void SaveAll()
    {
        if (_isShuttingDown) return;

        SavePlayerData();
        SaveInventory();
        SaveWorldState();
    }

    public void SaveBeforeSceneUnload()
    {
        if (_isShuttingDown) return;

        // Unity destroys scene objects in an undefined order. Save while the
        // complete world is still alive, then prevent the autosave coroutine
        // from overwriting that file with a partially destroyed world.
        StopAllCoroutines();
        if (IsInitialLoadComplete)
        {
            SaveAll();
        }
        _isShuttingDown = true;
    }

    public void SavePlayerData()
    {
        if (_playerDataManager != null)
        {
            Debug.Log("[SaveLoadManager] Saving player data...");
            _playerDataManager.SavePlayerData();
        }
    }

    public void SaveInventory()
    {
        if (_saveSystem != null && _inventoryContainer != null)
        {
            Debug.Log("[SaveLoadManager] Saving inventory...");
            _saveSystem.SaveInventory(_inventoryContainer, _containerName);
        }
    }

    public void SaveWorldState()
    {
        if (_worldStateManager != null)
        {
            Debug.Log("[SaveLoadManager] Saving world state...");
            _worldStateManager.SaveWorldState();
        }
    }

    public void LoadInventory()
    {
        if (_saveSystem != null && _inventoryContainer != null)
        {
            Debug.Log("[SaveLoadManager] Loading inventory...");
            Debug.Log($"[SaveLoadManager] Container cells count: {_inventoryContainer.inventoryCells.Count}");
            _saveSystem.LoadInventoryByName(_inventoryContainer, _containerName);
        }
        else
        {
            Debug.LogError("[SaveLoadManager] SaveSystem or InventoryContainer not assigned!");
        }
    }

    public void LoadWorldState()
    {
        if (_worldStateManager != null)
        {
            Debug.Log("[SaveLoadManager] Loading world state...");
            _worldStateManager.LoadWorldState();
        }
        else
        {
            Debug.LogError("[SaveLoadManager] WorldStateManager not assigned!");
        }
    }

    public void LoadPlayerData()
    {
        if (_playerDataManager != null)
        {
            Debug.Log("[SaveLoadManager] Loading player data...");
            _playerDataManager.LoadPlayerData();
            _playerDataManager.ApplyPlayerData();
        }
        else
        {
            Debug.LogError("[SaveLoadManager] PlayerDataManager not assigned!");
        }
    }

    private IEnumerator AutoSaveCoroutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(_autoSaveInterval);
            if (!_isAutoSaving && !_isShuttingDown)
            {
                _isAutoSaving = true;
                SaveAll();
                _isAutoSaving = false;
            }
        }
    }

    public void DeleteAllSaves()
    {
        if (_saveSystem != null)
        {
            _saveSystem.DeleteSave();
        }

        if (_worldStateManager != null)
        {
            _worldStateManager.DeleteWorldSave();
        }

        if (_playerDataManager != null)
        {
            _playerDataManager.DeletePlayerSave();
        }
    }

    public bool HasAnySave()
    {
        bool inventorySave = _saveSystem != null && _saveSystem.SaveExists();
        bool worldSave = _worldStateManager != null && _worldStateManager.WorldSaveExists();
        bool playerSave = _playerDataManager != null && _playerDataManager.PlayerSaveExists();
        return inventorySave || worldSave || playerSave;
    }

    private void LockPlayerInput(bool locked)
    {
        PlayerInputHandler[] inputHandlers = FindObjectsByType<PlayerInputHandler>(FindObjectsSortMode.None);
        foreach (PlayerInputHandler inputHandler in inputHandlers)
        {
            inputHandler.SetGameplayInputLocked(locked);
            inputHandler.SetMovementInputLocked(locked);
        }

        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;
    }
}
