using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class TerrainTreeObstacleBuilder : MonoBehaviour
{
    private const string ContainerName = "__TerrainTreeObstacles";

    [Header("Collider")]
    [SerializeField, Min(0.05f)] private float fallbackRadius = 0.45f;
    [SerializeField, Min(0.1f)] private float fallbackHeight = 4f;
    [SerializeField, Range(0.05f, 1f)] private float radiusScale = 0.25f;
    [SerializeField, Min(0.1f)] private float minimumHeight = 1.5f;

    [Header("NavMesh Obstacle")]
    [SerializeField] private bool addNavMeshObstacle = true;
    [SerializeField] private bool carveNavMesh = true;

    private Terrain terrain;
    private Transform obstacleContainer;
    private static bool sceneLoadedHandlerRegistered;
    private static readonly Dictionary<GameObject, Bounds> PrototypeBoundsCache = new();

    private void Awake()
    {
        Build();
    }

    public void Build()
    {
        terrain = GetComponent<Terrain>();
        if (terrain == null || terrain.terrainData == null)
        {
            return;
        }

        ClearExistingContainer();

        TerrainData terrainData = terrain.terrainData;
        TreeInstance[] trees = terrainData.treeInstances;
        TreePrototype[] prototypes = terrainData.treePrototypes;

        if (trees == null || trees.Length == 0 || prototypes == null || prototypes.Length == 0)
        {
            return;
        }

        obstacleContainer = new GameObject(ContainerName).transform;
        obstacleContainer.SetParent(transform, false);

        Vector3 terrainSize = terrainData.size;
        for (int i = 0; i < trees.Length; i++)
        {
            TreeInstance tree = trees[i];
            if (tree.prototypeIndex < 0 || tree.prototypeIndex >= prototypes.Length)
            {
                continue;
            }

            CreateTreeObstacle(tree, prototypes[tree.prototypeIndex], terrainSize, i);
        }
    }

    private void CreateTreeObstacle(TreeInstance tree, TreePrototype prototype, Vector3 terrainSize, int index)
    {
        Vector3 localPosition = Vector3.Scale(tree.position, terrainSize);
        Vector3 worldPosition = transform.TransformPoint(localPosition);

        Bounds treeBounds = GetPrototypeBounds(prototype.prefab);
        float treeHeight = Mathf.Max(treeBounds.size.y * tree.heightScale, minimumHeight);
        float treeRadius = GetTreeRadius(treeBounds, tree.widthScale);

        GameObject obstacleObject = new GameObject($"TreeObstacle_{index}");
        obstacleObject.isStatic = true;
        obstacleObject.transform.SetParent(obstacleContainer, true);
        obstacleObject.transform.position = worldPosition;
        obstacleObject.transform.rotation = Quaternion.Euler(0f, tree.rotation * Mathf.Rad2Deg, 0f);

        CapsuleCollider collider = obstacleObject.AddComponent<CapsuleCollider>();
        collider.radius = treeRadius;
        collider.height = Mathf.Max(treeHeight, treeRadius * 2f);
        collider.center = Vector3.up * (collider.height * 0.5f);
        collider.direction = 1;
        collider.isTrigger = false;

        if (!addNavMeshObstacle)
        {
            return;
        }

        NavMeshObstacle obstacle = obstacleObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Capsule;
        obstacle.radius = treeRadius;
        obstacle.height = collider.height;
        obstacle.center = collider.center;
        obstacle.carving = carveNavMesh;
        obstacle.carveOnlyStationary = true;
    }

    private float GetTreeRadius(Bounds treeBounds, float widthScale)
    {
        float diameter = Mathf.Max(treeBounds.size.x, treeBounds.size.z);
        float radius = diameter > 0f ? diameter * radiusScale : fallbackRadius;
        return Mathf.Max(0.05f, radius * widthScale);
    }

    private Bounds GetPrototypeBounds(GameObject prefab)
    {
        if (prefab == null)
        {
            return new Bounds(Vector3.up * (fallbackHeight * 0.5f), new Vector3(fallbackRadius * 2f, fallbackHeight, fallbackRadius * 2f));
        }

        if (PrototypeBoundsCache.TryGetValue(prefab, out Bounds cachedBounds))
        {
            return cachedBounds;
        }

        MeshFilter[] meshFilters = prefab.GetComponentsInChildren<MeshFilter>(true);
        bool hasBounds = false;
        Bounds bounds = default;

        foreach (MeshFilter meshFilter in meshFilters)
        {
            if (meshFilter.sharedMesh == null)
            {
                continue;
            }

            Bounds meshBounds = TransformBounds(meshFilter.transform.localToWorldMatrix, meshFilter.sharedMesh.bounds);
            if (!hasBounds)
            {
                bounds = meshBounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(meshBounds);
            }
        }

        Bounds result = hasBounds
            ? bounds
            : new Bounds(Vector3.up * (fallbackHeight * 0.5f), new Vector3(fallbackRadius * 2f, fallbackHeight, fallbackRadius * 2f));
        PrototypeBoundsCache[prefab] = result;
        return result;
    }

    private static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
    {
        Vector3 center = matrix.MultiplyPoint3x4(localBounds.center);
        Vector3 extents = localBounds.extents;

        Vector3 axisX = matrix.MultiplyVector(new Vector3(extents.x, 0f, 0f));
        Vector3 axisY = matrix.MultiplyVector(new Vector3(0f, extents.y, 0f));
        Vector3 axisZ = matrix.MultiplyVector(new Vector3(0f, 0f, extents.z));

        extents.x = Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x);
        extents.y = Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y);
        extents.z = Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z);

        return new Bounds(center, extents * 2f);
    }

    private void ClearExistingContainer()
    {
        Transform existing = transform.Find(ContainerName);
        if (existing == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(existing.gameObject);
        }
        else
        {
            DestroyImmediate(existing.gameObject);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeRuntimeBuilder()
    {
        AddBuildersToLoadedTerrains();

        if (sceneLoadedHandlerRegistered)
        {
            return;
        }

        SceneManager.sceneLoaded += HandleSceneLoaded;
        sceneLoadedHandlerRegistered = true;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddBuildersToLoadedTerrains();
    }

    private static void AddBuildersToLoadedTerrains()
    {
        Terrain[] terrains = FindObjectsByType<Terrain>(FindObjectsSortMode.None);
        foreach (Terrain sceneTerrain in terrains)
        {
            if (sceneTerrain.GetComponent<TerrainTreeObstacleBuilder>() == null)
            {
                sceneTerrain.gameObject.AddComponent<TerrainTreeObstacleBuilder>();
            }
        }
    }
}
