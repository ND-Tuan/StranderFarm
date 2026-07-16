using UnityEngine;

/// <summary>
/// Fires one homing rocket from each launch tube, then reloads the full salvo.
/// </summary>
public class RocketLucher : Defender
{
    [Header("Rocket Launcher")]
    [SerializeField] private RocketProjectile _rocketPrefab;
    [SerializeField] private Transform[] _launchPoints = new Transform[4];
    [SerializeField] private GameObject[] _loadedRocketModels = new GameObject[4];
    [SerializeField, Min(0f)] private float _reloadDuration = 3f;
    [SerializeField, Range(0f, 89f)] private float _launchAngle = 20f;

    [Header("Effects")]
    [SerializeField] private ParticleSystem[] _muzzleFlashes = new ParticleSystem[4];
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _launchSound;

    private int _nextLaunchPointIndex;
    private float _reloadEndTime;
    private bool _hasLoggedInvalidSetup;
    private bool _isReloading;

    protected override void Awake()
    {
        base.Awake();

        _nextLaunchPointIndex = 0;
        _reloadEndTime = 0f;
        SetAllLoadedRocketModelsActive(true);

        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }
    }

    protected override void Update()
    {
        base.Update();

        if (_isReloading && Time.time >= _reloadEndTime)
        {
            FinishReload();
        }
    }

    protected override void Attack(Monster target)
    {
        if (_isReloading)
        {
            if (Time.time < _reloadEndTime)
            {
                return;
            }

            FinishReload();
        }

        if (!CanLaunch())
        {
            return;
        }

        Transform launchPoint = _launchPoints[_nextLaunchPointIndex];
        GameObject rocketObject = PoolManager.Instance.Get(_rocketPrefab.gameObject);
        Vector3 launchDirection = GetLaunchDirection(launchPoint, target);
        Quaternion rotation = launchDirection.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(launchDirection, Vector3.up)
            : launchPoint.rotation;

        rocketObject.transform.SetPositionAndRotation(launchPoint.position, rotation);
        rocketObject.SetActive(true);
        rocketObject.GetComponent<RocketProjectile>().Initialize(target, Damage);

        PlayLaunchEffects(_nextLaunchPointIndex);
        SetLoadedRocketModelActive(_nextLaunchPointIndex, false);
        _nextLaunchPointIndex++;

        if (_nextLaunchPointIndex >= _launchPoints.Length)
        {
            _nextLaunchPointIndex = 0;
            _reloadEndTime = Time.time + Mathf.Max(0f, _reloadDuration);
            _isReloading = true;
        }
    }

    protected override Vector3 GetDirectionToTarget()
    {
        Vector3 horizontalDirection = Vector3.ProjectOnPlane(base.GetDirectionToTarget(), Vector3.up)
            .normalized;

        if (horizontalDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return base.GetDirectionToTarget();
        }

        return AddLaunchAngle(horizontalDirection);
    }

    private Vector3 GetLaunchDirection(Transform launchPoint, Monster target)
    {
        Vector3 direction = target.transform.position - launchPoint.position;
        Vector3 horizontalDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;

        if (horizontalDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            horizontalDirection = Vector3.ProjectOnPlane(launchPoint.forward, Vector3.up).normalized;
        }

        return AddLaunchAngle(horizontalDirection);
    }

    private Vector3 AddLaunchAngle(Vector3 horizontalDirection)
    {
        float angleInRadians = Mathf.Clamp(_launchAngle, 0f, 89f) * Mathf.Deg2Rad;
        return (horizontalDirection * Mathf.Cos(angleInRadians) + Vector3.up * Mathf.Sin(angleInRadians))
            .normalized;
    }

    private bool CanLaunch()
    {
        bool isValid = PoolManager.Instance != null
            && _rocketPrefab != null
            && _launchPoints != null
            && _launchPoints.Length == 4
            && _launchPoints[_nextLaunchPointIndex] != null;

        if (!isValid && !_hasLoggedInvalidSetup)
        {
            Debug.LogWarning(
                $"{name} requires a PoolManager, a rocket prefab, and exactly four assigned launch points.",
                this
            );
            _hasLoggedInvalidSetup = true;
        }

        return isValid;
    }

    private void FinishReload()
    {
        _isReloading = false;
        SetAllLoadedRocketModelsActive(true);
    }

    private void SetLoadedRocketModelActive(int index, bool isActive)
    {
        if (_loadedRocketModels == null
            || index < 0
            || index >= _loadedRocketModels.Length
            || _loadedRocketModels[index] == null)
        {
            return;
        }

        _loadedRocketModels[index].SetActive(isActive);
    }

    private void SetAllLoadedRocketModelsActive(bool isActive)
    {
        if (_loadedRocketModels == null)
        {
            return;
        }

        for (int i = 0; i < _loadedRocketModels.Length; i++)
        {
            SetLoadedRocketModelActive(i, isActive);
        }
    }

    private void PlayLaunchEffects(int launchPointIndex)
    {
        if (_muzzleFlashes != null
            && launchPointIndex < _muzzleFlashes.Length
            && _muzzleFlashes[launchPointIndex] != null)
        {
            _muzzleFlashes[launchPointIndex].Play();
        }

        if (_audioSource != null && _launchSound != null)
        {
            _audioSource.PlayOneShot(_launchSound);
        }
    }

#if UNITY_EDITOR
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        if (_launchPoints == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        foreach (Transform launchPoint in _launchPoints)
        {
            if (launchPoint == null)
            {
                continue;
            }

            Gizmos.DrawSphere(launchPoint.position, 0.08f);
            Gizmos.DrawRay(launchPoint.position, launchPoint.forward);
        }
    }
#endif
}
