using UnityEngine;
using System.Collections;
using UnityEngine.AddressableAssets;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set;}

    [Header("Progression")]
    [SerializeField, Min(0)] private int daysPassed;

    [SerializeField] private PowerSystem powerSystem = new();
    [SerializeField, Min(0.02f)] private float powerUiUpdateInterval = 0.2f;

    public float CurrentPower => powerSystem.CurrentPower;
    public float PowerGenerationRate => powerSystem.PowerGenerationRate;
    public float PowerConsumptionRate => powerSystem.PowerConsumptionRate;
    public float ActivePowerConsumptionRate => powerSystem.ActivePowerConsumptionRate;
    public int DaysPassed => dayNightCycle != null
        ? Mathf.Max(daysPassed, dayNightCycle.CurrentDay - 1)
        : daysPassed;
    public bool IsPowerSystemOperational => powerSystem.IsPowerSystemOperational;

    [Header("Cameras")]
    [SerializeField] private Camera mainCamera;

    public Camera MainCamera
    {
        get
        {
            ResolveCameras();
            return mainCamera;
        }
    }

    [Header("Data")]
    [SerializeField] private InventoryItem[] allInventoryItems;
    [SerializeField] private string itemLabel = "item";
    [SerializeField] private PlayerDataManager playerDataManager;

    public PlayerDataManager PlayerDataManager => playerDataManager;

    private DayNightCycle dayNightCycle;
    private float nextPowerUiUpdateTime;
    private float lastShownPower = float.NaN;
    private float lastShownGeneration = float.NaN;
    private float lastShownConsumption = float.NaN;

    void Awake ()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        allInventoryItems = LoadInventoryItems();
        EnsurePlayerDataManager();
        ConfigureCameras();

    }

    private void ConfigureCameras()
    {
        ResolveCameras();
        if (mainCamera != null) mainCamera.enabled = true;
    }

    private void ResolveCameras()
    {
        if (mainCamera == null)
        {
            PlayerCharacterController player = FindFirstObjectByType<PlayerCharacterController>();
            if (player != null) mainCamera = player.PlayerCamera;
            if (mainCamera == null) mainCamera = Camera.main;
        }
    }

    private void Start()
    {
        dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        if (dayNightCycle != null)
        {
            daysPassed = Mathf.Max(daysPassed, dayNightCycle.CurrentDay - 1);
            dayNightCycle.NewDay += HandleNewDay;
        }
    }

    private void OnDestroy()
    {
        if (dayNightCycle != null)
        {
            dayNightCycle.NewDay -= HandleNewDay;
        }
    }

    private void EnsurePlayerDataManager()
    {
        if (playerDataManager == null)
        {
            playerDataManager = GetComponent<PlayerDataManager>();
        }

        if (playerDataManager == null)
        {
            playerDataManager = gameObject.AddComponent<PlayerDataManager>();
        }
    }

    void Update()
    {
        PowerUpdate();
    }

    private void HandleNewDay(int currentDay)
    {
        daysPassed = Mathf.Max(daysPassed + 1, currentDay - 1);
    }


    //Power management methods
    private void PowerUpdate()
    {
        powerSystem.Tick(Time.unscaledDeltaTime);
        UpdatePowerUI();
    }

    public void RegisterPowerGenerator(IPowerGenerator generator)
    {
        powerSystem.RegisterPowerGenerator(generator);
        UpdatePowerUI(true);
    }

    public void UnregisterPowerGenerator(IPowerGenerator generator)
    {
        powerSystem.UnregisterPowerGenerator(generator);
        UpdatePowerUI(true);
    }

    public void RegisterPowerConsumer(IPowerConsumer consumer)
    {
        powerSystem.RegisterPowerConsumer(consumer);
        UpdatePowerUI(true);
    }

    public void UnregisterPowerConsumer(IPowerConsumer consumer)
    {
        powerSystem.UnregisterPowerConsumer(consumer);
        UpdatePowerUI(true);
    }

    public bool IsPowerConsumerActive(IPowerConsumer consumer)
    {
        return powerSystem.IsConsumerPowered(consumer);
    }

    public bool IsPowerGeneratorActive(IPowerGenerator generator)
    {
        return powerSystem.IsGeneratorPowered(generator);
    }

    private void UpdatePowerUI(bool force = false)
    {
        if (!force && Time.unscaledTime < nextPowerUiUpdateTime)
        {
            return;
        }

        bool hasChanged = !Mathf.Approximately(CurrentPower, lastShownPower)
            || !Mathf.Approximately(PowerGenerationRate, lastShownGeneration)
            || !Mathf.Approximately(PowerConsumptionRate, lastShownConsumption);

        if (!force && !hasChanged)
        {
            return;
        }

        nextPowerUiUpdateTime = Time.unscaledTime + powerUiUpdateInterval;
        lastShownPower = CurrentPower;
        lastShownGeneration = PowerGenerationRate;
        lastShownConsumption = PowerConsumptionRate;

        if (UIController.Instance != null)
        {
            UIController.Instance.UpdatePowerStats(CurrentPower, powerSystem.MaxPower, PowerGenerationRate, PowerConsumptionRate);
        }
    }


    public InventoryItem[] GetAllInventoryItems()
    {
        return allInventoryItems;
    }

    // InventoryItem loading with Addressables
    private InventoryItem[] LoadInventoryItems()
    {
        List<InventoryItem> items = new();

        var locationsHandle = Addressables.LoadResourceLocationsAsync( itemLabel, typeof(InventoryItem));

        locationsHandle.WaitForCompletion();

        if (locationsHandle.Result == null || locationsHandle.Result.Count == 0)
        {
            Addressables.Release(locationsHandle);
            return System.Array.Empty<InventoryItem>();
        }

        foreach (var location in locationsHandle.Result)
        {
            var assetHandle = Addressables.LoadAssetAsync<InventoryItem>(location);
            InventoryItem item = assetHandle.WaitForCompletion();

            if (item == null)
                continue;

            items.Add(item);
        }

        Addressables.Release(locationsHandle);

        return items.ToArray();
    }

}

public enum HandMode
{

    Interact,
    Demolish,
    Connect,
}
