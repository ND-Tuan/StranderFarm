using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pooled homing rocket that follows its target and deals damage on impact.
/// </summary>
public class RocketProjectile : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float _speed = 12f;
    [SerializeField, Min(0f)] private float _acceleration = 8f;
    [SerializeField, Min(0f)] private float _rotationSpeed = 240f;
    [SerializeField, Min(0.01f)] private float _hitDistance = 0.5f;
    [SerializeField, Min(1f)] private float _passTargetFuseMultiplier = 3f;
    [SerializeField, Min(0.1f)] private float _lifeTime = 8f;
    [SerializeField, Range(0f, 1f)] private float _homingActivationDistanceRatio = 0.3f;

    [Header("Explosion")]
    [SerializeField, Min(0.01f)] private float _explosionRadius = 3f;
    [SerializeField] private GameObject _impactEffectPrefab;

    private Monster _target;
    private float _damage;
    private float _currentSpeed;
    private float _disableTime;
    private Vector3 _launchPosition;
    private float _homingActivationDistance;
    private bool _isHoming;
    private bool _isFinishing;
    private ParticleSystem[] _flightParticleSystems;
    private Renderer[] _rocketRenderers;
    private Collider[] _rocketColliders;
    private readonly Collider[] _explosionHits = new Collider[64];
    private readonly HashSet<Monster> _damagedMonsters = new HashSet<Monster>();

    private void Awake()
    {
        _flightParticleSystems = GetComponentsInChildren<ParticleSystem>(true);
        _rocketColliders = GetComponentsInChildren<Collider>(true);

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        List<Renderer> rocketRenderers = new List<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            if (!(renderer is ParticleSystemRenderer))
            {
                rocketRenderers.Add(renderer);
            }
        }

        _rocketRenderers = rocketRenderers.ToArray();
    }

    public void Initialize(Monster target, float damage)
    {
        _target = target;
        _damage = Mathf.Max(0f, damage);
        _currentSpeed = 0f;
        _disableTime = Time.time + Mathf.Max(0.1f, _lifeTime);
        _launchPosition = transform.position;
        _homingActivationDistance = Vector3.Distance(transform.position, target.transform.position)
            * Mathf.Clamp01(_homingActivationDistanceRatio);
        _isHoming = _homingActivationDistance <= Mathf.Epsilon;
        _isFinishing = false;

        SetRocketVisible(true);
        PlayFlightParticles();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ClearFlightParticles();

        _target = null;
        _damage = 0f;
        _currentSpeed = 0f;
        _disableTime = 0f;
        _homingActivationDistance = 0f;
        _isHoming = false;
        _isFinishing = false;
    }

    private void Update()
    {
        if (_isFinishing)
        {
            return;
        }

        if (Time.time >= _disableTime || _target == null || _target.IsDeadInstance)
        {
            BeginReturnToPool();
            return;
        }

        Vector3 targetPosition = _target.transform.position;
        Vector3 direction = targetPosition - transform.position;
        float hitDistance = Mathf.Max(0.01f, _hitDistance);
        if (direction.sqrMagnitude <= hitDistance * hitDistance)
        {
            Explode();
            return;
        }

        if (!_isHoming
            && Vector3.Distance(_launchPosition, transform.position) >= _homingActivationDistance)
        {
            _isHoming = true;
        }

        if (_isHoming)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                Mathf.Max(0f, _rotationSpeed) * Time.deltaTime
            );
        }

        float maxSpeed = Mathf.Max(0.01f, _speed);
        _currentSpeed = _acceleration > 0f
            ? Mathf.MoveTowards(_currentSpeed, maxSpeed, _acceleration * Time.deltaTime)
            : maxSpeed;

        Vector3 previousPosition = transform.position;
        Vector3 nextPosition = previousPosition + transform.forward * _currentSpeed * Time.deltaTime;
        transform.position = nextPosition;

        if (DidReachOrPassTarget(previousPosition, nextPosition, targetPosition, hitDistance))
        {
            Explode();
        }
    }

    private bool DidReachOrPassTarget(
        Vector3 previousPosition,
        Vector3 nextPosition,
        Vector3 targetPosition,
        float hitDistance
    )
    {
        Vector3 movement = nextPosition - previousPosition;
        float movementSqrMagnitude = movement.sqrMagnitude;
        if (movementSqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        float closestPointRatio = Mathf.Clamp01(
            Vector3.Dot(targetPosition - previousPosition, movement) / movementSqrMagnitude
        );
        Vector3 closestPoint = previousPosition + movement * closestPointRatio;
        if ((targetPosition - closestPoint).sqrMagnitude <= hitDistance * hitDistance)
        {
            return true;
        }

        float passFuseDistance = Mathf.Max(hitDistance, hitDistance * _passTargetFuseMultiplier);
        bool wasInFront = Vector3.Dot(targetPosition - previousPosition, movement) > 0f;
        bool isNowBehind = Vector3.Dot(targetPosition - nextPosition, movement) <= 0f;

        return _isHoming
            && wasInFront
            && isNowBehind
            && (targetPosition - closestPoint).sqrMagnitude <= passFuseDistance * passFuseDistance;
    }

    private void Explode()
    {
        DamageMonstersInRadius();
        PlayImpactEffect();
        BeginReturnToPool();
    }

    private void DamageMonstersInRadius()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(
            transform.position,
            Mathf.Max(0.01f, _explosionRadius),
            _explosionHits,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        );

        _damagedMonsters.Clear();
        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = _explosionHits[i];
            Monster monster = hit.GetComponentInParent<Monster>();
            if (monster == null || monster.IsDeadInstance || !_damagedMonsters.Add(monster))
            {
                continue;
            }

            monster.TakeDamage(_damage);
        }
    }

    private void PlayImpactEffect()
    {
        if (_impactEffectPrefab == null || PoolManager.Instance == null)
        {
            return;
        }

        GameObject impactEffect = PoolManager.Instance.Get(_impactEffectPrefab);
        impactEffect.transform.SetPositionAndRotation(transform.position, Quaternion.identity);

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

    private void BeginReturnToPool()
    {
        if (_isFinishing)
        {
            return;
        }

        _isFinishing = true;
        SetRocketVisible(false);

        foreach (ParticleSystem particleSystem in _flightParticleSystems)
        {
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        StartCoroutine(ReturnToPoolWhenSmokeFinishes());
    }

    private IEnumerator ReturnToPoolWhenSmokeFinishes()
    {
        while (AreFlightParticlesAlive())
        {
            yield return null;
        }

        gameObject.SetActive(false);
    }

    private bool AreFlightParticlesAlive()
    {
        foreach (ParticleSystem particleSystem in _flightParticleSystems)
        {
            if (particleSystem.IsAlive(true))
            {
                return true;
            }
        }

        return false;
    }

    private void PlayFlightParticles()
    {
        foreach (ParticleSystem particleSystem in _flightParticleSystems)
        {
            particleSystem.gameObject.SetActive(true);

            ParticleSystem.MainModule main = particleSystem.main;
            main.stopAction = ParticleSystemStopAction.None;

            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Play(true);
        }
    }

    private void ClearFlightParticles()
    {
        foreach (ParticleSystem particleSystem in _flightParticleSystems)
        {
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void SetRocketVisible(bool isVisible)
    {
        foreach (Renderer rocketRenderer in _rocketRenderers)
        {
            rocketRenderer.enabled = isVisible;
        }

        foreach (Collider rocketCollider in _rocketColliders)
        {
            rocketCollider.enabled = isVisible;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0.01f, _explosionRadius));
    }
#endif
}
