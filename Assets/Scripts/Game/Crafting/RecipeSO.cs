using UnityEngine;

[CreateAssetMenu(fileName = "Recipe", menuName = "Scriptable Objects/Recipe")]
public class RecipeSO : ScriptableObject
{
    [SerializeField] private InventoryItem resultItem;
    [SerializeField] private MaterialAmount[] requiredMaterials;
    
    public InventoryItem ResultItem => resultItem;
    public MaterialAmount[] RequiredMaterials => requiredMaterials;
}

[System.Serializable] public class MaterialAmount
{
    public InventoryItem item;
    public int amount;
}