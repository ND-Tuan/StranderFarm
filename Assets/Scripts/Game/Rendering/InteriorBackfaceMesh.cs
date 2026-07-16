using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[DisallowMultipleComponent]
public class InteriorBackfaceMesh : MonoBehaviour
{
    [SerializeField] private bool generateOnAwake = true;
    [SerializeField] private bool receiveShadows = true;
#if UNITY_EDITOR
    [SerializeField] private string bakedMeshFolder = "Assets/Generated/InteriorBackfaceMeshes";
#endif

    private readonly List<GameObject> _generatedObjects = new List<GameObject>();
    private const string GeneratedSuffix = " Interior Backfaces";

    private void Awake()
    {
        if (generateOnAwake && !HasBakedBackfaces())
        {
            Generate();
        }
    }

    public void Generate()
    {
        ClearGeneratedObjects();

        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter sourceFilter in meshFilters)
        {
            MeshRenderer sourceRenderer = sourceFilter.GetComponent<MeshRenderer>();
            if (sourceRenderer == null || sourceFilter.sharedMesh == null || IsGeneratedObject(sourceFilter.gameObject))
            {
                continue;
            }

            GameObject backfaceObject = new GameObject($"{sourceFilter.gameObject.name}{GeneratedSuffix}");
            backfaceObject.transform.SetParent(sourceFilter.transform, false);
            backfaceObject.layer = sourceFilter.gameObject.layer;

            MeshFilter backfaceFilter = backfaceObject.AddComponent<MeshFilter>();
            backfaceFilter.sharedMesh = CreateReversedMesh(sourceFilter.sharedMesh);

            MeshRenderer backfaceRenderer = backfaceObject.AddComponent<MeshRenderer>();
            CopyRendererSettings(sourceRenderer, backfaceRenderer);

            _generatedObjects.Add(backfaceObject);
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Bake Interior Mesh Assets")]
    public void BakeInteriorMeshAssets()
    {
        EnsureFolderExists(bakedMeshFolder);
        RemoveExistingBakedBackfaces();

        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter sourceFilter in meshFilters)
        {
            MeshRenderer sourceRenderer = sourceFilter.GetComponent<MeshRenderer>();
            if (sourceRenderer == null || sourceFilter.sharedMesh == null || IsGeneratedObject(sourceFilter.gameObject))
            {
                continue;
            }

            Mesh reversedMesh = CreateReversedMesh(sourceFilter.sharedMesh);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                $"{bakedMeshFolder}/{SanitizeFileName(sourceFilter.gameObject.name)}_{SanitizeFileName(sourceFilter.sharedMesh.name)}_Interior.asset"
            );
            AssetDatabase.CreateAsset(reversedMesh, assetPath);

            GameObject backfaceObject = new GameObject($"{sourceFilter.gameObject.name}{GeneratedSuffix}");
            Undo.RegisterCreatedObjectUndo(backfaceObject, "Bake Interior Backface Mesh");
            backfaceObject.transform.SetParent(sourceFilter.transform, false);
            backfaceObject.layer = sourceFilter.gameObject.layer;

            MeshFilter backfaceFilter = backfaceObject.AddComponent<MeshFilter>();
            backfaceFilter.sharedMesh = reversedMesh;

            MeshRenderer backfaceRenderer = backfaceObject.AddComponent<MeshRenderer>();
            CopyRendererSettings(sourceRenderer, backfaceRenderer);
        }

        generateOnAwake = false;
        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
#endif

    private void OnDestroy()
    {
        ClearGeneratedObjects();
    }

    private void ClearGeneratedObjects()
    {
        for (int i = _generatedObjects.Count - 1; i >= 0; i--)
        {
            GameObject generatedObject = _generatedObjects[i];
            if (generatedObject != null)
            {
                Destroy(generatedObject);
            }
        }

        _generatedObjects.Clear();
    }

    private static bool IsGeneratedObject(GameObject candidate)
    {
        return candidate.name.EndsWith(GeneratedSuffix);
    }

    private static Mesh CreateReversedMesh(Mesh source)
    {
        Mesh reversed = Instantiate(source);
        reversed.name = $"{source.name} Interior Backfaces";

        Vector3[] normals = reversed.normals;
        for (int i = 0; i < normals.Length; i++)
        {
            normals[i] = -normals[i];
        }

        reversed.normals = normals;

        Vector4[] tangents = reversed.tangents;
        for (int i = 0; i < tangents.Length; i++)
        {
            tangents[i].w = -tangents[i].w;
        }

        reversed.tangents = tangents;

        for (int subMeshIndex = 0; subMeshIndex < reversed.subMeshCount; subMeshIndex++)
        {
            int[] triangles = reversed.GetTriangles(subMeshIndex);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                (triangles[i], triangles[i + 1]) = (triangles[i + 1], triangles[i]);
            }

            reversed.SetTriangles(triangles, subMeshIndex);
        }

        reversed.RecalculateBounds();
        return reversed;
    }

    private bool HasBakedBackfaces()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter meshFilter in meshFilters)
        {
            if (IsGeneratedObject(meshFilter.gameObject))
            {
                return true;
            }
        }

        return false;
    }

    private void CopyRendererSettings(MeshRenderer sourceRenderer, MeshRenderer targetRenderer)
    {
        targetRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
        targetRenderer.receiveShadows = receiveShadows;
        targetRenderer.shadowCastingMode = ShadowCastingMode.Off;
        targetRenderer.lightProbeUsage = sourceRenderer.lightProbeUsage;
        targetRenderer.reflectionProbeUsage = sourceRenderer.reflectionProbeUsage;
        targetRenderer.probeAnchor = sourceRenderer.probeAnchor;
        targetRenderer.renderingLayerMask = sourceRenderer.renderingLayerMask;
    }

#if UNITY_EDITOR
    private void RemoveExistingBakedBackfaces()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        for (int i = meshFilters.Length - 1; i >= 0; i--)
        {
            GameObject candidate = meshFilters[i].gameObject;
            if (IsGeneratedObject(candidate))
            {
                Undo.DestroyObjectImmediate(candidate);
            }
        }
    }

    private static void EnsureFolderExists(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string[] parts = folderPath.Split('/');
        string currentPath = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string nextPath = $"{currentPath}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(currentPath, parts[i]);
            }

            currentPath = nextPath;
        }
    }

    private static string SanitizeFileName(string value)
    {
        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalidChar, '_');
        }

        return value;
    }
#endif
}
