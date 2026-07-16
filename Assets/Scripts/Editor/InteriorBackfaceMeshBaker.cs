#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class InteriorBackfaceMeshBaker
{
    [MenuItem("Tools/Rendering/Bake Selected Interior Backface Meshes")]
    public static void BakeSelected()
    {
        foreach (GameObject selectedObject in Selection.gameObjects)
        {
            InteriorBackfaceMesh baker = selectedObject.GetComponentInParent<InteriorBackfaceMesh>();
            if (baker != null)
            {
                baker.BakeInteriorMeshAssets();
            }
        }
    }

    [MenuItem("Tools/Rendering/Bake Selected Interior Backface Meshes", true)]
    public static bool CanBakeSelected()
    {
        foreach (GameObject selectedObject in Selection.gameObjects)
        {
            if (selectedObject.GetComponentInParent<InteriorBackfaceMesh>() != null)
            {
                return true;
            }
        }

        return false;
    }
}
#endif
