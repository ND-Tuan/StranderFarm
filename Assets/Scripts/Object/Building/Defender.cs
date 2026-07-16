using UnityEngine;

/// <summary>
/// Base class for defensive towers. Handles target acquisition, aiming and attack timing.
/// Derived classes only need to implement how an attack is performed.
/// </summary>
public class Defender : MonoBehaviour, IPowerConsumer
{
    [Header("Power")]
    [SerializeField, Min(0f)] protected float _powerCost = 10f;

    [Header("Targeting")]
    [SerializeField, Min(0f)] private float _attackRange = 10f;
    [SerializeField, Min(0.02f)] private float _targetScanInterval = 0.25f;
    [SerializeField] private LayerMask _targetLayers = ~0;

    [Header("Aiming")]
    [SerializeField] private Transform _objectToRotate;
    [SerializeField] private AutoRotating _autoRotatingComponent;
    [SerializeField, Min(0f)] private float _rotationSpeed = 90f;
    [SerializeField, Range(0f, 180f)] private float _requiredAimAngle = 10f;
    [SerializeField] private bool _rotateOnlyOnYAxis = true;

    [Header("Attack")]
    [SerializeField, Min(0f)] private float _damage = 10f;
    [SerializeField, Min(0.01f)] private float _attacksPerSecond = 1f;

    private Monster _target;
    private float _nextTargetScanTime;
    private float _nextAttackTime;
    private bool _isPowerConsumptionRegistered;
    private SaveableObject _saveableObject;
    private OperationalRangePreview _rangePreview;
    private readonly Collider[] _targetHits = new Collider[64];


    protected Monster Target => _target;
    protected float AttackRange => _attackRange;
    protected float Damage => _damage;
    protected float AttacksPerSecond => _attacksPerSecond;
    public float PowerConsumptionRate => _powerCost;
    protected bool HasPower =>
        GameManager.Instance != null && GameManager.Instance.IsPowerConsumerActive(this);

    protected virtual void Awake()
    {
        _saveableObject = GetComponent<SaveableObject>();
        _rangePreview = GetComponent<OperationalRangePreview>();
        if (_rangePreview == null) _rangePreview = gameObject.AddComponent<OperationalRangePreview>();

        if (_objectToRotate == null)
        {
            _objectToRotate = transform;
        }
    }

    protected virtual void Update()
    {
        bool isPreviewObject = IsPreviewObject();
        UpdateRangePreview(isPreviewObject);

        if (isPreviewObject)
        {
            UnregisterPowerConsumption();
            ClearTarget();
            SetAutoRotating(false);
            return;
        }

        RegisterPowerConsumption();

        if (!HasPower)
        {
            ClearTarget();
            return;
        }

        UpdateTarget();

        if (_target == null)
        {
            SetAutoRotating(false);
            return;
        }

        RotateTowardsTarget();

        SetAutoRotating(true);

        if (Time.time >= _nextAttackTime && IsAimedAtTarget())
        {
            Attack(_target);
            _nextAttackTime = Time.time + 1f / Mathf.Max(0.01f, _attacksPerSecond);
        }
    }

    protected virtual void OnEnable()
    {
        _saveableObject = GetComponent<SaveableObject>();
        UpdateRangePreview(IsPreviewObject());
        RegisterPowerConsumption();
    }

    protected virtual void OnDisable()
    {
        if (_rangePreview != null) _rangePreview.SetPlacementPreview(false);
        UnregisterPowerConsumption();
    }

    private void UnregisterPowerConsumption()
    {
        if (!_isPowerConsumptionRegistered || GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.UnregisterPowerConsumer(this);
        _isPowerConsumptionRegistered = false;
    }

    private void RegisterPowerConsumption()
    {
        if (IsPreviewObject() || _isPowerConsumptionRegistered || GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.RegisterPowerConsumer(this);
        _isPowerConsumptionRegistered = true;
    }

    /// <summary>
    /// Performs one attack against the current target.
    /// Override this method for projectile, laser or area attacks.
    /// </summary>
    protected virtual void Attack(Monster target)
    {
        if (IsPreviewObject())
        {
            return;
        }

        target.TakeDamage(_damage);
    }

    /// <summary>
    /// Allows a derived tower to clear its target after a special attack or state change.
    /// </summary>
    protected void ClearTarget()
    {
        _target = null;
        _nextTargetScanTime = 0f;
    }

    private void UpdateTarget()
    {
        if (IsValidTarget(_target))
        {
            return;
        }

        _target = null;

        if (Time.time < _nextTargetScanTime)
        {
            return;
        }

        _nextTargetScanTime = Time.time + Mathf.Max(0.02f, _targetScanInterval);
        _target = FindNearestTarget();
    }

    private Monster FindNearestTarget()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(
            transform.position,
            Mathf.Max(0f, _attackRange),
            _targetHits,
            _targetLayers,
            QueryTriggerInteraction.Collide
        );

        Monster nearestTarget = null;
        float nearestSqrDistance = float.PositiveInfinity;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = _targetHits[i];
            Monster candidate = hit.GetComponentInParent<Monster>();
            if (!IsValidTarget(candidate))
            {
                continue;
            }

            float sqrDistance = (candidate.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance < nearestSqrDistance)
            {
                nearestSqrDistance = sqrDistance;
                nearestTarget = candidate;
            }
        }

        return nearestTarget;
    }

    private bool IsValidTarget(Monster candidate)
    {
        if (candidate == null || candidate.IsDeadInstance)
        {
            return false;
        }

        float range = Mathf.Max(0f, _attackRange);
        return (candidate.transform.position - transform.position).sqrMagnitude <= range * range;
    }

    private void RotateTowardsTarget()
    {
        Vector3 direction = GetDirectionToTarget();
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        _objectToRotate.rotation = Quaternion.RotateTowards(
            _objectToRotate.rotation,
            targetRotation,
            Mathf.Max(0f, _rotationSpeed) * Time.deltaTime
        );
    }

    private bool IsAimedAtTarget()
    {
        Vector3 direction = GetDirectionToTarget();
        return direction.sqrMagnitude > Mathf.Epsilon
            && Vector3.Angle(_objectToRotate.forward, direction) <= _requiredAimAngle;
    }

    protected virtual Vector3 GetDirectionToTarget()
    {
        Vector3 direction = _target.transform.position - _objectToRotate.position;
        if (_rotateOnlyOnYAxis)
        {
            direction.y = 0f;
        }

        return direction.normalized;
    }

    private bool IsPreviewObject()
    {
        return _saveableObject != null && _saveableObject.IsPreviewObject;
    }

    private void SetAutoRotating(bool isEnabled)
    {
        if (_autoRotatingComponent != null)
        {
            if (isEnabled)
            {
                _autoRotatingComponent.ResumeRotating();
            }
            else
            {
                _autoRotatingComponent.StopRotating();
            }
        }
    }

    private void UpdateRangePreview(bool isPreviewObject)
    {
        if (_rangePreview == null) return;
        _rangePreview.SetRange(_attackRange);
        _rangePreview.SetPlacementPreview(isPreviewObject);
    }

#if UNITY_EDITOR
    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0f, _attackRange));
    }
#endif
}
