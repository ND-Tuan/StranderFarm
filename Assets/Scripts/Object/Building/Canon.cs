using UnityEngine;

/// <summary>
/// Defensive cannon that launches projectiles and plays cannon-specific effects.
/// Target acquisition, aiming and attack timing are handled by Defender.
/// </summary>
public class Canon : Defender
{
    [Header("Projectile")]
    [SerializeField] private CanonProjectile _projectilePrefab;
    [SerializeField] private Transform _firePoint;

    [Header("Canon Effects")]
    [SerializeField] private ParticleSystem _muzzleFlash;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _fireSound;
    
    [SerializeField] private string _fireTriggerName = "Fire";

    private int _fireTriggerHash;
    private bool _hasLoggedMissingProjectile;

    protected override void Awake()
    {
        base.Awake();

        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }

        _fireTriggerHash = Animator.StringToHash(_fireTriggerName);
    }

    protected override void Attack(Monster target)
    {
        if (_projectilePrefab == null)
        {
            if (!_hasLoggedMissingProjectile)
            {
                Debug.LogWarning($"{name} cannot fire because no projectile prefab is assigned.", this);
                _hasLoggedMissingProjectile = true;
            }

            return;
        }

        if (_firePoint == null)
        {
            Debug.LogWarning($"{name} cannot fire because no fire point is assigned.", this);
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError($"{name} cannot fire because no PoolManager exists in the scene.", this);
            return;
        }

        GameObject projectileObject = PoolManager.Instance.Get(_projectilePrefab.gameObject);
        Vector3 direction = target.transform.position - _firePoint.position;
        Quaternion rotation = direction.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(direction, Vector3.up)
            : _firePoint.rotation;

        projectileObject.transform.SetPositionAndRotation(_firePoint.position, rotation);

        CanonProjectile projectile = projectileObject.GetComponent<CanonProjectile>();
        projectileObject.SetActive(true);
        projectile.Initialize(target, Damage);
        

        PlayFireEffects();
    }

#if UNITY_EDITOR
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        if (_firePoint == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(_firePoint.position, 0.1f);
        Gizmos.DrawRay(_firePoint.position, _firePoint.forward);
    }
#endif

    private void PlayFireEffects()
    {
        if (_muzzleFlash != null)
        {
            _muzzleFlash.Play();
        }

        if (_audioSource != null && _fireSound != null)
        {
            _audioSource.PlayOneShot(_fireSound);
        }
    }
}
