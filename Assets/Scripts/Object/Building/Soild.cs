using System.Collections;
using System.Collections.Generic;

using UnityEngine;

/// <summary>
/// Soil tile - extends SaveableObject để tự động register/unregister
/// Implement IInteractable để có thể tương tác
/// </summary>
public class Soild : SaveableObject, IInteractable, IDamageable
{
    public bool _isInUse {get; private set;}
    [SerializeField] private MeshFilter _meshFilter;

    [Header("Irrigation visual")]
    [Tooltip("Material sẫm màu được dùng cho phần đất khi đang được tưới.")]
    [SerializeField] private Material _wetSoilMaterial;
    [Tooltip("Để trống để tự động lấy các renderer của đất và bỏ qua renderer hiển thị cây.")]
    [SerializeField] private MeshRenderer[] _soilRenderers;
    [Tooltip("Thời gian đất cần được tưới liên tục trước khi chuyển sang trạng thái ướt.")]
    [SerializeField, Min(0f)] private float _wettingDelay = 2f;
    [Tooltip("Thời gian đất tiếp tục ẩm và giữ bonus tăng trưởng sau khi ngừng tưới.")]
    [SerializeField, Min(0f)] private float _wetRetentionDuration = 10f;

    [SerializeField, Min(1f)] private float cropMaxHealth = 30f;
    [SerializeField] private bool debugLogs;

    private InventoryItem _plantedCrop;
    private Object _harvestReservationOwner;
    public bool _isMatured = false;
    private float cropCurrentHealth;
    
    private int _growthProgress = 0;
    private float _totalGrowthTime = 0f;
    private float _timeLeftToGrow = 0f;
    private float _elapsedTime = 0f; // Track thời gian từ đầu
    private Mesh[] _currentGrowthStages;
    private readonly Dictionary<Object, float> _irrigationBonuses = new Dictionary<Object, float>();
    private Material[][] _drySoilMaterials;
    private bool _isShowingWetSoil;
    private float _wetFromTime;
    private float _wetUntilTime;
    private float _retainedIrrigationBonus;
    private float _savedWettingTimeRemaining;

    public string InteractMessage => _isInUse ? (_isMatured ? "Harvest" : "Growing...") : "Plant Crop";
    public bool HasPlantedCrop => _isInUse;
    public override bool CanBeDemolished => true;

    public override bool TryGetDemolitionDrop(out InventoryItem item, out int amount)
    {
        item = _isInUse ? _plantedCrop : null;
        amount = item != null ? 1 : 0;
        return item != null;
    }

    public override void PrepareForDemolition()
    {
        RemoveCrop();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        InitializeSoilMaterials();
        RefreshIrrigationVisual();
        ObserverPattern.Observer.AddListener(EvenID.RequestMatureCrops, OnMatureCropsRequested);
    }

    private void OnDisable()
    {
        ObserverPattern.Observer.RemoveListener(EvenID.RequestMatureCrops, OnMatureCropsRequested);
        ReleaseHarvestReservation(_harvestReservationOwner);
        _irrigationBonuses.Clear();
        _wetFromTime = 0f;
        _wetUntilTime = 0f;
        _retainedIrrigationBonus = 0f;
        _savedWettingTimeRemaining = 0f;
        RefreshIrrigationVisual();
    }

    private void Update()
    {
        if (_irrigationBonuses.Count > 0 && !_isShowingWetSoil && Time.time >= _wetFromTime)
        {
            RefreshIrrigationVisual();
        }

        if (_irrigationBonuses.Count == 0 && _wetUntilTime > 0f && Time.time >= _wetUntilTime)
        {
            _wetUntilTime = 0f;
            _retainedIrrigationBonus = 0f;
            RefreshIrrigationVisual();
        }
    }

    private void OnMatureCropsRequested(object[] data)
    {
        if (!IsReadyToHarvest) return;

        Havester requester = data != null && data.Length > 0 ? data[0] as Havester : null;
        ObserverPattern.Observer.PostEvent(EvenID.CropMatured, this, requester);
    }

    private void NotifyCropMatured()
    {
        if (IsReadyToHarvest)
        {
            ObserverPattern.Observer.PostEvent(EvenID.CropMatured, this, null);
        }
    }


    public void SetCrops (InventoryItem plantedCrop, float timeGrowing, Mesh[] growthStages)
    {
        if(_isInUse) return;
        _isInUse = true;
        _plantedCrop = plantedCrop;
        _totalGrowthTime = timeGrowing;
        _currentGrowthStages = growthStages;
        _growthProgress = 0;
        _timeLeftToGrow = timeGrowing;
        _elapsedTime = 0f;
        cropCurrentHealth = cropMaxHealth;
        MonsterSpawnManager.RegisterFarmTarget(this);
        StartCoroutine(Grow(timeGrowing, timeGrowing, growthStages));
    }

    private IEnumerator Grow (float timeGrowing, float timeLeft, Mesh[] growthStages)
    {
        _isInUse = true;
        float timePerStage = timeGrowing / Mathf.Max(1, growthStages.Length - 1);
        float elapsedTime = timeGrowing - timeLeft;
        
        // Tính stage hiện tại từ elapsed time
        int currentStage = (int)(elapsedTime / timePerStage);
        currentStage = Mathf.Min(currentStage, Mathf.Max(0, growthStages.Length - 2));
        
        Log($"Stages: {growthStages.Length}, TimePerStage: {timePerStage}, ElapsedTime: {elapsedTime}, TimeLeft: {timeLeft}");
        
        while (currentStage < growthStages.Length - 1)
        {
            _meshFilter.mesh = growthStages[currentStage];
            _growthProgress = currentStage + 1;
            Log($"Stage {_growthProgress}/{growthStages.Length}");
            float nextStageElapsed = Mathf.Min(timeGrowing, (currentStage + 1) * timePerStage);
            while (elapsedTime < nextStageElapsed)
            {
                elapsedTime = Mathf.Min(nextStageElapsed, elapsedTime + Time.deltaTime * GetGrowthSpeedMultiplier());
                _elapsedTime = elapsedTime;
                _timeLeftToGrow = Mathf.Max(0f, timeGrowing - elapsedTime);
                yield return null;
            }
            _elapsedTime = elapsedTime;
            _timeLeftToGrow = Mathf.Max(0, timeGrowing - elapsedTime);
            currentStage++;
        }
        
        _meshFilter.mesh = growthStages[growthStages.Length - 1];
        
        Log("Grow completed!");
        _isMatured = true;
        _growthProgress = growthStages.Length;
        _elapsedTime = timeGrowing;
        _timeLeftToGrow = 0f;
        NotifyCropMatured();
        Log($"_isMatured set to: {_isMatured}");
    }

    private void Harvest()
    {
        Log("Harvesting crop...");
        // Player interaction takes priority over an incoming harvester drone.
        if (!TryHarvest(_harvestReservationOwner, out InventoryItem item, out int count)) return;

        ObserverPattern.Observer.PostEvent(EvenID.AddToInventory, new object[] { item, count });
    }

    public bool IsReadyToHarvest => _isInUse && _isMatured && _plantedCrop != null;
    public bool IsHarvestReserved => _harvestReservationOwner != null;

    public bool TryReserveHarvest(Object owner)
    {
        if (owner == null || !IsReadyToHarvest || (_harvestReservationOwner != null && _harvestReservationOwner != owner))
        {
            return false;
        }

        _harvestReservationOwner = owner;
        return true;
    }

    public void ReleaseHarvestReservation(Object owner)
    {
        if (_harvestReservationOwner == owner)
        {
            _harvestReservationOwner = null;
        }
    }

    public bool TryHarvest(Object reservationOwner, out InventoryItem item, out int count)
    {
        item = null;
        count = 0;

        if (!IsReadyToHarvest || (_harvestReservationOwner != null && _harvestReservationOwner != reservationOwner))
        {
            return false;
        }

        item = _plantedCrop;
        count = Random.Range(3, 5);
        RemoveCrop();
        return true;
    }

    /// <summary>
    /// Harvests a mature crop and immediately uses one harvested item to plant
    /// the same crop again. The returned count only contains the remaining
    /// yield that should be delivered to storage.
    /// </summary>
    public bool TryHarvestAndReplant(Object reservationOwner, out InventoryItem item, out int count)
    {
        item = null;
        count = 0;

        if (!IsReadyToHarvest || (_harvestReservationOwner != null && _harvestReservationOwner != reservationOwner))
        {
            return false;
        }

        InventoryItem harvestedCrop = _plantedCrop;
        float growthTime = _totalGrowthTime;
        Mesh[] growthStages = _currentGrowthStages;
        int harvestedCount = Random.Range(3, 5);

        RemoveCrop();

        bool canReplant = harvestedCrop != null && growthStages != null && growthStages.Length > 0;
        if (canReplant)
        {
            SetCrops(harvestedCrop, growthTime, growthStages);
            harvestedCount--;
        }

        item = harvestedCrop;
        count = Mathf.Max(0, harvestedCount);
        return true;
    }

    protected override void OnDestroy()
    {
        MonsterSpawnManager.UnregisterFarmTarget(this);
        base.OnDestroy();
    }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;
        Harvest();
    }

    /// <summary>
    /// SaveableObject Implementation - Lấy dữ liệu để lưu
    /// </summary>
    public override SaveableObjectData GetSaveData()
    {
        // Tính timeLeftToGrow từ elapsed time
        if (_isInUse && !_isMatured)
        {
            _timeLeftToGrow = Mathf.Max(0, _totalGrowthTime - _elapsedTime);
        }
        else if (_isMatured)
        {
            _timeLeftToGrow = 0f;
        }
        
        float wetTimeRemaining = 0f;
        float wettingTimeRemaining = 0f;
        float savedIrrigationBonus = GetCurrentIrrigationBonus();
        if (_irrigationBonuses.Count > 0)
        {
            if (Time.time >= _wetFromTime) wetTimeRemaining = Mathf.Max(0f, _wetRetentionDuration);
            else wettingTimeRemaining = Mathf.Max(0f, _wetFromTime - Time.time);
        }
        else if (Time.time < _wetUntilTime)
        {
            wetTimeRemaining = Mathf.Max(0f, _wetUntilTime - Time.time);
        }

        var soildData = new SoildData(
            _isInUse,
            _isMatured,
            _timeLeftToGrow,
            wetTimeRemaining,
            wettingTimeRemaining,
            savedIrrigationBonus
        );

        string stateJson = JsonUtility.ToJson(soildData);
        
        var objData = new SaveableObjectData(
            GetObjectID(),
            GetObjectType(),  // AssetGUID của prefab
            _plantedCrop != null ? _plantedCrop.name : null,
            transform.position,
            transform.rotation,
            stateJson
        );

        Log($"[Soild] GetSaveData: ID={GetObjectID()}, GUID={objData.objectType}, Crop={objData.InvetoryItemName}");
        return objData;
    }

    /// <summary>
    /// SaveableObject Implementation - Tải dữ liệu đã lưu
    /// </summary>
    public override void LoadFromSaveData(SaveableObjectData data, InventoryItem inventoryItem)
    {
        objectID = data.objectID; // Đảm bảo ID được khôi phục đúng để tránh mất liên kết với WorldStateManager
        try
        {
            var soildData = JsonUtility.FromJson<SoildData>(data.stateData);

            _isInUse = soildData.isInUse;
            _isMatured = soildData.isMatured;
            _timeLeftToGrow = soildData.timeLeftToGrow;
            _irrigationBonuses.Clear();
            _wetFromTime = 0f;
            _savedWettingTimeRemaining = Mathf.Max(0f, soildData.wettingTimeRemaining);
            _retainedIrrigationBonus = Mathf.Max(0f, soildData.irrigationBonusPercent);
            _wetUntilTime = soildData.wetTimeRemaining > 0f
                ? Time.time + soildData.wetTimeRemaining
                : 0f;
            RefreshIrrigationVisual();
            cropCurrentHealth = _isInUse ? cropMaxHealth : 0f;
            // Tính elapsedTime từ tổng thời gian và thời gian còn lại
            _elapsedTime = Mathf.Max(0, _totalGrowthTime - _timeLeftToGrow);

            if (_isInUse)
            {
                MonsterSpawnManager.RegisterFarmTarget(this);
            }

            // Khôi phục crop nếu có
            if (!string.IsNullOrEmpty(data.InvetoryItemName) && inventoryItem != null)
            {
                _plantedCrop = inventoryItem;
                GameObject cropPrefab = PoolManager.Instance.Get(inventoryItem.itemPrefab);
                if (cropPrefab != null)
                {
                    Crop cropComponent = cropPrefab.GetComponent<Crop>();
                    _currentGrowthStages = cropComponent.GetGrowState();
                    _totalGrowthTime = cropComponent.GetTimeGrowing();

                    cropPrefab.SetActive(false); // Không cần hiển thị prefab, chỉ cần lấy dữ liệu

                    // Nếu chưa chín và đang mọc, tiếp tục quá trình trưởng thành
                    if (_isInUse && !_isMatured)
                    {
                        StopAllCoroutines();
                        StartCoroutine(Grow(_totalGrowthTime, _timeLeftToGrow, _currentGrowthStages));
                        Log($"[Soild] Resumed growth from stage: {_growthProgress}, ElapsedTime: {_elapsedTime}, TimeLeft: {_timeLeftToGrow}");
                    }
                    else if (_isMatured)
                    {
                        NotifyCropMatured();
                    }
                }
                else
                {
                    Debug.LogWarning($"[Soild] Crop prefab not found for item: {data.InvetoryItemName}");
                }
            }

            Log($"[Soild] Loaded from save data successfully - IsInUse: {_isInUse}, IsMatured: {_isMatured}, TimeLeft: {_timeLeftToGrow}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Soild] Error loading save data: {e.Message}");
        }
    }

    public void TakeDamage(float damage)
    {
        if (!_isInUse)
        {
            return;
        }

        cropCurrentHealth = Mathf.Max(0f, cropCurrentHealth - damage);
        if (cropCurrentHealth <= 0f)
        {
            RemoveCrop();
        }
    }

    public float GetHealth() => cropCurrentHealth;
    public float GetMaxHealth() => cropMaxHealth;

    public void SetIrrigation(Object source, float growthSpeedBonusPercent)
    {
        if (source == null) return;
        bool wasBeingIrrigated = _irrigationBonuses.Count > 0;
        bool wasRetainingMoisture = Time.time < _wetUntilTime;
        _irrigationBonuses[source] = Mathf.Max(0f, growthSpeedBonusPercent);
        if (!wasBeingIrrigated)
        {
            float wettingDelay = _savedWettingTimeRemaining > 0f
                ? _savedWettingTimeRemaining
                : Mathf.Max(0f, _wettingDelay);
            _wetFromTime = wasRetainingMoisture ? Time.time : Time.time + wettingDelay;
            _savedWettingTimeRemaining = 0f;
        }
        _wetUntilTime = 0f;
        _retainedIrrigationBonus = 0f;
        RefreshIrrigationVisual();
    }

    public void RemoveIrrigation(Object source)
    {
        if (source == null || !_irrigationBonuses.TryGetValue(source, out float removedBonus)) return;
        _irrigationBonuses.Remove(source);
        if (_irrigationBonuses.Count == 0)
        {
            bool soilBecameWet = Time.time >= _wetFromTime;
            _retainedIrrigationBonus = soilBecameWet ? removedBonus : 0f;
            _wetUntilTime = soilBecameWet ? Time.time + Mathf.Max(0f, _wetRetentionDuration) : 0f;
            _wetFromTime = 0f;
        }
        RefreshIrrigationVisual();
    }

    private void InitializeSoilMaterials()
    {
        if (_soilRenderers == null || _soilRenderers.Length == 0)
        {
            MeshRenderer cropRenderer = _meshFilter != null ? _meshFilter.GetComponent<MeshRenderer>() : null;
            MeshRenderer[] allRenderers = GetComponentsInChildren<MeshRenderer>(true);
            List<MeshRenderer> soilRenderers = new List<MeshRenderer>();
            foreach (MeshRenderer renderer in allRenderers)
                if (renderer != null && renderer != cropRenderer) soilRenderers.Add(renderer);
            _soilRenderers = soilRenderers.ToArray();
        }

        if (_drySoilMaterials != null && _drySoilMaterials.Length == _soilRenderers.Length) return;
        _drySoilMaterials = new Material[_soilRenderers.Length][];
        for (int i = 0; i < _soilRenderers.Length; i++)
            _drySoilMaterials[i] = _soilRenderers[i] != null ? _soilRenderers[i].sharedMaterials : null;
    }

    private void RefreshIrrigationVisual()
    {
        InitializeSoilMaterials();
        bool shouldShowWet = IsIrrigationEffective() && _wetSoilMaterial != null;
        if (_isShowingWetSoil == shouldShowWet) return;

        for (int i = 0; i < _soilRenderers.Length; i++)
        {
            MeshRenderer renderer = _soilRenderers[i];
            if (renderer == null) continue;
            if (!shouldShowWet)
            {
                if (_drySoilMaterials[i] != null) renderer.sharedMaterials = _drySoilMaterials[i];
                continue;
            }

            int materialCount = Mathf.Max(1, renderer.sharedMaterials.Length);
            Material[] wetMaterials = new Material[materialCount];
            for (int materialIndex = 0; materialIndex < materialCount; materialIndex++)
                wetMaterials[materialIndex] = _wetSoilMaterial;
            renderer.sharedMaterials = wetMaterials;
        }
        _isShowingWetSoil = shouldShowWet;
    }

    private float GetGrowthSpeedMultiplier()
    {
        float highestBonus = GetCurrentIrrigationBonus();
        if (_irrigationBonuses.Count > 0 && Time.time < _wetFromTime) highestBonus = 0f;
        return 1f + highestBonus / 100f;
    }

    private float GetCurrentIrrigationBonus()
    {
        float highestBonus = 0f;
        foreach (KeyValuePair<Object, float> irrigation in _irrigationBonuses)
            if (irrigation.Key != null) highestBonus = Mathf.Max(highestBonus, irrigation.Value);
        if (_irrigationBonuses.Count == 0 && Time.time < _wetUntilTime)
            highestBonus = Mathf.Max(highestBonus, _retainedIrrigationBonus);
        return highestBonus;
    }

    private bool IsIrrigationEffective()
    {
        bool activelyWet = _irrigationBonuses.Count > 0 && Time.time >= _wetFromTime;
        return activelyWet || Time.time < _wetUntilTime;
    }

    private void RemoveCrop()
    {
        StopAllCoroutines();
        _isInUse = false;
        _isMatured = false;
        _growthProgress = 0;
        _totalGrowthTime = 0f;
        _timeLeftToGrow = 0f;
        _elapsedTime = 0f;
        _currentGrowthStages = null;
        _plantedCrop = null;
        _harvestReservationOwner = null;
        cropCurrentHealth = 0f;

        if (_meshFilter != null)
        {
            _meshFilter.mesh = null;
        }

        MonsterSpawnManager.UnregisterFarmTarget(this);
    }

    private void Log(string message)
    {
        if (debugLogs)
        {
            Debug.Log(message, this);
        }
    }

}
