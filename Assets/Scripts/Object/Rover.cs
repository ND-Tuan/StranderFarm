using System.Collections.Generic;
using System.Linq;
using ObserverPattern;
using UnityEngine;

public class Rover : MonoBehaviour, IInteractable
{
    [SerializeField] private InventoryItem _radarUpgradeItem;

    [Header("Radar")]
    [SerializeField, Min(1f)] private float _radarRange = 5000f;
    [SerializeField, Min(1f)] private float _upgradedRadarRange = 10000f;
    [SerializeField, Min(1)] private int _maximumResults = 8;
    [SerializeField] private VillageDestination _homeBaseDestination;
    [SerializeField, Min(1)] private int _radarUpgradeItemCost = 1;

    [Header("Travel")]
    [SerializeField] private PlayerCharacterController _player;
    [SerializeField] private Vector3 _playerArrivalOffset = new Vector3(2f, 0f, 0f);

    private readonly List<VillageDestination> _scanResults = new List<VillageDestination>();
    private float _defaultRadarRange;

    public string InteractMessage => "Use rover radar";
    public bool IsRadarFullyUpgraded { get; private set; }
    public float RadarRange => _radarRange;
    public Vector3 RadarOriginPosition => transform.position;
    public InventoryItem RadarUpgradeItem => _radarUpgradeItem;
    public int RadarUpgradeItemCost => Mathf.Max(1, _radarUpgradeItemCost);

    private void Start()
    {
        PlayerDataManager playerDataManager = GameManager.Instance?.PlayerDataManager;
        if (playerDataManager != null)
        {
            SetRadarUpgradeState(playerDataManager.PlayerData.IsRoverRadarUpgraded);
        }
    }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;
        if (UIController.Instance != null)
        {
            UIController.Instance.DisplayRoverScreen(this);
        }
    }

    public List<VillageDestination> ScanVillages()
    {
        Vector3 origin = RadarOriginPosition;
        int maximumResults = Mathf.Max(1, _maximumResults);

        _scanResults.Clear();
        Observer.PostEvent(EvenID.RoverScan, _radarRange, origin, this);

        bool hasHomeBase = _homeBaseDestination != null && _scanResults.Contains(_homeBaseDestination);
        int remainingResults = hasHomeBase ? maximumResults - 1 : maximumResults;

        List<VillageDestination> results = _scanResults
            .Where(village => village != null)
            .Where(village => village != _homeBaseDestination)
            .OrderBy(village => (village.DestinationPosition - origin).sqrMagnitude)
            .Take(remainingResults)
            .ToList();

        if (hasHomeBase)
        {
            results.Insert(0, _homeBaseDestination);
        }

        return results;
    }

    public void RegisterScanResult(VillageDestination village)
    {
        if (village == null || _scanResults.Contains(village))
        {
            return;
        }

        _scanResults.Add(village);
    }

    public bool UpgradeRadar()
    {
        if (IsRadarFullyUpgraded)
        {
            return false;
        }

        SetRadarUpgradeState(true);
        return true;
    }

    public static bool AreAllRadarsFullyUpgraded()
    {
        return TryGetAllRadarUpgradeState(out bool upgraded) && upgraded;
    }

    public static bool TryGetAllRadarUpgradeState(out bool upgraded)
    {
        Rover[] rovers = FindObjectsByType<Rover>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        if (rovers.Length == 0)
        {
            upgraded = false;
            return false;
        }

        foreach (Rover rover in rovers)
        {
            if (rover != null && !rover.IsRadarFullyUpgraded)
            {
                upgraded = false;
                return true;
            }
        }

        upgraded = true;
        return true;
    }

    public static bool UpgradeAllRadars()
    {
        Rover[] rovers = FindObjectsByType<Rover>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        bool upgradedAny = false;
        foreach (Rover rover in rovers)
        {
            if (rover != null && rover.UpgradeRadar())
            {
                upgradedAny = true;
            }
        }

        return upgradedAny;
    }

    public static void SetAllRadarUpgradeStates(bool upgraded)
    {
        Rover[] rovers = FindObjectsByType<Rover>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Rover rover in rovers)
        {
            if (rover != null)
            {
                rover.SetRadarUpgradeState(upgraded);
            }
        }
    }

    private void SetRadarUpgradeState(bool upgraded)
    {
        if (_defaultRadarRange <= 0f)
        {
            _defaultRadarRange = _radarRange;
        }

        IsRadarFullyUpgraded = upgraded;
        _radarRange = upgraded
            ? Mathf.Max(_defaultRadarRange, _upgradedRadarRange)
            : _defaultRadarRange;
    }

    public float GetDistanceTo(VillageDestination village)
    {
        return village != null
            ? Vector3.Distance(RadarOriginPosition, village.DestinationPosition)
            : 0f;
    }

    public bool TravelTo(VillageDestination village)
    {
        if (village == null)
        {
            return false;
        }

        ResolveReferences();
        if (_player == null)
        {
            Debug.LogWarning($"{name} cannot travel because no player was found.", this);
            return false;
        }

        CharacterController controller = _player.GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        _player.transform.SetPositionAndRotation(
            village.PlayerArrivalPosition + _playerArrivalOffset,
            village.ArrivalRotation
        );
        _player.CharacterVelocity = Vector3.zero;

        if (controller != null)
        {
            controller.enabled = true;
        }

        return true;
    }

    private void ResolveReferences()
    {
        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerCharacterController>();
        }
    }

}
