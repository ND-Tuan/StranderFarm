using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Optional extra placement rule supplied by a preview object.</summary>
public interface IPlacementValidator
{
    bool IsPlacementValid();
}

/// <summary>Allows a preview to ignore specific overlaps such as a pump pipe touching water.</summary>
public interface IPlacementOverlapFilter
{
    bool CanOverlap(Collider other);
}

public class PlayerInteract : MonoBehaviour
{
    [SerializeField] private float interactRange = 5f;

    [SerializeField] private Camera mainCamera;
    [SerializeField] private Grid grid;

    [Header ("Preview")]
    [SerializeField] private Material validMaterial;
    [SerializeField] private Material invalidMaterial;
    [SerializeField] private LayerMask TerrainLayerMask;
    [SerializeField] private LayerMask placementObstacleLayerMask = ~0;
    [SerializeField, Range(0.8f, 1f)] private float _placementBoundsScale = 0.95f;

    [Header("Terrain Placement")]
    [SerializeField, Range(0f, 60f)] private float _maximumTerrainSlope = 15f;
    [SerializeField, Min(0f)] private float _maximumTerrainHeightDifference = 0.35f;
    [SerializeField, Min(0.1f)] private float _terrainProbePadding = 1f;

    public GameObject _previewObject;
    private GameObject _currentPreview;
    private GameObject _currentPreviewPrefab;
    public List<MeshRenderer> _previewMeshRenderers = new List<MeshRenderer>();
    private Collider _previewCollider;
    private readonly List<Collider> _previewColliders = new List<Collider>();
    private readonly RaycastHit[] _raycastHits = new RaycastHit[32];
    private readonly Collider[] _placementHits = new Collider[64];
    private Vector3 _mousePos;
    private Material _originalMaterial;
    private bool _hasAppliedPreviewValidity;
    private bool _lastAppliedPreviewValidity;
    public bool _isValid { get; private set; } = false;

   

    public static PlayerInteract Instance { get; private set; }


    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    

    public Vector3 GetSelectedGridPosition(LayerMask interactLayerMask, Mesh PreviewMesh = null)
    {
        Camera gameplayCamera = GetGameplayCamera();
        if (gameplayCamera == null) return Vector3.negativeInfinity;
        _mousePos = Input.mousePosition;
        _mousePos.z = gameplayCamera.nearClipPlane;

        Ray ray = gameplayCamera.ScreenPointToRay(_mousePos);
        int hitCount = Physics.RaycastNonAlloc(ray, _raycastHits, interactRange, ~0, QueryTriggerInteraction.Ignore);

        if (hitCount > 0)
        {
            Array.Sort(_raycastHits, 0, hitCount, RaycastHitDistanceComparer.Instance);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _raycastHits[i];
                if (ShouldIgnoreLineOfSightHit(hit.collider))
                {
                    continue;
                }

                if (IsLayerInMask(hit.collider.gameObject.layer, interactLayerMask))
                {
                    Vector3Int cellPosition = grid.WorldToCell(hit.point);
                    Vector3 cellCenter = grid.GetCellCenterWorld(cellPosition);
                    cellCenter.y = hit.point.y;
                    
                    if (_previewObject.activeInHierarchy)
                    {
                        _previewObject.transform.position = cellCenter;

                    }

                    return cellCenter;
                }

                break;
            }
        }

        if (_previewObject.activeInHierarchy )
        {
            _previewObject.transform.position = new Vector3(0, -10, 0);
        
        }

        return Vector3.negativeInfinity; // Return an invalid position if no valid hit is detected
    }

    private static bool IsLayerInMask(int layer, LayerMask layerMask)
    {
        return (layerMask.value & (1 << layer)) != 0;
    }

    private bool ShouldIgnoreLineOfSightHit(Collider candidate)
    {
        if (candidate == null)
        {
            return true;
        }

        Transform candidateTransform = candidate.transform;

        if (_previewObject != null
            && (candidateTransform == _previewObject.transform
                || candidateTransform.IsChildOf(_previewObject.transform)))
        {
            return true;
        }

        if (_currentPreview != null
            && (candidateTransform == _currentPreview.transform
                || candidateTransform.IsChildOf(_currentPreview.transform)))
        {
            return true;
        }

        return candidateTransform == transform
               || candidateTransform.IsChildOf(transform)
               || candidate.GetComponentInParent<PlayerCharacterController>() != null
               || candidate.GetComponentInParent<ItemObject>() != null;
    }

    public bool TryGetInteractable(LayerMask interactLayerMask, out IInteractable interactable)
    {
        interactable = null;

        Camera gameplayCamera = GetGameplayCamera();
        if (gameplayCamera == null)
        {
            return false;
        }

        Ray ray = gameplayCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayerMask))
        {
            return false;
        }

        interactable = hit.collider.GetComponentInParent<IInteractable>();
        return interactable != null;
    }

    private Camera GetGameplayCamera()
    {
        return GameManager.Instance != null && GameManager.Instance.MainCamera != null
            ? GameManager.Instance.MainCamera
            : mainCamera;
    }


    public void SetPreviewMesh(GameObject gameObject)
    {

        _currentPreview = PoolManager.Instance.Get(gameObject);
        _currentPreviewPrefab = gameObject;

        SaveableObject saveableObj = _currentPreview.GetComponent<SaveableObject>();

        if (saveableObj != null)
        {
            saveableObj.SetPreviewMode(true);
        }

        _currentPreview.SetActive(true);
        _currentPreview.transform.SetParent(_previewObject.transform);
        _currentPreview.transform.localPosition = Vector3.zero;
        _currentPreview.transform.localRotation = Quaternion.identity;

        
        _previewObject.SetActive(true);

        _previewMeshRenderers.Clear();
        _previewMeshRenderers.AddRange(_currentPreview.GetComponentsInChildren<MeshRenderer>());
        _originalMaterial = _previewMeshRenderers[0].material;
        _previewCollider = _currentPreview.GetComponent<Collider>();
        _previewColliders.Clear();
        _previewColliders.AddRange(_currentPreview.GetComponentsInChildren<Collider>());
        _hasAppliedPreviewValidity = false;


        
    }

    public void SetPreviewRotation(Quaternion rotation)
    {
        if (_previewObject != null && _previewObject.activeInHierarchy)
        {
            _previewObject.transform.rotation = rotation;
        }
    }

    public void UpdateMesh()
    {
        if(_previewObject.activeInHierarchy == false) return;

        if (_currentPreview == null) return;

        if (!TryGetPreviewBounds(out Bounds previewBounds)) return;

        int overlapCount = Physics.OverlapBoxNonAlloc(
            previewBounds.center,
            previewBounds.extents * _placementBoundsScale,
            _placementHits,
            _currentPreview.transform.rotation,
            placementObstacleLayerMask,
            QueryTriggerInteraction.Ignore
        );

        _isValid = IsTerrainSuitable(previewBounds);
        if (_isValid)
        {
            IPlacementValidator[] validators = _currentPreview.GetComponentsInChildren<IPlacementValidator>(true);
            for (int i = 0; i < validators.Length; i++)
            {
                if (!validators[i].IsPlacementValid())
                {
                    _isValid = false;
                    break;
                }
            }
        }
        for (int i = 0; i < overlapCount; i++)
        {
            Collider overlappingCollider = _placementHits[i];
            if (IsPlacementObstacle(overlappingCollider))
            {
                _isValid = false;
                break;
            }
        }

        if (_previewMeshRenderers.Count > 0
            && (!_hasAppliedPreviewValidity || _lastAppliedPreviewValidity != _isValid))
        {
            foreach (MeshRenderer meshRenderer in _previewMeshRenderers)
            {
                meshRenderer.material = _isValid ? validMaterial : invalidMaterial;
            }

            _hasAppliedPreviewValidity = true;
            _lastAppliedPreviewValidity = _isValid;
        }
        
    }

    public bool ValidatePlacement(Vector3 position, Quaternion rotation)
    {
        if (_previewObject == null || !_previewObject.activeInHierarchy)
        {
            return false;
        }

        _previewObject.transform.SetPositionAndRotation(position, rotation);
        UpdateMesh();
        return _isValid;
    }

    private bool IsTerrainSuitable(Bounds previewBounds)
    {
        float footprintX = previewBounds.extents.x * _placementBoundsScale;
        float footprintZ = previewBounds.extents.z * _placementBoundsScale;
        float rayStartY = previewBounds.max.y + _terrainProbePadding;
        float rayDistance = previewBounds.size.y + _terrainProbePadding * 2f;
        float lowestPoint = float.PositiveInfinity;
        float highestPoint = float.NegativeInfinity;

        // Sample the centre, edges and corners of the building footprint.
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                Vector3 rayOrigin = new Vector3(
                    previewBounds.center.x + footprintX * x,
                    rayStartY,
                    previewBounds.center.z + footprintZ * z
                );

                if (!Physics.Raycast(
                        rayOrigin,
                        Vector3.down,
                        out RaycastHit terrainHit,
                        rayDistance,
                        TerrainLayerMask,
                        QueryTriggerInteraction.Ignore))
                {
                    return false;
                }

                if (Vector3.Angle(terrainHit.normal, Vector3.up) > _maximumTerrainSlope)
                {
                    return false;
                }

                lowestPoint = Mathf.Min(lowestPoint, terrainHit.point.y);
                highestPoint = Mathf.Max(highestPoint, terrainHit.point.y);
            }
        }

        return highestPoint - lowestPoint <= _maximumTerrainHeightDifference;
    }

    private bool TryGetPreviewBounds(out Bounds previewBounds)
    {
        previewBounds = default;
        bool hasBounds = false;

        foreach (Collider previewCollider in _previewColliders)
        {
            if (previewCollider == null || !previewCollider.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                previewBounds = previewCollider.bounds;
                hasBounds = true;
            }
            else
            {
                previewBounds.Encapsulate(previewCollider.bounds);
            }
        }

        if (hasBounds)
        {
            return true;
        }

        foreach (MeshRenderer meshRenderer in _previewMeshRenderers)
        {
            if (meshRenderer == null || !meshRenderer.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                previewBounds = meshRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                previewBounds.Encapsulate(meshRenderer.bounds);
            }
        }

        return hasBounds;
    }

    private bool IsPlacementObstacle(Collider candidate)
    {
        if (candidate == null)
        {
            return false;
        }

        Transform candidateTransform = candidate.transform;

        // Ignore every collider belonging to the preview itself.
        if (_currentPreview != null
            && (candidateTransform == _currentPreview.transform
                || candidateTransform.IsChildOf(_currentPreview.transform)))
        {
            return false;
        }

        if (_currentPreview != null)
        {
            IPlacementOverlapFilter[] filters = _currentPreview.GetComponentsInChildren<IPlacementOverlapFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].CanOverlap(candidate)) return false;
            }
        }

        // The player must stand near the preview to place it, so player colliders cannot block placement.
        if (candidateTransform == transform
            || candidateTransform.IsChildOf(transform)
            || candidate.GetComponentInParent<PlayerCharacterController>() != null)
        {
            return false;
        }
        return true;
    }

    public void ClearPreview()
    {
        if (_previewObject.activeInHierarchy == false) return;
        if (_currentPreview != null)
        {
            foreach (MeshRenderer meshRenderer in _previewMeshRenderers)
            {
                meshRenderer.material = _originalMaterial;
            }

            _currentPreview.SetActive(false);
            _currentPreview.transform.SetParent(null);

            _currentPreview = null;
            _previewMeshRenderers.Clear();
            _previewColliders.Clear();
            _previewCollider = null;
            _hasAppliedPreviewValidity = false;


        }
    }

    
    private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();

        public int Compare(RaycastHit left, RaycastHit right)
        {
            return left.distance.CompareTo(right.distance);
        }
    }
}
