using UnityEditor;

[CustomEditor(typeof(InventoryItem), true)]
public class InventoryItemEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
    }
}
