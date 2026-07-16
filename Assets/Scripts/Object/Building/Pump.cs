using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Pump : SaveableObject, IInteractable, IPowerConsumer, IPlacementValidator, IPlacementOverlapFilter
{
    [System.Serializable]
    private class PumpState
    {
        public List<string> sprinklerObjectIDs = new List<string>();
    }

    [Header("Water intake")]
    [SerializeField] private Transform _pipeHead;
    [SerializeField, Min(0.05f)] private float _waterCheckDistance = 5f;
    [SerializeField] private LayerMask _waterLayer;

    [Header("Power and connections")]
    [SerializeField, Min(0f)] private float _powerCost = 5f;
    [SerializeField, Range(1, 2)] private int _maximumSprinklers = 2;
    [SerializeField] private Transform _connectionPoint;
    [SerializeField] private Material _connectionMaterial;
    [SerializeField, Min(0.005f)] private float _connectionWidth = 0.08f;

    private readonly List<Sprinkler> _sprinklers = new List<Sprinkler>();
    private readonly List<LineRenderer> _lines = new List<LineRenderer>();
    private readonly RaycastHit[] _waterCheckHits = new RaycastHit[32];
    private bool _powerRegistered;
    private bool _showConnections;

    public static Pump PendingConnection { get; private set; }
    public string InteractMessage => "Connect water pump";
    public float PowerConsumptionRate => _powerCost;
    public bool IsOperating => !IsPreviewObject && HasWaterSource && GameManager.Instance != null
                               && GameManager.Instance.IsPowerConsumerActive(this);
    public bool HasWaterSource => CheckForWater();

    protected override void OnEnable()
    {
        base.OnEnable();
        ObserverPattern.Observer.AddListener(EvenID.ConnectModeVisualChanged, OnConnectVisualChanged);
        StartCoroutine(RegisterNextFrame());
    }

    private void OnDisable()
    {
        ObserverPattern.Observer.RemoveListener(EvenID.ConnectModeVisualChanged, OnConnectVisualChanged);
        if (PendingConnection == this) PendingConnection = null;
        UnregisterPower();
        for (int i = _sprinklers.Count - 1; i >= 0; i--)
            if (_sprinklers[i] != null) _sprinklers[i].Disconnect(this);
        _sprinklers.Clear();
        SetLinesVisible(false);
    }

    private IEnumerator RegisterNextFrame()
    {
        yield return null;
        if (!IsPreviewObject && !_powerRegistered && GameManager.Instance != null)
        {
            GameManager.Instance.RegisterPowerConsumer(this);
            _powerRegistered = true;
        }
    }

    private void UnregisterPower()
    {
        if (_powerRegistered && GameManager.Instance != null) GameManager.Instance.UnregisterPowerConsumer(this);
        _powerRegistered = false;
    }

    public void TakeAction()
    {
        if (!Hand.IsConnectMode || IsPreviewObject) return;
        PendingConnection = PendingConnection == this ? null : this;
        ObserverPattern.Observer.PostEvent(EvenID.ConnectModeVisualChanged, true);
    }

    public bool TryConnect(Sprinkler sprinkler)
    {
        RemoveMissingConnections();
        if (sprinkler == null || _sprinklers.Contains(sprinkler) || _sprinklers.Count >= _maximumSprinklers) return false;
        if (!sprinkler.Connect(this)) return false;
        _sprinklers.Add(sprinkler);
        RefreshLines();
        return true;
    }

    public void Disconnect(Sprinkler sprinkler)
    {
        _sprinklers.Remove(sprinkler);
        RefreshLines();
    }

    public static void ClearPending() => PendingConnection = null;
    public bool IsPlacementValid() => CheckForWater();
    public bool CanOverlap(Collider other) => other != null && IsLayerInMask(other.gameObject.layer, _waterLayer);

    public override SaveableObjectData GetSaveData()
    {
        RemoveMissingConnections();
        PumpState state = new PumpState();
        foreach (Sprinkler sprinkler in _sprinklers) state.sprinklerObjectIDs.Add(sprinkler.GetObjectID());
        return new SaveableObjectData(
            GetObjectID(), GetObjectType(), null, transform.position, transform.rotation, JsonUtility.ToJson(state));
    }

    public override void LoadFromSaveData(SaveableObjectData data, InventoryItem inventoryItem)
    {
        base.LoadFromSaveData(data, inventoryItem);
        if (string.IsNullOrEmpty(data.stateData)) return;
        PumpState state = JsonUtility.FromJson<PumpState>(data.stateData);
        if (state != null && state.sprinklerObjectIDs != null) StartCoroutine(RestoreConnections(state.sprinklerObjectIDs));
    }

    private IEnumerator RestoreConnections(List<string> sprinklerIDs)
    {
        float timeout = Time.realtimeSinceStartup + 3f;
        while (sprinklerIDs.Count > 0 && Time.realtimeSinceStartup < timeout)
        {
            yield return null;
            Sprinkler[] sprinklers = FindObjectsByType<Sprinkler>(FindObjectsSortMode.None);
            for (int i = sprinklerIDs.Count - 1; i >= 0; i--)
            {
                string targetID = sprinklerIDs[i];
                for (int j = 0; j < sprinklers.Length; j++)
                {
                    if (sprinklers[j] != null && sprinklers[j].GetObjectID() == targetID && TryConnect(sprinklers[j]))
                    {
                        sprinklerIDs.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }

    private bool CheckForWater()
    {
        if (_pipeHead == null || _waterLayer.value == 0) return false;

        float checkDistance = Mathf.Max(0.05f, _waterCheckDistance);
        Vector3 rayOrigin = _pipeHead.position + Vector3.up * checkDistance;
        int hitCount = Physics.RaycastNonAlloc(
            rayOrigin,
            Vector3.down,
            _waterCheckHits,
            checkDistance,
            ~0,
            QueryTriggerInteraction.Collide);

        Collider firstExternalCollider = null;
        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = _waterCheckHits[i].collider;
            if (hitCollider == null || hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform))
                continue;

            if (_waterCheckHits[i].distance < nearestDistance)
            {
                nearestDistance = _waterCheckHits[i].distance;
                firstExternalCollider = hitCollider;
            }
        }

        // Terrain or any other collider above the water rejects placement.
        return firstExternalCollider != null && IsLayerInMask(firstExternalCollider.gameObject.layer, _waterLayer);
    }

    private static bool IsLayerInMask(int layer, LayerMask mask) => (mask.value & (1 << layer)) != 0;

    private void OnConnectVisualChanged(object[] data)
    {
        _showConnections = data != null && data.Length > 0 && data[0] is bool value && value;
        if (!_showConnections && PendingConnection == this) PendingConnection = null;
        RefreshLines();
    }

    private void LateUpdate()
    {
        if (_showConnections) RefreshLines();
    }

    private void RemoveMissingConnections() => _sprinklers.RemoveAll(item => item == null);

    private void RefreshLines()
    {
        RemoveMissingConnections();
        bool drawingPending = _showConnections && PendingConnection == this && Hand.Instance != null;
        int requiredLineCount = _sprinklers.Count + (drawingPending ? 1 : 0);
        while (_lines.Count < requiredLineCount) _lines.Add(CreateLine());

        Vector3 start = _connectionPoint != null ? _connectionPoint.position : transform.position + Vector3.up;
        for (int i = 0; i < _lines.Count; i++)
        {
            bool connectedLine = _showConnections && i < _sprinklers.Count;
            bool pendingLine = drawingPending && i == _sprinklers.Count;
            bool visible = connectedLine || pendingLine;
            _lines[i].enabled = visible;
            if (!visible) continue;

            _lines[i].SetPosition(0, start);
            if (connectedLine)
            {
                _lines[i].SetPosition(1, _sprinklers[i].ConnectionPosition);
            }
            else
            {
                Vector3 end = Hand.Instance.transform.position + Vector3.up * 0.5f;
                end.y = start.y;
                _lines[i].SetPosition(1, end);
            }
        }
    }

    private LineRenderer CreateLine()
    {
        GameObject lineObject = new GameObject("Water Connection");
        lineObject.transform.SetParent(transform, false);
        int connectLayer = LayerMask.NameToLayer("ConnectMode");
        if (connectLayer >= 0) lineObject.layer = connectLayer;
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startWidth = line.endWidth = _connectionWidth;
        if (_connectionMaterial != null) line.sharedMaterial = _connectionMaterial;
        line.startColor = line.endColor = new Color(0.1f, 0.7f, 1f, 0.9f);
        line.textureMode = LineTextureMode.Tile;
        return line;
    }

    private void SetLinesVisible(bool visible)
    {
        foreach (LineRenderer line in _lines) if (line != null) line.enabled = visible;
    }
}
