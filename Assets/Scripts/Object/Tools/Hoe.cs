using System.Collections;
using UnityEngine;

public class Hoe : ItemObject
{
    [SerializeField] private GameObject SoilPrefab;

    [Header("Soil Placement")]
    [SerializeField] private Vector3 soilObstacleCheckHalfExtents = new Vector3(0.49f, 0.3f, 0.49f);
    [SerializeField, Range(0f, 60f)] private float maximumTerrainSlope = 15f;
    [SerializeField, Min(0f)] private float maximumTerrainHeightDifference = 0.15f;
    [SerializeField, Min(0.1f)] private float terrainProbeHeight = 1f;

    private readonly Collider[] _soilPlacementHits = new Collider[32];

    [Header("Hoe Animation By Code")]
    [SerializeField, Min(0.01f)] private float windUpDuration = 0.14f;
    [SerializeField, Min(0.01f)] private float strikeDuration = 0.12f;
    [SerializeField, Min(0.01f)] private float recoverDuration = 0.16f;
    [SerializeField] private Vector3 windUpLocalOffset = new Vector3(0.05f, 0.04f, -0.06f);
    [SerializeField] private Vector3 strikeLocalOffset = new Vector3(-0.02f, -0.08f, 0.12f);
    [SerializeField] private Vector3 windUpLocalRotation = new Vector3(-35f, 10f, 18f);
    [SerializeField] private Vector3 strikeLocalRotation = new Vector3(58f, -8f, -12f);

    private PlayerInputHandler _playerInput;
    private Coroutine _hoeRoutine;
    private Vector3 _restLocalPosition;
    private Quaternion _restLocalRotation;
    private bool _hasRestTransform;

    protected override void OnEnable()
    {
        base.OnEnable();
        _restLocalPosition = transform.localPosition;
        _restLocalRotation = transform.localRotation;
        _hasRestTransform = true;
    }

    protected override void LeftClickBehaviour()
    {
        if (_hoeRoutine != null)
        {
            return;
        }

        if(Cursor.lockState != CursorLockMode.Locked) return;

        if (SoilPrefab == null)
        {
            return;
        }

        if (!CanPlaceSoilAt(interactPos))
        {
            return;
        }

        _hoeRoutine = StartCoroutine(HoeSequence(interactPos));
    }

    protected override void OnDisable()
    {
        if (_hoeRoutine != null)
        {
            StopCoroutine(_hoeRoutine);
            _hoeRoutine = null;
        }

        SetPlayerInputLocked(false);
        RestoreHoeTransform();
        base.OnDisable();
    }

    private IEnumerator HoeSequence(Vector3 soilPosition)
    {
        SetPlayerInputLocked(true);

        Vector3 restPosition = transform.localPosition;
        Quaternion restRotation = transform.localRotation;
        Vector3 windUpPosition = restPosition + windUpLocalOffset;
        Quaternion windUpRotation = restRotation * Quaternion.Euler(windUpLocalRotation);
        Vector3 strikePosition = restPosition + strikeLocalOffset;
        Quaternion strikeRotation = restRotation * Quaternion.Euler(strikeLocalRotation);

        yield return MoveHoe(restPosition, restRotation, windUpPosition, windUpRotation, windUpDuration);
        yield return MoveHoe(windUpPosition, windUpRotation, strikePosition, strikeRotation, strikeDuration);

        if (CanPlaceSoilAt(soilPosition))
        {
            PlaceSoil(soilPosition);
        }

        yield return MoveHoe(strikePosition, strikeRotation, restPosition, restRotation, recoverDuration);

        SetPlayerInputLocked(false);
        _hoeRoutine = null;
    }

    private IEnumerator MoveHoe(
        Vector3 fromPosition,
        Quaternion fromRotation,
        Vector3 toPosition,
        Quaternion toRotation,
        float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.localPosition = Vector3.LerpUnclamped(fromPosition, toPosition, progress);
            transform.localRotation = Quaternion.SlerpUnclamped(fromRotation, toRotation, progress);
            yield return null;
        }

        transform.localPosition = toPosition;
        transform.localRotation = toRotation;
    }

    private void PlaceSoil(Vector3 soilPosition)
    {
        GameObject soil = PoolManager.Instance.Get(SoilPrefab);
        soil.transform.position = soilPosition;
        soil.SetActive(true);
    }

    private bool CanPlaceSoilAt(Vector3 soilPosition)
    {
        if (!IsFinite(soilPosition))
        {
            return false;
        }

        if (!IsTerrainSuitable(soilPosition))
        {
            return false;
        }

        Vector3 checkCenter = soilPosition + Vector3.up * soilObstacleCheckHalfExtents.y;
        int hitCount = Physics.OverlapBoxNonAlloc(
            checkCenter,
            soilObstacleCheckHalfExtents,
            _soilPlacementHits,
            Quaternion.identity,
            ~0,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider candidate = _soilPlacementHits[i];
            if (candidate != null && candidate.GetComponentInParent<SaveableObject>() != null)
            {
                return false;
            }
        }

        return true;
    }

    private bool IsTerrainSuitable(Vector3 soilPosition)
    {
        float lowestPoint = float.PositiveInfinity;
        float highestPoint = float.NegativeInfinity;
        float rayDistance = terrainProbeHeight * 2f;

        // Sample the centre, edges and corners so a small flat point cannot hide a slope or bump.
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                Vector3 rayOrigin = new Vector3(
                    soilPosition.x + soilObstacleCheckHalfExtents.x * x,
                    soilPosition.y + terrainProbeHeight,
                    soilPosition.z + soilObstacleCheckHalfExtents.z * z);

                if (!Physics.Raycast(
                        rayOrigin,
                        Vector3.down,
                        out RaycastHit terrainHit,
                        rayDistance,
                        interactLayerMask,
                        QueryTriggerInteraction.Ignore))
                {
                    return false;
                }

                if (Vector3.Angle(terrainHit.normal, Vector3.up) > maximumTerrainSlope)
                {
                    return false;
                }

                lowestPoint = Mathf.Min(lowestPoint, terrainHit.point.y);
                highestPoint = Mathf.Max(highestPoint, terrainHit.point.y);
            }
        }

        return highestPoint - lowestPoint <= maximumTerrainHeightDifference;
    }

    private static bool IsFinite(Vector3 position)
    {
        return !float.IsNaN(position.x) && !float.IsInfinity(position.x)
            && !float.IsNaN(position.y) && !float.IsInfinity(position.y)
            && !float.IsNaN(position.z) && !float.IsInfinity(position.z);
    }

    private void SetPlayerInputLocked(bool locked)
    {
        if (_playerInput == null)
        {
            _playerInput = FindFirstObjectByType<PlayerInputHandler>();
        }

        if (_playerInput != null)
        {
            _playerInput.SetGameplayInputLocked(locked);
        }
    }

    private void RestoreHoeTransform()
    {
        if (!_hasRestTransform)
        {
            return;
        }

        transform.localPosition = _restLocalPosition;
        transform.localRotation = _restLocalRotation;
    }
}
