using UnityEngine;
using UnityEngine.AI;

public class Monster : MonoBehaviour
{
    [Header("Monster Stats")]
    [SerializeField, Min(1)] private int tier = 1;
    [SerializeField, Min(1f)] private float maxHealth = 75f;
    [SerializeField] private float currentHealth;
    [SerializeField, Min(0f)] private float attackDamage = 7f;
    [SerializeField, Min(0f)] private float healthPerTierMultiplier = 0.22f;
    [SerializeField, Min(0f)] private float damagePerTierMultiplier = 0.12f;
    [SerializeField, Min(0f)] private float speedPerTierMultiplier = 0.03f;
    [SerializeField, Range(1f, 1.5f)] private float maximumSpeedMultiplier = 1.18f;

    [Header("Farm Targeting")]
    [SerializeField, Min(0.1f)] private float attackRange = 1.5f;
    [SerializeField, Min(0.05f)] private float attackRangeHysteresis = 0.35f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.5f;
    [SerializeField, Min(1f)] private float rotationSpeed = 360f;
    [SerializeField, Min(0.05f)] private float targetScanInterval = 0.5f;

    [Header("Retreat")]
    [SerializeField, Min(1f)] private float retreatDistanceFromPlayer = 35f;
    [SerializeField, Min(0.1f)] private float retreatNavMeshSampleRadius = 8f;
    [SerializeField, Min(0.1f)] private float retreatArriveDistance = 2f;
    [SerializeField, Min(0.1f)] private float retreatTimeout = 8f;

    [Header("Components")]
    [SerializeField] private Animator animator;

    private NavMeshAgent navMeshAgent;
    private MonsterState currentState;
    private Transform currentFarmTarget;
    private Transform playerTransform;
    private float nextTargetScanTime;
    private float baseAgentSpeed;
    private float runtimeMaxHealth;
    private float runtimeAttackDamage;

    private static int activeCount;

    public float AttackRange => attackRange;
    public float AttackExitRange => attackRange + attackRangeHysteresis;
    public float AttackCooldown => attackCooldown;
    public float RetreatArriveDistance => retreatArriveDistance;
    public float RetreatTimeout => retreatTimeout;
    public int Tier => tier;
    public bool IsDeadInstance => currentHealth <= 0f;
    public NavMeshAgent NavMeshAgent => navMeshAgent;
    public Animator Animator => animator;
    public static int ActiveCount => activeCount;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogError("Animator component not found on Monster or child objects!", this);
        }

        navMeshAgent = GetComponent<NavMeshAgent>();
        if (navMeshAgent == null)
        {
            Debug.LogError("NavMeshAgent component not found on Monster! Please add NavMeshAgent component.", this);
        }
        else
        {
            baseAgentSpeed = navMeshAgent.speed;
            navMeshAgent.updateRotation = false;
            navMeshAgent.stoppingDistance = Mathf.Max(0.1f, attackRange * 0.8f);
            navMeshAgent.avoidancePriority = Random.Range(35, 66);
        }

        ApplyTierStats();
        nextTargetScanTime = Time.time + Random.Range(0f, targetScanInterval);
    }

    private void OnEnable()
    {
        activeCount++;
    }

    private void OnDisable()
    {
        activeCount = Mathf.Max(0, activeCount - 1);
    }

    private void Start()
    {
        if (!IsDeadInstance)
        {
            SetState(new WalkState(this));
        }
    }

    private void Update()
    {
        UpdateFarmTarget();
        currentState?.Update();
    }

    public void InitializeTier(int newTier)
    {
        tier = Mathf.Max(1, newTier);
        ApplyTierStats();
    }

    public void SetState(MonsterState newState)
    {
        if (newState == null || currentState?.GetType() == newState.GetType())
        {
            return;
        }

        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    public Transform GetFarmTarget()
    {
        return currentFarmTarget;
    }

    public bool TryGetRetreatDestination(out Vector3 destination)
    {
        Transform player = GetPlayerTransform();
        Vector3 awayDirection;

        if (player != null)
        {
            awayDirection = transform.position - player.position;
        }
        else
        {
            awayDirection = transform.forward;
        }

        awayDirection.y = 0f;
        if (awayDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            awayDirection = -transform.forward;
            awayDirection.y = 0f;
        }

        if (awayDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            awayDirection = Vector3.forward;
        }

        awayDirection.Normalize();

        Vector3 sourcePosition = player != null ? player.position : transform.position;
        Vector3 desiredDestination = sourcePosition + awayDirection * retreatDistanceFromPlayer;
        if (NavMesh.SamplePosition(desiredDestination, out NavMeshHit hit, retreatNavMeshSampleRadius, NavMesh.AllAreas))
        {
            destination = hit.position;
            return true;
        }

        desiredDestination = transform.position + awayDirection * retreatDistanceFromPlayer;
        if (NavMesh.SamplePosition(desiredDestination, out hit, retreatNavMeshSampleRadius, NavMesh.AllAreas))
        {
            destination = hit.position;
            return true;
        }

        destination = default;
        return false;
    }

    public bool HasFarmTargetInRange(float range)
    {
        if (!IsValidFarmTarget(currentFarmTarget))
        {
            return false;
        }

        float sqrRange = range * range;
        return (currentFarmTarget.position - transform.position).sqrMagnitude <= sqrRange;
    }

    public void RotateTowards(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    public void DealDamageToFarmTarget()
    {
        if (!IsValidFarmTarget(currentFarmTarget))
        {
            return;
        }

        IDamageable damageable = currentFarmTarget.GetComponent<IDamageable>();
        damageable?.TakeDamage(runtimeAttackDamage);
    }

    public void TakeDamage(float damage)
    {
        if (IsDeadInstance || damage <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (IsDeadInstance && currentState?.GetType() != typeof(DeadState))
        {
            SetState(new DeadState(this));
        }
    }

    public void Heal(float amount)
    {
        currentHealth = Mathf.Min(currentHealth + Mathf.Max(0f, amount), runtimeMaxHealth);
    }

    public float GetHealth() => currentHealth;
    public float GetMaxHealth() => runtimeMaxHealth;

    private void ApplyTierStats()
    {
        float healthMultiplier = 1f + (tier - 1) * healthPerTierMultiplier;
        float damageMultiplier = 1f + (tier - 1) * damagePerTierMultiplier;
        float speedMultiplier = Mathf.Min(
            maximumSpeedMultiplier,
            1f + (tier - 1) * speedPerTierMultiplier
        );

        runtimeMaxHealth = Mathf.Max(1f, maxHealth * healthMultiplier);
        runtimeAttackDamage = Mathf.Max(0f, attackDamage * damageMultiplier);
        currentHealth = runtimeMaxHealth;

        if (navMeshAgent != null)
        {
            navMeshAgent.speed = baseAgentSpeed * speedMultiplier;
        }
    }

    private void UpdateFarmTarget()
    {
        if (Time.time < nextTargetScanTime && IsValidFarmTarget(currentFarmTarget))
        {
            return;
        }

        nextTargetScanTime = Time.time + targetScanInterval;
        currentFarmTarget = MonsterSpawnManager.GetNearestFarmTarget(transform.position);
    }

    private Transform GetPlayerTransform()
    {
        if (playerTransform != null)
        {
            return playerTransform;
        }

        PlayerCharacterController player = FindFirstObjectByType<PlayerCharacterController>();
        if (player != null)
        {
            playerTransform = player.transform;
        }

        return playerTransform;
    }

    private static bool IsValidFarmTarget(Transform target)
    {
        if (target == null)
        {
            return false;
        }

        Soild soil = target.GetComponent<Soild>();
        return soil != null && soil.HasPlantedCrop;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
#endif
}
