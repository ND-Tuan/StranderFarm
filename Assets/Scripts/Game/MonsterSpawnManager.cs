using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public class MonsterSpawnManager : MonoBehaviour
{
    [System.Serializable]
    private class MonsterSpawnEntry
    {
        public GameObject prefab = null;
        [Min(1)] public int minimumTier = 1;
    }

    private static MonsterSpawnManager Instance;
    private static readonly Dictionary<Vector3Int, Vector3> FarmPositions = new();
    private static readonly Dictionary<Vector3Int, Soild> FarmTargets = new();

    [Header("Spawn Source")]
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private List<MonsterSpawnEntry> monsterPrefabs = new();

    [Header("Spawn Rules")]
    [SerializeField, Min(1f)] private float borderDistance = 25f;
    [SerializeField, Min(1)] private int baseSpawnCount = 4;
    [SerializeField, Min(0)] private int extraSpawnCountPerTier = 1;
    [SerializeField, Min(1)] private int plantedCropsPerExtraMonster = 6;
    [SerializeField, Min(1)] private int maxAliveMonsters = 24;
    [SerializeField, Min(0.1f)] private float navMeshSampleRadius = 6f;
    [SerializeField, Min(1)] private int spawnAttemptsPerMonster = 12;
    [SerializeField, Min(0f)] private float spawnInterval = 0.2f;
    [SerializeField, Min(0f)] private float minimumSpawnSeparation = 2f;

    private int lastSpawnedNightDay = -1;
    private bool spawnWaveInProgress;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (dayNightCycle == null)
        {
            dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        }

        if (dayNightCycle != null)
        {
            dayNightCycle.NightChanged += HandleNightChanged;

            if (dayNightCycle.IsNight)
            {
                TrySpawnNightWave(dayNightCycle.CurrentDay);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (dayNightCycle != null)
        {
            dayNightCycle.NightChanged -= HandleNightChanged;
        }
    }

    public static void RegisterFarmPosition(Vector3 worldPosition)
    {
        FarmPositions[WorldToCell(worldPosition)] = worldPosition;
    }

    public static void RegisterFarmTarget(Soild farmTarget)
    {
        if (farmTarget == null)
        {
            return;
        }

        Vector3Int cell = WorldToCell(farmTarget.transform.position);
        FarmPositions[cell] = farmTarget.transform.position;
        FarmTargets[cell] = farmTarget;

        // Crops can be planted or restored from a save after the transition to
        // night has already happened. Do not make the player wait another day
        // before the night wave gets a chance to start.
        if (Instance != null
            && Instance.dayNightCycle != null
            && Instance.dayNightCycle.IsNight)
        {
            Instance.TrySpawnNightWave(Instance.dayNightCycle.CurrentDay);
        }
    }

    public static void UnregisterFarmPosition(Vector3 worldPosition)
    {
        Vector3Int cell = WorldToCell(worldPosition);
        FarmPositions.Remove(cell);
        FarmTargets.Remove(cell);
    }

    public static void UnregisterFarmTarget(Soild farmTarget)
    {
        if (farmTarget == null)
        {
            return;
        }

        UnregisterFarmPosition(farmTarget.transform.position);
    }

    public static Transform GetNearestFarmTarget(Vector3 worldPosition)
    {
        Soild nearestTarget = null;
        float nearestSqrDistance = float.PositiveInfinity;
        List<Vector3Int> staleCells = null;

        foreach (KeyValuePair<Vector3Int, Soild> farmTarget in FarmTargets)
        {
            Soild target = farmTarget.Value;
            if (target == null || !target.HasPlantedCrop)
            {
                staleCells ??= new List<Vector3Int>();
                staleCells.Add(farmTarget.Key);
                continue;
            }

            float sqrDistance = (target.transform.position - worldPosition).sqrMagnitude;
            if (sqrDistance < nearestSqrDistance)
            {
                nearestSqrDistance = sqrDistance;
                nearestTarget = target;
            }
        }

        if (staleCells != null)
        {
            foreach (Vector3Int cell in staleCells)
            {
                FarmPositions.Remove(cell);
                FarmTargets.Remove(cell);
            }
        }

        return nearestTarget != null ? nearestTarget.transform : null;
    }

    private static Vector3Int WorldToCell(Vector3 worldPosition)
    {
        return new Vector3Int(Mathf.RoundToInt(worldPosition.x), 0, Mathf.RoundToInt(worldPosition.z));
    }

    private void HandleNightChanged(bool isNight)
    {
        if (isNight && dayNightCycle != null)
        {
            TrySpawnNightWave(dayNightCycle.CurrentDay);
        }
    }

    private void TrySpawnNightWave(int currentDay)
    {
        if (FarmPositions.Count == 0
            || monsterPrefabs.Count == 0
            || lastSpawnedNightDay == currentDay
            || spawnWaveInProgress)
        {
            return;
        }

        int waveTier = GetWaveTier();
        int spawnCount = GetSpawnCount(waveTier);
        int aliveCount = Monster.ActiveCount;
        int remainingCapacity = Mathf.Max(0, maxAliveMonsters - aliveCount);
        spawnCount = Mathf.Min(spawnCount, remainingCapacity);

        if (spawnCount > 0)
        {
            spawnWaveInProgress = true;
            StartCoroutine(SpawnWave(currentDay, spawnCount, waveTier));
        }
    }

    private IEnumerator SpawnWave(int currentDay, int spawnCount, int waveTier)
    {
        List<Vector3> waveSpawnPositions = new(spawnCount);
        bool spawnedAny = false;

        for (int i = 0; i < spawnCount; i++)
        {
            if (dayNightCycle != null && !dayNightCycle.IsNight)
            {
                break;
            }

            if (Monster.ActiveCount >= maxAliveMonsters || FarmPositions.Count == 0)
            {
                break;
            }

            if (TryGetSpawnPosition(waveSpawnPositions, out Vector3 spawnPosition))
            {
                SpawnMonster(spawnPosition, waveTier);
                waveSpawnPositions.Add(spawnPosition);
                spawnedAny = true;
            }

            if (spawnInterval > 0f && i < spawnCount - 1)
            {
                yield return new WaitForSeconds(spawnInterval);
            }
        }

        if (spawnedAny)
        {
            lastSpawnedNightDay = currentDay;
        }
        else if (dayNightCycle != null && dayNightCycle.IsNight && FarmPositions.Count > 0)
        {
            Debug.LogWarning(
                "[MonsterSpawnManager] Night wave could not find a valid NavMesh position with a complete path to the farm.",
                this);
        }

        spawnWaveInProgress = false;
    }

    private int GetWaveTier()
    {
        int daysPassed = GameManager.Instance != null
            ? GameManager.Instance.DaysPassed
            : Mathf.Max(0, (dayNightCycle != null ? dayNightCycle.CurrentDay : 1) - 1);

        return 1 + daysPassed / 4;
    }

    private int GetSpawnCount(int waveTier)
    {
        int cropBonus = FarmPositions.Count / plantedCropsPerExtraMonster;
        int tierBonus = Mathf.Max(0, waveTier - 1) * extraSpawnCountPerTier;
        return baseSpawnCount + cropBonus + tierBonus;
    }

    private void SpawnMonster(Vector3 spawnPosition, int waveTier)
    {
        GameObject prefab = PickMonsterPrefab(waveTier);
        if (prefab == null)
        {
            return;
        }

        GameObject spawned = Instantiate(prefab, spawnPosition, Quaternion.identity);
        Monster monster = spawned.GetComponent<Monster>();
        if (monster != null)
        {
            monster.InitializeTier(waveTier);
        }
    }

    private GameObject PickMonsterPrefab(int waveTier)
    {
        List<GameObject> candidates = new();
        foreach (MonsterSpawnEntry entry in monsterPrefabs)
        {
            if (entry.prefab != null && entry.minimumTier <= waveTier)
            {
                candidates.Add(entry.prefab);
            }
        }

        if (candidates.Count == 0)
        {
            foreach (MonsterSpawnEntry entry in monsterPrefabs)
            {
                if (entry.prefab != null)
                {
                    candidates.Add(entry.prefab);
                }
            }
        }

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    private bool TryGetSpawnPosition(List<Vector3> waveSpawnPositions, out Vector3 spawnPosition)
    {
        Bounds farmBounds = GetFarmBounds();

        for (int attempt = 0; attempt < spawnAttemptsPerMonster; attempt++)
        {
            Vector3 candidate = GetRandomBorderPoint(farmBounds);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas)
                || !HasMinimumSpawnSeparation(hit.position, waveSpawnPositions)
                || !HasPathToFarm(hit.position))
            {
                continue;
            }

            spawnPosition = hit.position;
            return true;
        }

        spawnPosition = default;
        return false;
    }

    private bool HasMinimumSpawnSeparation(Vector3 candidate, List<Vector3> waveSpawnPositions)
    {
        float minimumSqrDistance = minimumSpawnSeparation * minimumSpawnSeparation;
        foreach (Vector3 existingPosition in waveSpawnPositions)
        {
            if ((candidate - existingPosition).sqrMagnitude < minimumSqrDistance)
            {
                return false;
            }
        }

        return true;
    }

    private bool HasPathToFarm(Vector3 spawnPosition)
    {
        Vector3 nearestFarmPosition = default;
        float nearestSqrDistance = float.PositiveInfinity;
        foreach (Vector3 farmPosition in FarmPositions.Values)
        {
            float sqrDistance = (farmPosition - spawnPosition).sqrMagnitude;
            if (sqrDistance < nearestSqrDistance)
            {
                nearestSqrDistance = sqrDistance;
                nearestFarmPosition = farmPosition;
            }
        }

        if (float.IsPositiveInfinity(nearestSqrDistance)
            || !NavMesh.SamplePosition(nearestFarmPosition, out NavMeshHit farmHit, navMeshSampleRadius, NavMesh.AllAreas))
        {
            return false;
        }

        NavMeshPath path = new();
        return NavMesh.CalculatePath(spawnPosition, farmHit.position, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete;
    }

    private Bounds GetFarmBounds()
    {
        using Dictionary<Vector3Int, Vector3>.ValueCollection.Enumerator enumerator = FarmPositions.Values.GetEnumerator();
        enumerator.MoveNext();

        Bounds bounds = new(enumerator.Current, Vector3.zero);
        while (enumerator.MoveNext())
        {
            bounds.Encapsulate(enumerator.Current);
        }

        return bounds;
    }

    private Vector3 GetRandomBorderPoint(Bounds farmBounds)
    {
        float minX = farmBounds.min.x - borderDistance;
        float maxX = farmBounds.max.x + borderDistance;
        float minZ = farmBounds.min.z - borderDistance;
        float maxZ = farmBounds.max.z + borderDistance;
        float y = farmBounds.center.y;

        switch (Random.Range(0, 4))
        {
            case 0:
                return new Vector3(Random.Range(minX, maxX), y, minZ);
            case 1:
                return new Vector3(Random.Range(minX, maxX), y, maxZ);
            case 2:
                return new Vector3(minX, y, Random.Range(minZ, maxZ));
            default:
                return new Vector3(maxX, y, Random.Range(minZ, maxZ));
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (FarmPositions.Count == 0)
        {
            return;
        }

        Bounds farmBounds = GetFarmBounds();
        Vector3 center = farmBounds.center;
        Vector3 size = farmBounds.size + new Vector3(borderDistance * 2f, 0f, borderDistance * 2f);

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(center, new Vector3(size.x, 0.2f, size.z));
    }
#endif
}
