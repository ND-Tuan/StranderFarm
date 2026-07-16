using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Havester : MonoBehaviour, IPowerConsumer
{
    private const float DistanceTieEpsilon = 0.0001f;

    [Header("Power")]
    [SerializeField, Min(0f)] private float _powerCost = 25f;

    [Header("Storage and drones")]
    [SerializeField] private Chest OwnChest;
    [SerializeField] private GameObject _dronePrefab;
    [SerializeField] private Transform _droneDock;
    [SerializeField, Min(0f)] private float _droneDockSpacing = 0.75f;
    [SerializeField, Min(0f)] private float _harvestRange = 10f;
    [SerializeField, Range(1, 3)] private int _maximumActiveDrones = 3;

    [Header("Flight")]
    [SerializeField, Min(0.1f)] private float _flightSpeed = 4f;
    [SerializeField, Min(0f)] private float _flightHeight = 4f;
    [SerializeField, Min(0f)] private float _harvestHeight = 1.2f;
    [SerializeField, Min(0.02f)] private float _targetScanInterval = 0.35f;

    [Header("Harvest scanner")]
    [SerializeField, Min(0.05f)] private float _scanDuration = 1.2f;
    [SerializeField, Min(1)] private int _beamCount = 8;
    [SerializeField, Min(0.01f)] private float _scanRadius = 0.55f;
    [SerializeField, Min(0.001f)] private float _beamWidth = 0.06f;
    [SerializeField] private Color _beamColor = new Color(0.1f, 0.85f, 1f, 0.9f);
    [SerializeField] private Material _beamMaterial;

    private readonly List<GameObject> _drones = new List<GameObject>();
    private readonly Dictionary<GameObject, Vector3> _droneHomePositions = new Dictionary<GameObject, Vector3>();
    private readonly Dictionary<GameObject, int> _droneDockSlots = new Dictionary<GameObject, int>();
    private readonly HashSet<GameObject> _busyDrones = new HashSet<GameObject>();
    private readonly HashSet<Soild> _reservedSoils = new HashSet<Soild>();
    private readonly HashSet<Soild> _availableSoils = new HashSet<Soild>();
    private readonly List<Soild> _staleSoils = new List<Soild>();
    private readonly Dictionary<GameObject, List<LineRenderer>> _droneBeams = new Dictionary<GameObject, List<LineRenderer>>();
    private Coroutine _dispatchRoutine;
    private Material _runtimeBeamMaterial;
    private SaveableObject _saveableObject;
    private OperationalRangePreview _rangePreview;
    private bool _activationReady;
    private bool _isOperational;
    private bool _powerRegistered;

    public float PowerConsumptionRate => _powerCost;
    private bool HasPower => _powerRegistered
                             && GameManager.Instance != null
                             && GameManager.Instance.IsPowerConsumerActive(this);

    private void Awake()
    {
        _saveableObject = GetComponent<SaveableObject>();
        _rangePreview = GetComponent<OperationalRangePreview>();
        if (_rangePreview == null) _rangePreview = gameObject.AddComponent<OperationalRangePreview>();
        _rangePreview.SetRange(_harvestRange);
        if (OwnChest == null)
        {
            OwnChest = GetComponentInChildren<Chest>(true);
        }

    }

    private void OnEnable()
    {
        ObserverPattern.Observer.AddListener(EvenID.CropMatured, OnCropMatured);
        UpdateRangePreview();
        _activationReady = false;
        _isOperational = false;
        UnregisterPower();
        StartCoroutine(PrepareActivation());
    }

    private void Update()
    {
        UpdateRangePreview();
        TryStartOperationalMode();
    }

    private void OnDisable()
    {
        ObserverPattern.Observer.RemoveListener(EvenID.CropMatured, OnCropMatured);
        _availableSoils.Clear();
        _activationReady = false;
        _isOperational = false;
        if (_rangePreview != null) _rangePreview.SetPlacementPreview(false);
        if (_dispatchRoutine != null) StopCoroutine(_dispatchRoutine);
        _dispatchRoutine = null;
        StopAllCoroutines();
        ResetDrones();
        ReturnDronesToPool();
    }

    private IEnumerator PrepareActivation()
    {
        // Pool.Get can enable a reused object before its preview state is assigned.
        yield return null;
        _activationReady = true;
        RegisterPower();
        TryStartOperationalMode();
    }

    private void TryStartOperationalMode()
    {
        if (!_activationReady || _isOperational || !isActiveAndEnabled || !HasPower) return;
        if (_saveableObject != null && _saveableObject.IsPreviewObject) return;

        _isOperational = true;
        _dispatchRoutine = StartCoroutine(DispatchDrones());
        ObserverPattern.Observer.PostEvent(EvenID.RequestMatureCrops, this);
    }

    private GameObject AcquireDroneFromPool()
    {
        if (_dronePrefab == null || PoolManager.Instance == null) return null;
        if (_drones.Count >= Mathf.Min(3, _maximumActiveDrones)) return null;

        int slot = FindAvailableDockSlot();
        Transform dock = _droneDock != null ? _droneDock : transform;
        int maximumDrones = Mathf.Min(3, _maximumActiveDrones);
        float centeredIndex = slot - (maximumDrones - 1) * 0.5f;
        Vector3 worldPosition = dock.TransformPoint(Vector3.right * centeredIndex * _droneDockSpacing);

        GameObject drone = PoolManager.Instance.Get(_dronePrefab);
        if (drone == null) return null;

        drone.transform.SetParent(transform, true);
        drone.transform.SetPositionAndRotation(worldPosition, dock.rotation * _dronePrefab.transform.localRotation);
        drone.SetActive(true);
        _drones.Add(drone);
        _droneDockSlots[drone] = slot;
        _droneHomePositions[drone] = drone.transform.localPosition;
        return drone;
    }

    private int FindAvailableDockSlot()
    {
        int maximumDrones = Mathf.Min(3, _maximumActiveDrones);
        for (int slot = 0; slot < maximumDrones; slot++)
        {
            if (!_droneDockSlots.ContainsValue(slot)) return slot;
        }
        return 0;
    }

    private void ReturnDronesToPool()
    {
        for (int i = _drones.Count - 1; i >= 0; i--)
        {
            ReturnDroneToPool(_drones[i]);
        }

        _drones.Clear();
        _droneHomePositions.Clear();
        _droneDockSlots.Clear();
        _droneBeams.Clear();
    }

    private void ReturnDroneToPool(GameObject drone)
    {
        if (drone == null) return;

        SetBeamsActive(drone, false);
        if (_droneBeams.TryGetValue(drone, out List<LineRenderer> beams))
        {
            for (int i = 0; i < beams.Count; i++)
            {
                if (beams[i] != null) Destroy(beams[i].gameObject);
            }
        }

        _busyDrones.Remove(drone);
        _drones.Remove(drone);
        _droneHomePositions.Remove(drone);
        _droneDockSlots.Remove(drone);
        _droneBeams.Remove(drone);
        drone.SetActive(false);
    }

    private void OnCropMatured(object[] data)
    {
        if (data == null || data.Length == 0) return;

        Soild soil = data[0] as Soild;
        Havester requester = data.Length > 1 ? data[1] as Havester : null;
        if (soil == null || (requester != null && requester != this)) return;

        float range = Mathf.Max(0f, _harvestRange);
        if ((soil.transform.position - transform.position).sqrMagnitude <= range * range)
        {
            _availableSoils.Add(soil);
        }
    }

    private void UpdateRangePreview()
    {
        if (_rangePreview == null) return;
        _rangePreview.SetRange(_harvestRange);
        _rangePreview.SetPlacementPreview(_saveableObject != null && _saveableObject.IsPreviewObject);
    }

    private void OnDestroy()
    {
        if (_runtimeBeamMaterial != null) Destroy(_runtimeBeamMaterial);
    }

    private IEnumerator DispatchDrones()
    {
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(Mathf.Max(0.02f, _targetScanInterval));
        while (true)
        {
            if (!HasPower)
            {
                yield return wait;
                continue;
            }

            if (OwnChest != null && !OwnChest.IsPreviewObject)
            {
                while (_busyDrones.Count < Mathf.Min(3, _maximumActiveDrones))
                {
                    Soild target = FindNearestMatureCrop();
                    if (target == null) break;

                    GameObject drone = AcquireDroneFromPool();
                    if (drone == null || !target.TryReserveHarvest(this))
                    {
                        if (drone != null) ReturnDroneToPool(drone);
                        break;
                    }

                    _availableSoils.Remove(target);
                    _reservedSoils.Add(target);
                    _busyDrones.Add(drone);
                    StartCoroutine(HarvestMission(drone, target));
                }
            }
            yield return wait;
        }
    }

    private Soild FindNearestMatureCrop()
    {
        Soild nearest = null;
        float nearestDistance = float.PositiveInfinity;
        float rangeSqr = Mathf.Max(0f, _harvestRange) * Mathf.Max(0f, _harvestRange);
        _staleSoils.Clear();
        foreach (Soild soil in _availableSoils)
        {
            if (soil == null || !soil.IsReadyToHarvest)
            {
                _staleSoils.Add(soil);
                continue;
            }
            if (soil.IsHarvestReserved) continue;
            float distance = (soil.transform.position - transform.position).sqrMagnitude;
            if (distance > rangeSqr) continue;

            bool isCloser = distance < nearestDistance - DistanceTieEpsilon;
            bool isTied = Mathf.Abs(distance - nearestDistance) <= DistanceTieEpsilon;
            bool winsTie = nearest == null || soil.GetInstanceID() < nearest.GetInstanceID();
            if (isCloser || (isTied && winsTie))
            {
                nearest = soil;
                nearestDistance = distance;
            }
        }
        for (int i = 0; i < _staleSoils.Count; i++) _availableSoils.Remove(_staleSoils[i]);
        return nearest;
    }

    private IEnumerator HarvestMission(GameObject drone, Soild target)
    {
        InventoryItem harvestedItem = null;
        int harvestedCount = 0;
        Vector3 home = drone.transform.position;
        Vector3 cruiseHome = new Vector3(home.x, transform.position.y + _flightHeight, home.z);
        Vector3 targetPosition = target.transform.position;
        Vector3 cruiseTarget = new Vector3(targetPosition.x, cruiseHome.y, targetPosition.z);
        Vector3 harvestPosition = targetPosition + Vector3.up * _harvestHeight;

        yield return MoveDrone(drone.transform, cruiseHome, target);
        if (!IsMissionTargetValid(target))
        {
            yield return CancelMissionAndReturn(drone, target, home, cruiseHome);
            yield break;
        }

        yield return MoveDrone(drone.transform, cruiseTarget, target);
        if (!IsMissionTargetValid(target))
        {
            yield return CancelMissionAndReturn(drone, target, home, cruiseHome);
            yield break;
        }

        yield return MoveDrone(drone.transform, harvestPosition, target);
        if (!IsMissionTargetValid(target))
        {
            yield return CancelMissionAndReturn(drone, target, home, cruiseHome);
            yield break;
        }

        if (target != null && target.IsReadyToHarvest)
        {
            yield return ScanCrop(drone, target.transform);
            if (!IsMissionTargetValid(target))
            {
                yield return CancelMissionAndReturn(drone, target, home, cruiseHome);
                yield break;
            }
            target.TryHarvestAndReplant(this, out harvestedItem, out harvestedCount);
        }

        if (target != null) target.ReleaseHarvestReservation(this);
        _reservedSoils.Remove(target);
        yield return MoveDrone(drone.transform, cruiseTarget);
        yield return MoveDrone(drone.transform, cruiseHome);
        yield return MoveDrone(drone.transform, home);

        while (harvestedItem != null && OwnChest != null && !OwnChest.TryAddItems(harvestedItem, harvestedCount))
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        ReturnDroneToPool(drone);
    }

    private bool IsMissionTargetValid(Soild target)
    {
        return target != null && target.IsReadyToHarvest;
    }

    private IEnumerator CancelMissionAndReturn(GameObject drone, Soild target, Vector3 home, Vector3 cruiseHome)
    {
        if (target != null) target.ReleaseHarvestReservation(this);
        _reservedSoils.Remove(target);
        SetBeamsActive(drone, false);

        Vector3 risePosition = new Vector3(drone.transform.position.x, cruiseHome.y, drone.transform.position.z);
        yield return MoveDrone(drone.transform, risePosition);
        yield return MoveDrone(drone.transform, cruiseHome);
        yield return MoveDrone(drone.transform, home);
        ReturnDroneToPool(drone);
    }

    private IEnumerator MoveDrone(Transform drone, Vector3 destination, Soild missionTarget = null)
    {
        while ((drone.position - destination).sqrMagnitude > 0.0004f)
        {
            if (missionTarget != null && !IsMissionTargetValid(missionTarget)) yield break;
            drone.position = Vector3.MoveTowards(
                drone.position,
                destination,
                Mathf.Max(0.1f, _flightSpeed) * Time.unscaledDeltaTime
            );
            yield return null;
        }
        drone.position = destination;
    }

    private IEnumerator ScanCrop(GameObject drone, Transform target)
    {
        List<LineRenderer> beams = EnsureBeams(drone);
        float elapsed = 0f;
        Soild soil = target != null ? target.GetComponentInParent<Soild>() : null;
        while (elapsed < _scanDuration && target != null && IsMissionTargetValid(soil))
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, _scanDuration));
            for (int i = 0; i < beams.Count; i++)
            {
                float angle = (progress * 1080f + 360f * i / beams.Count) * Mathf.Deg2Rad;
                beams[i].SetPosition(0, drone.transform.position);
                beams[i].SetPosition(1, target.position + new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle)) * _scanRadius);
                beams[i].gameObject.SetActive(true);
            }
            yield return null;
        }
        SetBeamsActive(drone, false);
    }

    private void RegisterPower()
    {
        if (_powerRegistered
            || !isActiveAndEnabled
            || (_saveableObject != null && _saveableObject.IsPreviewObject)
            || GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.RegisterPowerConsumer(this);
        _powerRegistered = true;
    }

    private void UnregisterPower()
    {
        if (_powerRegistered && GameManager.Instance != null)
        {
            GameManager.Instance.UnregisterPowerConsumer(this);
        }

        _powerRegistered = false;
    }

    private List<LineRenderer> EnsureBeams(GameObject drone)
    {
        if (!_droneBeams.TryGetValue(drone, out List<LineRenderer> beams))
        {
            beams = new List<LineRenderer>();
            _droneBeams.Add(drone, beams);
        }
        while (beams.Count < _beamCount)
        {
            GameObject beamObject = new GameObject("Harvest Scan Beam");
            beamObject.transform.SetParent(drone.transform, false);
            LineRenderer beam = beamObject.AddComponent<LineRenderer>();
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.startWidth = _beamWidth;
            beam.endWidth = _beamWidth * 0.35f;
            beam.startColor = _beamColor;
            beam.endColor = new Color(_beamColor.r, _beamColor.g, _beamColor.b, 0.15f);
            beam.sharedMaterial = _beamMaterial != null ? _beamMaterial : GetRuntimeBeamMaterial();
            beamObject.SetActive(false);
            beams.Add(beam);
        }
        return beams;
    }

    private Material GetRuntimeBeamMaterial()
    {
        if (_runtimeBeamMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) _runtimeBeamMaterial = new Material(shader) { name = "Runtime Harvest Beam Material" };
        }
        return _runtimeBeamMaterial;
    }

    private void SetBeamsActive(GameObject drone, bool active)
    {
        if (!_droneBeams.TryGetValue(drone, out List<LineRenderer> beams)) return;
        for (int i = 0; i < beams.Count; i++) beams[i].gameObject.SetActive(active);
    }

    private void ResetDrones()
    {
        foreach (GameObject drone in _drones)
        {
            if (drone == null) continue;
            SetBeamsActive(drone, false);
            if (_droneHomePositions.TryGetValue(drone, out Vector3 localHome)) drone.transform.localPosition = localHome;
        }
        foreach (Soild soil in _reservedSoils)
        {
            if (soil != null) soil.ReleaseHarvestReservation(this);
        }
        _reservedSoils.Clear();
        _busyDrones.Clear();
    }
}
