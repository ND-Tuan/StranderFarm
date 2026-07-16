using System.Collections.Generic;
using UnityEngine;

public class Sprinkler : SaveableObject, IInteractable
{
    [Header("Irrigation")]
    [SerializeField, Min(0.1f)] private float _wateringRange = 5f;
    [SerializeField, Min(0f)] private float _growthSpeedBonusPercent = 25f;
    [SerializeField, Min(0.05f)] private float _scanInterval = 0.5f;
    [SerializeField] private LayerMask _soilLayers = ~0;
    [SerializeField] private ParticleSystem _waterParticles;
    [SerializeField] private Transform _connectionPoint;

    private readonly Collider[] _hits = new Collider[128];
    private readonly HashSet<Soild> _wateredSoils = new HashSet<Soild>();
    private Pump _pump;
    private OperationalRangePreview _rangePreview;
    private float _nextScanTime;

    public string InteractMessage => "Connect sprinkler";
    public Vector3 ConnectionPosition => _connectionPoint != null ? _connectionPoint.position : transform.position + Vector3.up;

    private void Awake()
    {
        _rangePreview = GetComponent<OperationalRangePreview>();
        if (_rangePreview == null) _rangePreview = gameObject.AddComponent<OperationalRangePreview>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        UpdatePreview();
        SetParticles(false);
    }

    private void OnDisable()
    {
        StopWateringAll();
        SetParticles(false);
        if (_pump != null)
        {
            Pump oldPump = _pump;
            _pump = null;
            oldPump.Disconnect(this);
        }
        if (_rangePreview != null) _rangePreview.SetPlacementPreview(false);
    }

    private void Update()
    {
        UpdatePreview();
        bool operating = _pump != null && _pump.IsOperating && !IsPreviewObject;
        SetParticles(operating);
        if (!operating)
        {
            StopWateringAll();
            return;
        }
        if (Time.time >= _nextScanTime)
        {
            _nextScanTime = Time.time + _scanInterval;
            RefreshWateredSoils();
        }
    }

    public void TakeAction()
    {
        if (!Hand.IsConnectMode || IsPreviewObject || Pump.PendingConnection == null) return;
        Pump.PendingConnection.TryConnect(this);
        Pump.ClearPending();
        ObserverPattern.Observer.PostEvent(EvenID.ConnectModeVisualChanged, true);
    }

    public bool Connect(Pump pump)
    {
        if (pump == null || (_pump != null && _pump != pump)) return false;
        _pump = pump;
        return true;
    }

    public void Disconnect(Pump pump)
    {
        if (_pump != pump) return;
        _pump = null;
        StopWateringAll();
        SetParticles(false);
    }

    private void RefreshWateredSoils()
    {
        HashSet<Soild> found = new HashSet<Soild>();
        int count = Physics.OverlapSphereNonAlloc(transform.position, _wateringRange, _hits, _soilLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Soild soil = _hits[i] != null ? _hits[i].GetComponentInParent<Soild>() : null;
            if (soil == null || !found.Add(soil)) continue;
            soil.SetIrrigation(this, _growthSpeedBonusPercent);
        }
        foreach (Soild soil in _wateredSoils)
            if (soil != null && !found.Contains(soil)) soil.RemoveIrrigation(this);
        _wateredSoils.Clear();
        foreach (Soild soil in found) _wateredSoils.Add(soil);
    }

    private void StopWateringAll()
    {
        foreach (Soild soil in _wateredSoils) if (soil != null) soil.RemoveIrrigation(this);
        _wateredSoils.Clear();
    }

    private void SetParticles(bool playing)
    {
        if (_waterParticles == null) return;
        if (playing && !_waterParticles.isPlaying) _waterParticles.Play(true);
        else if (!playing && _waterParticles.isPlaying) _waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void UpdatePreview()
    {
        if (_rangePreview == null) return;
        _rangePreview.SetRange(_wateringRange);
        _rangePreview.SetPlacementPreview(IsPreviewObject);
    }
}
