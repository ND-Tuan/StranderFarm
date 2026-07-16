using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Note : Chest, IInteractable
{
    public enum NoteMode
    {
        Off,
        Import,
        Export
    }

    public const int LinkCount = 4;
    private const int DroneTransferCapacity = 4;

    [Tooltip("Order: Left, Right, Forward, Back (local directions).")]
    [SerializeField] private List<MeshRenderer> _LinkMeshRenderers = new List<MeshRenderer>();
    [SerializeField] private Material _ImportModeMaterial;
    [SerializeField] private Material _ExportModeMaterial;

    [SerializeField] private List<NoteMode> _noteModes = new List<NoteMode>();

    [SerializeField] private Chest OwnChest;
    [SerializeField] private List<Chest> ConnectedChests = new List<Chest>();
    [SerializeField, Min(0.05f)] private float _transferInterval = 0.5f;
    [SerializeField, Min(0.1f)] private float _connectionDistance = 1.5f;
    [SerializeField, Min(0.05f)] private float _connectionRadius = 0.55f;
    [SerializeField] private LayerMask _chestLayers = ~0;

    [Header("Directed drone link")]
    [SerializeField] private Note _droneOutput;
    [SerializeField] private GameObject _dronePrefab;
    [SerializeField] private Transform _droneDock;
    [SerializeField, Min(0.1f)] private float _droneFlightSpeed = 4f;
    [SerializeField, Min(0f)] private float _droneFlightHeight = 3f;
    [SerializeField, Min(0.1f)] private float _droneDispatchInterval = 0.75f;
    [SerializeField, Min(0.005f)] private float _networkLineWidth = 0.105f;
    [SerializeField] private Material _networkLineMaterial;
    [SerializeField] private Color _networkLineColor = new Color(0.1f, 0.65f, 1f, 0.9f);

    private static readonly Vector3[] LocalDirections =
    {
        Vector3.left, Vector3.right, Vector3.forward, Vector3.back
    };

    private Coroutine _transferRoutine;
    private bool _loadedLinkModes;
    private static Note _pendingConnectionSource;
    private LineRenderer _networkLine;
    private Coroutine _droneRoutine;
    private GameObject _activeDrone;
    private bool _showNetwork;
    private string _loadedDroneOutputID;
    private int _nextExportLinkIndex;

    public Chest Storage => OwnChest;
    public string InteractMessage => "Open transfer note";

    public override void SetPreviewMode(bool isPreview)
    {
        base.SetPreviewMode(isPreview);
        RefreshAllLinkVisuals();

        if (isPreview && _networkLine != null)
        {
            _networkLine.enabled = false;
        }
    }

    public void TakeAction()
    {
        if (Hand.IsConnectMode)
        {
            HandleConnectAction();
            return;
        }

        if (!Hand.IsInteractMode) return;
        if (OwnChest == null || OwnChest.IsPreviewObject || UIController.Instance == null)
        {
            return;
        }

        UIController.Instance.DisplayNoteScreen(this);
    }

    private void Awake()
    {
        OwnChest = this;
        InitializeLists();
        SetCapacity(8);
        RefreshAllLinkVisuals();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        InitializeLists();
        ObserverPattern.Observer.AddListener(EvenID.BuildingDemolished, OnBuildingDemolished);
        ObserverPattern.Observer.AddListener(EvenID.ConnectModeVisualChanged, OnConnectModeVisualChanged);
        _transferRoutine = StartCoroutine(InitializeAndTransfer());
        _droneRoutine = StartCoroutine(DispatchDroneTransfers());
    }

    private void OnDisable()
    {
        ObserverPattern.Observer.RemoveListener(EvenID.BuildingDemolished, OnBuildingDemolished);
        ObserverPattern.Observer.RemoveListener(EvenID.ConnectModeVisualChanged, OnConnectModeVisualChanged);

        DisconnectDroneLinks();

        if (_transferRoutine != null)
        {
            StopCoroutine(_transferRoutine);
            _transferRoutine = null;
        }
        if (_droneRoutine != null)
        {
            StopCoroutine(_droneRoutine);
            _droneRoutine = null;
        }
        ReturnActiveDrone();
    }

    private void DisconnectDroneLinks()
    {
        if (_pendingConnectionSource == this) _pendingConnectionSource = null;

        _droneOutput = null;
        _loadedDroneOutputID = null;
        UpdateNetworkLine();

        // A pooled Note keeps the same component instance. Remove links from
        // other Notes as well, otherwise they reconnect to this Note when that
        // pooled instance is enabled again.
        Note[] notes = FindObjectsByType<Note>(FindObjectsSortMode.None);
        for (int i = 0; i < notes.Length; i++)
        {
            Note note = notes[i];
            if (note != null && note != this && note._droneOutput == this)
            {
                note.SetDroneOutput(null);
            }
        }
    }

    private void OnBuildingDemolished(object[] data)
    {
        RefreshAdjacentChests();
    }

    private IEnumerator InitializeAndTransfer()
    {
        // Placement code activates pooled buildings after assigning their position.
        yield return null;
        if (_loadedLinkModes)
        {
            ConnectLoadedLinks();
            _loadedLinkModes = false;
        }
        else
        {
            AutoConnectAdjacentChests();
        }

        var wait = new WaitForSecondsRealtime(_transferInterval);
        while (true)
        {
            TransferTick();
            yield return wait;
        }
    }

    /// <summary>Finds adjacent chests and configures found ports as Export.</summary>
    public void AutoConnectAdjacentChests()
    {
        InitializeLists();
        for (int i = 0; i < LinkCount; i++)
        {
            Chest chest = FindChest(i);
            ConnectedChests[i] = chest;
            SetLinkMode(i, chest != null ? NoteMode.Export : NoteMode.Off);
        }
    }

    /// <summary>
    /// Rechecks all four sides while preserving modes of unchanged connections.
    /// Newly found chests default to Export; removed chests switch their port Off.
    /// </summary>
    public void RefreshAdjacentChests()
    {
        InitializeLists();
        for (int i = 0; i < LinkCount; i++)
        {
            Chest previous = ConnectedChests[i];
            Chest current = FindChest(i);

            if (current == previous)
            {
                continue;
            }

            ConnectedChests[i] = current;
            SetLinkMode(i, current != null ? NoteMode.Export : NoteMode.Off);
        }
    }

    public override SaveableObjectData GetSaveData()
    {
        var noteData = new NoteData(
            GetCells(),
            _noteModes,
            _droneOutput != null ? _droneOutput.GetObjectID() : null);
        return new SaveableObjectData(
            GetObjectID(),
            GetObjectType(),
            InventoryItem != null ? InventoryItem.itemName : null,
            transform.position,
            transform.rotation,
            JsonUtility.ToJson(noteData, true)
        );
    }

    public override void LoadFromSaveData(SaveableObjectData data, InventoryItem inventoryItem)
    {
        objectID = data.objectID;
        SetCapacity(6);

        NoteData noteData = string.IsNullOrEmpty(data.stateData)
            ? null
            : JsonUtility.FromJson<NoteData>(data.stateData);

        var loadedItems = new List<StorageItem>();
        if (noteData?.storageItems != null && GameManager.Instance != null)
        {
            var allItems = GameManager.Instance.GetAllInventoryItems();
            foreach (SerializedStorageItem serializedItem in noteData.storageItems)
            {
                InventoryItem foundItem = string.IsNullOrEmpty(serializedItem.itemName)
                    ? null
                    : allItems.FirstOrDefault(item => item.itemName == serializedItem.itemName);
                loadedItems.Add(new StorageItem
                {
                    item = foundItem,
                    itemsCount = foundItem != null ? serializedItem.itemsCount : 0
                });
            }
        }
        SaveItems(loadedItems);

        InitializeLists();
        if (noteData?.linkModes != null && noteData.linkModes.Length == LinkCount)
        {
            for (int i = 0; i < LinkCount; i++)
            {
                _noteModes[i] = (NoteMode)Mathf.Clamp(noteData.linkModes[i], 0, (int)NoteMode.Export);
            }
            _loadedLinkModes = true;
        }
        _loadedDroneOutputID = noteData?.droneOutputObjectID;
        _droneOutput = null;
        if (!string.IsNullOrEmpty(_loadedDroneOutputID))
        {
            StartCoroutine(ResolveLoadedDroneOutput());
        }
        RefreshAllLinkVisuals();
    }

    private void ConnectLoadedLinks()
    {
        for (int i = 0; i < LinkCount; i++)
        {
            ConnectedChests[i] = FindChest(i);
            if (ConnectedChests[i] == null)
            {
                _noteModes[i] = NoteMode.Off;
            }
            RefreshLinkVisual(i);
        }
    }

    public void SetLinkMode(int linkIndex, NoteMode mode)
    {
        ValidateLinkIndex(linkIndex);
        _noteModes[linkIndex] = mode;
        RefreshLinkVisual(linkIndex);
    }

    public void DisableLink(int linkIndex) => SetLinkMode(linkIndex, NoteMode.Off);

    public NoteMode GetLinkMode(int linkIndex)
    {
        ValidateLinkIndex(linkIndex);
        return _noteModes[linkIndex];
    }

    public Chest GetConnectedChest(int linkIndex)
    {
        ValidateLinkIndex(linkIndex);
        return ConnectedChests[linkIndex];
    }

    /// <summary>Manually assigns a chest. Passing null also switches the port off.</summary>
    public void SetConnectedChest(int linkIndex, Chest chest, NoteMode mode = NoteMode.Export)
    {
        ValidateLinkIndex(linkIndex);
        ConnectedChests[linkIndex] = chest == OwnChest ? null : chest;
        SetLinkMode(linkIndex, ConnectedChests[linkIndex] == null ? NoteMode.Off : mode);
    }

    public void RefreshLinkVisual(int linkIndex)
    {
        ValidateLinkIndex(linkIndex);
        if (linkIndex >= _LinkMeshRenderers.Count || _LinkMeshRenderers[linkIndex] == null)
        {
            return;
        }

        MeshRenderer renderer = _LinkMeshRenderers[linkIndex];
        NoteMode mode = _noteModes[linkIndex];
        renderer.enabled = !IsPreviewObject && mode != NoteMode.Off;

        if (mode == NoteMode.Import && _ImportModeMaterial != null)
        {
            renderer.sharedMaterial = _ImportModeMaterial;
        }
        else if (mode == NoteMode.Export && _ExportModeMaterial != null)
        {
            renderer.sharedMaterial = _ExportModeMaterial;
        }
    }

    public void RefreshAllLinkVisuals()
    {
        InitializeLists();
        for (int i = 0; i < LinkCount; i++)
        {
            RefreshLinkVisual(i);
        }
    }

    private void TransferTick()
    {
        if (OwnChest == null || OwnChest.IsPreviewObject)
        {
            return;
        }

        // Pull imports first so newly received items can be shared by the
        // export links during the same transfer tick.
        for (int i = 0; i < LinkCount; i++)
        {
            Chest connected = ConnectedChests[i];
            if (connected != null && _noteModes[i] == NoteMode.Import)
            {
                connected.TryTransferOneTo(OwnChest);
            }
        }

        // Start from a different export after each successful delivery. This
        // prevents the first export link from consuming every item when the
        // note receives fewer items per tick than it has outputs.
        bool foundFirstSuccessfulExport = false;
        int exportStartIndex = _nextExportLinkIndex;
        for (int offset = 0; offset < LinkCount; offset++)
        {
            int linkIndex = (exportStartIndex + offset) % LinkCount;
            Chest connected = ConnectedChests[linkIndex];
            if (connected == null || _noteModes[linkIndex] != NoteMode.Export)
            {
                continue;
            }

            if (OwnChest.TryTransferOneTo(connected) && !foundFirstSuccessfulExport)
            {
                _nextExportLinkIndex = (linkIndex + 1) % LinkCount;
                foundFirstSuccessfulExport = true;
            }
        }
    }

    private void HandleConnectAction()
    {
        if (OwnChest == null || OwnChest.IsPreviewObject) return;

        if (_pendingConnectionSource == null)
        {
            _pendingConnectionSource = this;
        }
        else if (_pendingConnectionSource == this)
        {
            _pendingConnectionSource = null;
        }
        else
        {
            _pendingConnectionSource.SetDroneOutput(this);
            _pendingConnectionSource = null;
        }

        ObserverPattern.Observer.PostEvent(EvenID.ConnectModeVisualChanged, true);
    }

    public void SetDroneOutput(Note destination)
    {
        _droneOutput = destination == this ? null : destination;
        UpdateNetworkLine();
    }

    private void OnConnectModeVisualChanged(object[] data)
    {
        _showNetwork = data != null && data.Length > 0 && data[0] is bool visible && visible;
        if (!_showNetwork && _pendingConnectionSource == this) _pendingConnectionSource = null;
        UpdateNetworkLine();
    }

    private void LateUpdate()
    {
        if (_showNetwork) UpdateNetworkLine();
    }

    private void UpdateNetworkLine()
    {
        bool drawingPending = _showNetwork && _pendingConnectionSource == this && Hand.Instance != null;
        bool drawingConnection = _showNetwork && _droneOutput != null && _droneOutput.isActiveAndEnabled;
        bool shouldDraw = drawingPending || drawingConnection;

        if (!shouldDraw)
        {
            if (_networkLine != null) _networkLine.enabled = false;
            return;
        }

        EnsureNetworkLine();
        _networkLine.enabled = true;
        Vector3 start = GetDockPosition();
        Vector3 end = drawingPending
            ? Hand.Instance.transform.position + Vector3.up * 0.5f
            : _droneOutput.GetDockPosition();
        if (drawingPending) end.y = start.y;
        _networkLine.SetPosition(0, start);
        _networkLine.SetPosition(1, end);
    }

    private void EnsureNetworkLine()
    {
        if (_networkLine != null) return;
        GameObject lineObject = new GameObject("Drone Output Link");
        lineObject.transform.SetParent(transform, false);
        int connectLayer = LayerMask.NameToLayer("ConnectMode");
        if (connectLayer >= 0) lineObject.layer = connectLayer;
        _networkLine = lineObject.AddComponent<LineRenderer>();
        _networkLine.useWorldSpace = true;
        _networkLine.positionCount = 2;
        _networkLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _networkLine.receiveShadows = false;
        _networkLine.startWidth = _networkLineWidth;
        _networkLine.endWidth = _networkLineWidth;
        _networkLine.textureMode = LineTextureMode.Tile;
        _networkLine.startColor = _networkLineColor;
        _networkLine.endColor = _networkLineColor;
        if (_networkLineMaterial != null) _networkLine.sharedMaterial = _networkLineMaterial;
    }

    private IEnumerator DispatchDroneTransfers()
    {
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(_droneDispatchInterval);
        while (true)
        {
            if (_activeDrone == null && _droneOutput != null && !IsPreviewObject && HasItemToTransfer())
            {
                yield return StartCoroutine(RunDroneTransfer(_droneOutput));
            }
            yield return wait;
        }
    }

    private bool HasItemToTransfer()
    {
        if (OwnChest == null) return false;
        List<StorageItem> items = OwnChest.GetCells();
        for (int i = 0; i < items.Count; i++)
        {
            StorageItem slot = items[i];
            if (slot != null && slot.item != null && slot.itemsCount > 0) return true;
        }
        return false;
    }

    private IEnumerator ResolveLoadedDroneOutput()
    {
        if (string.IsNullOrEmpty(_loadedDroneOutputID)) yield break;

        string targetID = _loadedDroneOutputID;
        float timeout = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < timeout)
        {
            // WorldStateManager creates objects before applying their saved IDs.
            yield return null;
            Note[] notes = FindObjectsByType<Note>(FindObjectsSortMode.None);
            for (int i = 0; i < notes.Length; i++)
            {
                Note candidate = notes[i];
                if (candidate != null && candidate != this && candidate.GetObjectID() == targetID)
                {
                    _droneOutput = candidate;
                    _loadedDroneOutputID = null;
                    UpdateNetworkLine();
                    yield break;
                }
            }
        }

        Debug.LogWarning($"[{name}] Could not restore drone link to Note ID {targetID}.", this);
        _loadedDroneOutputID = null;
    }

    private IEnumerator RunDroneTransfer(Note destination)
    {
        if (_dronePrefab == null || PoolManager.Instance == null || destination == null) yield break;
        _activeDrone = PoolManager.Instance.Get(_dronePrefab);
        if (_activeDrone == null) yield break;

        _activeDrone.transform.SetParent(null, true);
        _activeDrone.transform.position = GetDockPosition();
        _activeDrone.SetActive(true);
        Vector3 target = destination.GetDockPosition();
        Vector3 startCruise = _activeDrone.transform.position + Vector3.up * _droneFlightHeight;
        Vector3 endCruise = target + Vector3.up * _droneFlightHeight;
        yield return MoveDroneTo(startCruise);
        yield return MoveDroneTo(endCruise);
        yield return MoveDroneTo(target);

        if (_droneOutput == destination)
        {
            for (int i = 0; i < DroneTransferCapacity; i++)
            {
                if (!OwnChest.TryTransferOneTo(destination.OwnChest)) break;
            }
        }

        yield return MoveDroneTo(endCruise);
        yield return MoveDroneTo(startCruise);
        yield return MoveDroneTo(GetDockPosition());
        ReturnActiveDrone();
    }

    private IEnumerator MoveDroneTo(Vector3 target)
    {
        while (_activeDrone != null && (_activeDrone.transform.position - target).sqrMagnitude > 0.0025f)
        {
            _activeDrone.transform.position = Vector3.MoveTowards(
                _activeDrone.transform.position, target, _droneFlightSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    private Vector3 GetDockPosition() => _droneDock != null ? _droneDock.position : transform.position + Vector3.up;

    private void ReturnActiveDrone()
    {
        if (_activeDrone == null) return;
        _activeDrone.SetActive(false);
        _activeDrone = null;
    }

    private Chest FindChest(int linkIndex)
    {
        Vector3 direction = transform.TransformDirection(LocalDirections[linkIndex]);
        Vector3 center = transform.position + direction * _connectionDistance;
        Collider[] hits = Physics.OverlapSphere(center, _connectionRadius, _chestLayers, QueryTriggerInteraction.Collide);

        Chest nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (Collider hit in hits)
        {
            Chest chest = hit.GetComponentInParent<Chest>();
            if (chest == null || chest == OwnChest || chest.IsPreviewObject)
            {
                continue;
            }

            float distance = (chest.transform.position - center).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = chest;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private void InitializeLists()
    {
        while (_noteModes.Count < LinkCount) _noteModes.Add(NoteMode.Off);
        while (ConnectedChests.Count < LinkCount) ConnectedChests.Add(null);
        if (_noteModes.Count > LinkCount) _noteModes.RemoveRange(LinkCount, _noteModes.Count - LinkCount);
        if (ConnectedChests.Count > LinkCount) ConnectedChests.RemoveRange(LinkCount, ConnectedChests.Count - LinkCount);
    }

    private static void ValidateLinkIndex(int linkIndex)
    {
        if (linkIndex < 0 || linkIndex >= LinkCount)
        {
            throw new System.ArgumentOutOfRangeException(nameof(linkIndex), linkIndex, "Link index must be from 0 to 3.");
        }
    }

}
