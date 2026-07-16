using ObserverPattern;
using UnityEngine;

public class VillageDestination : MonoBehaviour
{
    private const string DefaultDestinationName = "Unknown Destination";

    [SerializeField] private Rover _rover;
    [SerializeField] private Transform _playerArrivalPoint;
    [SerializeField] private string _destinationName = DefaultDestinationName;

    public string DestinationName =>
        string.IsNullOrWhiteSpace(_destinationName) || _destinationName == DefaultDestinationName
            ? name
            : _destinationName;
    public Rover DestinationRover => _rover;
    public Vector3 DestinationPosition => _rover != null ? _rover.transform.position : transform.position;
    public Vector3 PlayerArrivalPosition =>
        _playerArrivalPoint != null ? _playerArrivalPoint.position : DestinationPosition;
    public Quaternion ArrivalRotation =>
        _rover != null ? _rover.transform.rotation : transform.rotation;

    private void OnEnable()
    {
        ResolveReferences();
        Observer.AddListener(EvenID.RoverScan, OnRoverScan);
    }

    private void OnDisable()
    {
        Observer.RemoveListener(EvenID.RoverScan, OnRoverScan);
    }

    private void OnRoverScan(object[] data)
    {
        if (data == null || data.Length < 3)
        {
            return;
        }

        if (data[0] is not float radarRange
            || data[1] is not Vector3 scanOrigin
            || data[2] is not Rover scanningRover)
        {
            return;
        }

        float rangeSqr = radarRange * radarRange;
        if ((DestinationPosition - scanOrigin).sqrMagnitude <= rangeSqr)
        {
            scanningRover.RegisterScanResult(this);
        }
    }

    private void ResolveReferences()
    {
        if (_rover == null)
        {
            _rover = GetComponent<Rover>();
        }

        if (_rover == null)
        {
            _rover = GetComponentInParent<Rover>();
        }

        if (_rover == null)
        {
            _rover = GetComponentInChildren<Rover>();
        }
    }
}
