using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoverTravelUI : BasePanelController
{
    private const float RadarHalfWidth = 210f;
    private const float RadarHalfHeight = 80f;

    [SerializeField] private GameObject _updatePanel;
    [SerializeField] private GameObject _fullyUpdatedPanel;
    [SerializeField] private InventoryCell _inventoryCell;
    [SerializeField] private RoverUpgradeSlotController _upgradeSlotController;
    [SerializeField] private Transform[] _radarPoints;
    [SerializeField] private Transform _pointSelectedMarker;
    [SerializeField] private TextMeshProUGUI _destinationText;
    [SerializeField] private TextMeshProUGUI _distanceText;
    [SerializeField] private Button _travelButton;
    [SerializeField] private string _unknownDestinationText = "[ SIGNAL LOST ]";
    [SerializeField] private string _unknownDistanceText = "DISTANCE: ??";
    [SerializeField] private string _homeBaseText = "[ HOME BASE ]";
    [SerializeField, Min(0.01f)] private float _markerMoveDuration = 0.18f;
    [SerializeField, Min(0.01f)] private float _markerLockDuration = 0.16f;
    [SerializeField, Min(0f)] private float _markerExpandSize = 18f;
    [SerializeField] private float _markerMoveRotation = 360f;
    [SerializeField, Range(0f, 1f)] private float _markerMoveAlpha = 0.45f;

    private Rover _rover;
    private readonly List<VillageDestination> _scannedVillages = new List<VillageDestination>();
    private readonly Dictionary<VillageDestination, Transform> _radarPointByVillage = new Dictionary<VillageDestination, Transform>();
    private VillageDestination _selectedVillage;
    private Sequence _markerSequence;
    private CanvasGroup _pointSelectedMarkerGroup;
    private Vector2 _pointSelectedMarkerSize;

    private void Awake()
    {
        if (_travelButton != null)
        {
            _travelButton.onClick.AddListener(TravelToSelected);
        }

        CacheSelectedMarkerDefaults();
    }

    public override void Show(object[] data = null)
    {
        base.Show(data);
        _rover = data != null && data.Length > 0 ? data[0] as Rover : null;
        InitializeUpgradeSlot();
        RefreshUpgradePanels();
        ScanArea();
    }

    public override void Hide()
    {
        _upgradeSlotController?.ReturnItemsToPlayer(InventoryController.Instance);
        _rover = null;
        _selectedVillage = null;
        _scannedVillages.Clear();
        _radarPointByVillage.Clear();
        _markerSequence?.Kill();
        if (_pointSelectedMarker != null)
        {
            _pointSelectedMarker.gameObject.SetActive(false);
            ResetSelectedMarkerVisual();
        }
        base.Hide();
    }

    public void UpdateRadar()
    {
        UpgradeRadar();
    }

    public void UpgradeRadar()
    {
        if (_rover == null || Rover.AreAllRadarsFullyUpgraded())
        {
            RefreshUpgradePanels();
            return;
        }

        InventoryItem requiredItem = _rover.RadarUpgradeItem;
        int requiredAmount = _rover.RadarUpgradeItemCost;
        if (_upgradeSlotController == null
            || !_upgradeSlotController.Contains(requiredItem, requiredAmount)
            || !Rover.UpgradeAllRadars())
        {
            RefreshUpgradePanels();
            return;
        }

        _upgradeSlotController.TryConsume(requiredItem, requiredAmount);
        GameManager.Instance?.PlayerDataManager?.SetRoverRadarUpgraded(true);
        RefreshUpgradePanels();
        ScanArea();
    }

    public void ScanArea()
    {
        HideRadarPoints();
        _radarPointByVillage.Clear();
        _selectedVillage = null;
        UpdateSelectedDestination(null, false);

        if (_rover == null)
        {
            return;
        }

        _scannedVillages.Clear();
        _scannedVillages.AddRange(_rover.ScanVillages());

        if (_radarPoints == null)
        {
            return;
        }

        int pointIndex = 0;
        foreach (VillageDestination village in _scannedVillages)
        {
            if (pointIndex >= _radarPoints.Length)
            {
                break;
            }

            ShowVillagePoint(_radarPoints[pointIndex], village);
            pointIndex++;
        }

        HideUnusedRadarPoints(pointIndex);
        SelectCenterDestination();
    }

    public void TravelToSelected()
    {
        TravelTo(_selectedVillage);
    }

    public void TravelTo(VillageDestination village)
    {
        if (_rover != null && _rover.TravelTo(village) && UIController.Instance != null)
        {
            UIController.Instance.Close();
        }
    }

    private void InitializeUpgradeSlot()
    {
        InventoryController playerInventory = InventoryController.Instance;
        if (_inventoryCell == null || playerInventory == null)
        {
            return;
        }

        if (_upgradeSlotController == null)
        {
            _upgradeSlotController = GetComponent<RoverUpgradeSlotController>();
        }

        if (_upgradeSlotController == null)
        {
            _upgradeSlotController = gameObject.AddComponent<RoverUpgradeSlotController>();
        }

        _upgradeSlotController.Initialize(_inventoryCell, playerInventory);
    }

    private void RefreshUpgradePanels()
    {
        bool fullyUpdated = _rover != null && Rover.AreAllRadarsFullyUpgraded();

        if (_updatePanel != null)
        {
            _updatePanel.SetActive(!fullyUpdated);
        }

        if (_fullyUpdatedPanel != null)
        {
            _fullyUpdatedPanel.SetActive(fullyUpdated);
        }
    }

    private void HideRadarPoints()
    {
        if (_radarPoints == null)
        {
            return;
        }

        foreach (Transform radarPoint in _radarPoints)
        {
            if (radarPoint != null)
            {
                radarPoint.gameObject.SetActive(false);
            }
        }
    }

    private void HideUnusedRadarPoints(int startIndex)
    {
        if (_radarPoints == null)
        {
            return;
        }

        for (int i = Mathf.Max(0, startIndex); i < _radarPoints.Length; i++)
        {
            if (_radarPoints[i] != null)
            {
                _radarPoints[i].gameObject.SetActive(false);
            }
        }
    }

    private void ShowVillagePoint(Transform radarPoint, VillageDestination village)
    {
        if (radarPoint == null || village == null)
        {
            return;
        }

        SetRadarPointPosition(radarPoint, GetRadarLocalPosition(village.DestinationPosition));
        radarPoint.gameObject.SetActive(true);
        _radarPointByVillage[village] = radarPoint;
        BindRadarPoint(radarPoint, () => SelectVillage(village));
    }

    private Vector2 GetRadarLocalPosition(Vector3 worldPosition)
    {
        Vector3 offset = worldPosition - _rover.RadarOriginPosition;
        float range = Mathf.Max(1f, _rover.RadarRange);
        float x = Mathf.Clamp(offset.x / 5000 * RadarHalfWidth, -RadarHalfWidth, RadarHalfWidth);
        float y = Mathf.Clamp(offset.z / 3000 * RadarHalfHeight, -RadarHalfHeight, RadarHalfHeight);
        return new Vector2(2f*x, y);
    }

    private void SetRadarPointPosition(Transform radarPoint, Vector2 position)
    {
        if (radarPoint is RectTransform rectTransform)
        {
            rectTransform.anchoredPosition = position;
        }
        else
        {
            radarPoint.localPosition = new Vector3(position.x, position.y, radarPoint.localPosition.z);
        }
    }

    private void BindRadarPoint(Transform radarPoint, UnityEngine.Events.UnityAction action)
    {
        Button button = radarPoint.GetComponent<Button>();
        if (button == null)
        {
            button = radarPoint.GetComponentInChildren<Button>();
        }

        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private void SelectVillage(VillageDestination village)
    {
        _selectedVillage = village;
        UpdateSelectedDestination(village, false);
        MoveSelectedMarker(village);
    }

    private void SelectCenterDestination()
    {
        if (_rover == null || _scannedVillages.Count == 0)
        {
            UpdateSelectedDestination(null, false);
            return;
        }

        Vector3 origin = _rover.RadarOriginPosition;
        VillageDestination centerDestination = null;
        float nearestDistanceSqr = float.MaxValue;

        foreach (VillageDestination village in _scannedVillages)
        {
            if (village == null)
            {
                continue;
            }

            float distanceSqr = (village.DestinationPosition - origin).sqrMagnitude;
            if (distanceSqr < nearestDistanceSqr)
            {
                nearestDistanceSqr = distanceSqr;
                centerDestination = village;
            }
        }

        SelectVillage(centerDestination);
    }

    private void UpdateSelectedDestination(VillageDestination village, bool isHomeBase)
    {
        if (_destinationText != null)
        {
            if (village != null)
            {
                _destinationText.text = $"[ {village.DestinationName.ToUpperInvariant()} ]";
            }
            else
            {
                _destinationText.text = isHomeBase ? _homeBaseText : _unknownDestinationText;
            }
        }

        if (_distanceText != null)
        {
            if (village != null && _rover != null)
            {
                _distanceText.text = $"DISTANCE: {_rover.GetDistanceTo(village):0}M";
            }
            else
            {
                _distanceText.text = isHomeBase ? "DISTANCE: 0M" : _unknownDistanceText;
            }
        }

        if (_travelButton != null)
        {
            _travelButton.interactable = village != null;
        }
    }

    private void MoveSelectedMarker(VillageDestination village)
    {
        if (_pointSelectedMarker == null)
        {
            return;
        }

        _markerSequence?.Kill();

        if (village == null || !_radarPointByVillage.TryGetValue(village, out Transform radarPoint) || radarPoint == null)
        {
            _pointSelectedMarker.gameObject.SetActive(false);
            return;
        }

        bool wasMarkerActive = _pointSelectedMarker.gameObject.activeSelf;
        _pointSelectedMarker.gameObject.SetActive(true);
        _pointSelectedMarker.SetAsLastSibling();

        CacheSelectedMarkerDefaults();
        ResetSelectedMarkerVisual();
        _pointSelectedMarker.localRotation = Quaternion.identity;

        _markerSequence = DOTween.Sequence().SetUpdate(true);

        if (_pointSelectedMarker is RectTransform markerRect && radarPoint is RectTransform pointRect)
        {
            Vector2 targetPosition = pointRect.anchoredPosition;
            if (!wasMarkerActive)
            {
                markerRect.anchoredPosition = targetPosition;
            }

            Vector2 expandedSize = _pointSelectedMarkerSize + Vector2.one * _markerExpandSize;
            _markerSequence
                .Append(markerRect.DOAnchorPos(targetPosition, wasMarkerActive ? _markerMoveDuration : 0f).SetEase(Ease.OutQuad))
                .Join(markerRect.DOSizeDelta(expandedSize, wasMarkerActive ? _markerMoveDuration : 0f).SetEase(Ease.OutQuad))
                .Join(_pointSelectedMarkerGroup.DOFade(_markerMoveAlpha, wasMarkerActive ? _markerMoveDuration : 0f))
                .Join(_pointSelectedMarker.DOLocalRotate(new Vector3(0f, 0f, _markerMoveRotation), wasMarkerActive ? _markerMoveDuration : 0f, RotateMode.FastBeyond360).SetEase(Ease.OutQuad))
                .Append(markerRect.DOSizeDelta(_pointSelectedMarkerSize, _markerLockDuration).SetEase(Ease.OutBack))
                .Join(_pointSelectedMarkerGroup.DOFade(1f, _markerLockDuration))
                .Join(_pointSelectedMarker.DOLocalRotate(Vector3.zero, _markerLockDuration).SetEase(Ease.OutBack));
        }
        else
        {
            Vector3 targetPosition = radarPoint.localPosition;
            if (!wasMarkerActive)
            {
                _pointSelectedMarker.localPosition = targetPosition;
            }

            _markerSequence
                .Append(_pointSelectedMarker.DOLocalMove(targetPosition, wasMarkerActive ? _markerMoveDuration : 0f).SetEase(Ease.OutQuad))
                .Join(_pointSelectedMarkerGroup.DOFade(_markerMoveAlpha, wasMarkerActive ? _markerMoveDuration : 0f))
                .Join(_pointSelectedMarker.DOLocalRotate(new Vector3(0f, 0f, _markerMoveRotation), wasMarkerActive ? _markerMoveDuration : 0f, RotateMode.FastBeyond360).SetEase(Ease.OutQuad))
                .Append(_pointSelectedMarkerGroup.DOFade(1f, _markerLockDuration))
                .Join(_pointSelectedMarker.DOLocalRotate(Vector3.zero, _markerLockDuration).SetEase(Ease.OutBack));
        }
    }

    private void CacheSelectedMarkerDefaults()
    {
        if (_pointSelectedMarker == null)
        {
            return;
        }

        if (_pointSelectedMarkerGroup == null)
        {
            _pointSelectedMarkerGroup = _pointSelectedMarker.GetComponent<CanvasGroup>();
            if (_pointSelectedMarkerGroup == null)
            {
                _pointSelectedMarkerGroup = _pointSelectedMarker.gameObject.AddComponent<CanvasGroup>();
            }
        }

        if (_pointSelectedMarker is RectTransform markerRect && _pointSelectedMarkerSize == Vector2.zero)
        {
            _pointSelectedMarkerSize = markerRect.sizeDelta;
        }
    }

    private void ResetSelectedMarkerVisual()
    {
        if (_pointSelectedMarker == null)
        {
            return;
        }

        if (_pointSelectedMarkerGroup != null)
        {
            _pointSelectedMarkerGroup.alpha = 1f;
        }

        if (_pointSelectedMarker is RectTransform markerRect && _pointSelectedMarkerSize != Vector2.zero)
        {
            markerRect.sizeDelta = _pointSelectedMarkerSize;
        }
    }
}
