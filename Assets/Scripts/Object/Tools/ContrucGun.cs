using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class ContrucGun : ItemObject
{
    [SerializeField] private GameObject BuildingPrefab;

    [Header("Construction Animation")]
    [SerializeField, FormerlySerializedAs("laserMuzzle")]
    private Transform beamStartPoint;
    [SerializeField, Min(0.05f)] private float extendDuration = 0.2f;
    [SerializeField, Min(0.05f)] private float scanDuration = 1.2f;
    [SerializeField, Min(0.05f)] private float retractDuration = 0.2f;
    [SerializeField, Min(0f)] private float extendDistance = 0.18f;
    [SerializeField, Min(1)] private int beamCount = 10;
    [SerializeField, Min(0.01f)] private float scanRadius = 0.65f;
    [SerializeField, Min(0f)] private float scanHeight = 0.35f;
    [SerializeField, Min(0f)] private float scanRevolutions = 3f;
    [SerializeField, Min(0.001f)] private float beamWidth = 0.025f;
    [SerializeField] private Color beamColor = new Color(0.1f, 0.85f, 1f, 0.9f);
    [SerializeField] private Material beamMaterial;

    private readonly List<LineRenderer> _beams = new List<LineRenderer>();
    private PlayerInputHandler _playerInput;
    private Coroutine _constructionRoutine;
    private Vector3 _restLocalPosition;
    private bool _hasRestLocalPosition;
    private Material _runtimeBeamMaterial;
    private int _buildRotationIndex;

    protected override void Update()
    {
        base.Update();

        if (_constructionRoutine == null)
        {
            HandleBuildRotationInput();
            PlayerInteract.Instance.SetPreviewRotation(GetBuildRotation());
            PlayerInteract.Instance.UpdateMesh();
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _buildRotationIndex = 0;

        if (beamStartPoint == null)
        {
            beamStartPoint = transform.Find("Point");
        }

        if (BuildingPrefab != null)
        {
            PlayerInteract.Instance.SetPreviewMesh(BuildingPrefab);
            PlayerInteract.Instance.SetPreviewRotation(GetBuildRotation());
        }

        _restLocalPosition = transform.localPosition;
        _hasRestLocalPosition = true;
    }

    protected override void LeftClickBehaviour()
    {
        if (_constructionRoutine != null)
        {
            return;
        }

        if (float.IsNegativeInfinity(interactPos.x) &&
            float.IsNegativeInfinity(interactPos.y) &&
            float.IsNegativeInfinity(interactPos.z))
        {
            return;
        }

        if(Cursor.lockState != CursorLockMode.Locked)  return;
        
        
        if (BuildingPrefab != null && PlayerInteract.Instance._isValid)
        {
            _constructionRoutine = StartCoroutine(ConstructionSequence(interactPos, GetBuildRotation()));
        }
    }

    protected override void OnDisable()
    {
        if (_constructionRoutine != null)
        {
            StopCoroutine(_constructionRoutine);
            _constructionRoutine = null;
        }

        SetBeamsActive(false);
        SetPlayerInputLocked(false);

        if (_hasRestLocalPosition)
        {
            transform.localPosition = _restLocalPosition;
        }

        base.OnDisable();
    }

    private void OnDestroy()
    {
        if (_runtimeBeamMaterial != null)
        {
            Destroy(_runtimeBeamMaterial);
        }
    }

    private IEnumerator ConstructionSequence(Vector3 buildPosition, Quaternion buildRotation)
    {
        SetPlayerInputLocked(true);
        EnsureBeamsCreated();

        Vector3 startPosition = transform.localPosition;
        Vector3 extendedPosition = startPosition + Vector3.forward * extendDistance;

        yield return MoveGun(startPosition, extendedPosition, extendDuration);

        SetBeamsActive(true);
        float elapsed = 0f;
        while (elapsed < scanDuration)
        {
            elapsed += Time.deltaTime;
            UpdateBeamCone(buildPosition, Mathf.Clamp01(elapsed / scanDuration));
            yield return null;
        }

        // Revalidate after the construction animation in case the placement became blocked.
        if (PlayerInteract.Instance.ValidatePlacement(buildPosition, buildRotation))
        {
            PlaceBuilding(buildPosition, buildRotation);
        }
        SetBeamsActive(false);

        yield return MoveGun(extendedPosition, startPosition, retractDuration);

        SetPlayerInputLocked(false);
        _constructionRoutine = null;
    }

    private IEnumerator MoveGun(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.localPosition = Vector3.LerpUnclamped(from, to, progress);
            yield return null;
        }

        transform.localPosition = to;
    }

    private void EnsureBeamsCreated()
    {
        while (_beams.Count < beamCount)
        {
            GameObject beamObject = new GameObject($"Construction Beam {_beams.Count + 1}");
            beamObject.transform.SetParent(transform, false);

            LineRenderer beam = beamObject.AddComponent<LineRenderer>();
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.startWidth = beamWidth;
            beam.endWidth = beamWidth * 0.35f;
            beam.startColor = beamColor;
            beam.endColor = new Color(beamColor.r, beamColor.g, beamColor.b, 0.15f);

            if (beamMaterial != null)
            {
                beam.sharedMaterial = beamMaterial;
            }
            else
            {
                beam.sharedMaterial = GetRuntimeBeamMaterial();
            }

            _beams.Add(beam);
        }

        for (int i = 0; i < _beams.Count; i++)
        {
            _beams[i].gameObject.SetActive(i < beamCount);
        }
    }

    private Material GetRuntimeBeamMaterial()
    {
        if (_runtimeBeamMaterial != null)
        {
            return _runtimeBeamMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            _runtimeBeamMaterial = new Material(shader)
            {
                name = "Runtime Construction Beam Material"
            };
        }

        return _runtimeBeamMaterial;
    }

    private void UpdateBeamCone(Vector3 buildPosition, float progress)
    {
        if (beamStartPoint == null)
        {
            Debug.LogWarning($"{name} requires a child Point as the construction beam origin.", this);
            SetBeamsActive(false);
            return;
        }

        Vector3 origin = beamStartPoint.position;
        float sweepAngle = progress * scanRevolutions * 360f;
        float radiusPulse = Mathf.Lerp(0.25f, 1f, Mathf.PingPong(progress * 2f, 1f));

        for (int i = 0; i < beamCount; i++)
        {
            float angle = sweepAngle + (360f * i / beamCount);
            float radians = angle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) *
                             scanRadius * radiusPulse;
            offset.y = Mathf.Sin(radians * 2f + progress * Mathf.PI * 4f) * scanHeight;

            _beams[i].SetPosition(0, origin);
            _beams[i].SetPosition(1, buildPosition + offset);
        }
    }

    private void SetBeamsActive(bool active)
    {
        for (int i = 0; i < _beams.Count; i++)
        {
            LineRenderer beam = _beams[i];
            if (beam != null)
            {
                beam.gameObject.SetActive(active && i < beamCount);
            }
        }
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

    private void HandleBuildRotationInput()
    {
        if (Cursor.lockState != CursorLockMode.Locked || !Input.GetKeyDown(KeyCode.R))
        {
            return;
        }

        _buildRotationIndex = (_buildRotationIndex + 1) % 4;
    }

    private Quaternion GetBuildRotation()
    {
        return Quaternion.Euler(0f, _buildRotationIndex * 90f, 0f);
    }

    private void PlaceBuilding(Vector3 buildPosition, Quaternion buildRotation)
    {
        GameObject building = PoolManager.Instance.Get(BuildingPrefab);
        SaveableObject saveableObj = building.GetComponent<SaveableObject>();

        if (saveableObj != null)
        {
            saveableObj.SetPreviewMode(false);
        }

        building.transform.SetPositionAndRotation(buildPosition, buildRotation);
        building.SetActive(true);
        InventoryController.Instance.UsingItem(1, inventoryCell);
    }
}
