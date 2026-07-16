using UnityEngine;

/// <summary>
/// Projectile launched by a Canon. It follows its assigned target and deals damage on impact.
/// </summary>
public class CanonProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0.01f)] private float _speed = 15f;
    [SerializeField, Min(0.01f)] private float _hitDistance = 0.25f;
    [SerializeField, Min(0.1f)] private float _lifeTime = 5f;
    [SerializeField, Min(0f)] private float _rotationSpeed = 720f;

    [Header("Impact")]
    [SerializeField] private GameObject _impactEffectPrefab;
    [SerializeField, Min(0f)] private float _terrainRaycastHeight = 2f;
    [SerializeField, Min(0.01f)] private float _terrainRaycastDistance = 10f;
    [SerializeField] private LayerMask _terrainLayerMask;

    private Monster _target;
    private float _damage;
    private float _destroyTime;
    private Vector3 _lastTargetPosition;

    public void Initialize(Monster target, float damage)
    {
        _target = target;
        _damage = Mathf.Max(0f, damage);
        _destroyTime = Time.time + Mathf.Max(0.1f, _lifeTime);
        _lastTargetPosition = target != null ? target.transform.position : transform.position + transform.forward;
    }

    private void OnDisable()
    {
        _target = null;
        _damage = 0f;
        _destroyTime = 0f;
    }

    private void Update()
    {
        if (Time.time >= _destroyTime)
        {
            ReturnToPool();
            return;
        }

        if (_target != null && !_target.IsDeadInstance)
        {
            _lastTargetPosition = _target.transform.position;
        }

        Vector3 direction = _lastTargetPosition - transform.position;
        float hitDistance = Mathf.Max(0.01f, _hitDistance);

        if (direction.sqrMagnitude <= hitDistance * hitDistance)
        {
            Impact();
            return;
        }

        MoveTowards(direction);
    }

    private void MoveTowards(Vector3 direction)
    {
        Vector3 normalizedDirection = direction.normalized;
        transform.position = Vector3.MoveTowards(
            transform.position,
            _lastTargetPosition,
            Mathf.Max(0.01f, _speed) * Time.deltaTime
        );

        if (_rotationSpeed > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(normalizedDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                _rotationSpeed * Time.deltaTime
            );
        }
    }

    private void Impact()
    {
        if (_target != null && !_target.IsDeadInstance)
        {
            _target.TakeDamage(_damage);
        }

        if (_impactEffectPrefab != null)
        {
            PlayImpactEffect();
        }

        ReturnToPool();
    }

    private void PlayImpactEffect()
    {
        if (PoolManager.Instance == null)
        {
            Debug.LogWarning($"{name} cannot play its impact effect because no PoolManager exists in the scene.", this);
            return;
        }

        GameObject impactEffect = PoolManager.Instance.Get(_impactEffectPrefab);
        impactEffect.transform.SetPositionAndRotation(GetGroundImpactPosition(), Quaternion.identity);
        impactEffect.transform.SetParent(null); // Set the same parent as the projectile for better organization
        ParticleSystem particleSystem = impactEffect.GetComponent<ParticleSystem>();
        if (particleSystem == null)
        {
            Debug.LogWarning($"{_impactEffectPrefab.name} has no ParticleSystem component.", _impactEffectPrefab);
            impactEffect.SetActive(false);
            return;
        }

        ParticleSystem.MainModule main = particleSystem.main;
        main.stopAction = ParticleSystemStopAction.Disable;
        particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        impactEffect.SetActive(true);
        particleSystem.Play(true);
    }

    private Vector3 GetGroundImpactPosition()
    {
        

        Vector3 rayOrigin = transform.position + Vector3.up * _terrainRaycastHeight;
        float rayDistance = _terrainRaycastHeight + _terrainRaycastDistance;

        return Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            rayDistance,
            _terrainLayerMask,
            QueryTriggerInteraction.Ignore
        )
            ? hit.point
            : transform.position;
    }

    private void ReturnToPool()
    {
        gameObject.SetActive(false);
    }
}
