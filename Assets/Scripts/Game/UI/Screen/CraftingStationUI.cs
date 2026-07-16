using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingStationUI : BasePanelController
{
    [Header("Recipe List")]
    [SerializeField] private Transform recipesContainer;
    [SerializeField] private GameObject recipeButtonPrefab;
    [SerializeField] private Color recipeNormalColor = new Color(0.7f, 0.7f, 0.7f, 0.57f);
    [SerializeField] private Color recipeUnavailableColor = new Color(0.35f, 0.35f, 0.35f, 0.75f);

    [Header("Quantity")]
    [SerializeField] private TextMeshProUGUI quantityInputText;
    [SerializeField] private Button craftButton;
    [SerializeField] private Button increaseButton;
    [SerializeField] private Button decreaseButton;

    [Header("Details")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private List<CraftingSlot> _slots = new List<CraftingSlot>();

    private readonly Dictionary<RecipeSO, CraftingSlot> _recipeSlots =
        new Dictionary<RecipeSO, CraftingSlot>();

    private CraftingStation _craftingStation;
    private RecipeSO _selectedRecipe;
    private int _selectedQuantity = 1;
    private InventoryController _inventory;

    private void Awake()
    {
        if (craftButton != null)
        {
            craftButton.onClick.AddListener(OnCraftButtonPressed);
        }

        if (increaseButton != null)
        {
            increaseButton.onClick.AddListener(IncreaseQuantity);
        }

        if (decreaseButton != null)
        {
            decreaseButton.onClick.AddListener(DecreaseQuantity);
        }
    }

    private void Start()
    {
        _inventory = InventoryController.Instance;
    }

    private void Update()
    {
        if (_craftingStation == null)
        {
            return;
        }

        UpdateCraftingProgress(_craftingStation.CraftingProgress);
        if (craftButton != null)
        {
            craftButton.interactable = !_craftingStation.IsCrafting
                && _craftingStation.CanCraft(_selectedRecipe, _selectedQuantity);

            statusText.text = _craftingStation.IsCrafting
                ? $"STATUS: CRAFTING"
                : "STATUS: READY";
        }
    }

    public override void Show(object[] data = null)
    {
        base.Show(data);
        _inventory = InventoryController.Instance;
        _craftingStation = data != null && data.Length > 0 ? data[0] as CraftingStation : null;

        if (_craftingStation != null)
        {
            LoadRecipes();
            UpdateCraftingProgress(_craftingStation.CraftingProgress);
        }
    }

    private void LoadRecipes()
    {
        if (recipesContainer == null || recipeButtonPrefab == null)
        {
            Debug.LogError($"{name} is missing recipesContainer or recipeButtonPrefab.", this);
            return;
        }

        foreach (Transform child in recipesContainer)
        {
            Destroy(child.gameObject);
        }

        _recipeSlots.Clear();
        List<RecipeSO> recipes = _craftingStation.GetAvailableRecipes();
        foreach (RecipeSO recipe in recipes)
        {
            if (recipe == null)
            {
                continue;
            }

            GameObject buttonObject = Instantiate(recipeButtonPrefab, recipesContainer);
            CraftingSlot slot = buttonObject.GetComponent<CraftingSlot>();
            if (slot == null)
            {
                Debug.LogError($"{recipeButtonPrefab.name} requires a CraftingSlot component.", recipeButtonPrefab);
                Destroy(buttonObject);
                continue;
            }

            Button button = buttonObject.GetComponent<Button>();
            if (button == null)
            {
                button = buttonObject.AddComponent<Button>();
            }
            
            RecipeSO capturedRecipe = recipe;
            button.onClick.AddListener(() => SelectRecipe(capturedRecipe));
            _recipeSlots[recipe] = slot;

            if (recipe.ResultItem != null)
            {
                slot.SetInfoItem(recipe.ResultItem);

                if (slot.icon != null)
                {
                    slot.icon.sprite = recipe.ResultItem.icon;
                }

                
            }
        }

        if (recipes.Count > 0)
        {
            SelectRecipe(recipes[0]);
        }
    }

    private void SelectRecipe(RecipeSO recipe)
    {
        if (recipe == null)
        {
            return;
        }

        _selectedRecipe = recipe;
        _selectedQuantity = 1;
        UpdateRecipeSelectionVisuals();
        UpdateQuantityDisplay();
    }

    private void UpdateRecipeSelectionVisuals()
    {
        foreach (KeyValuePair<RecipeSO, CraftingSlot> entry in _recipeSlots)
        {
            CraftingSlot slot = entry.Value;
            if (slot == null || slot.slotBackground == null)
            {
                continue;
            }

            slot.slotBackground.color = CalculateMaxCraftable(entry.Key) > 0
                    ? recipeNormalColor
                    : recipeUnavailableColor;
        }
    }

    private int CalculateMaxCraftable(RecipeSO recipe)
    {
        if (recipe == null || recipe.RequiredMaterials == null)
        {
            return 0;
        }

        int maximum = int.MaxValue;
        foreach (MaterialAmount material in recipe.RequiredMaterials)
        {
            if (material == null || material.item == null || material.amount <= 0)
            {
                continue;
            }

            maximum = Mathf.Min(maximum, GetItemCountInInventory(material.item) / material.amount);
        }

        return maximum == int.MaxValue ? 0 : maximum;
    }

    private int GetItemCountInInventory(InventoryItem item)
    {
        return _inventory != null ? _inventory.GetItemCount(item) : 0;
    }

    private void DisplayIngredients(RecipeSO recipe)
    {
        if (_slots == null || _slots.Count < 4)
        {
            Debug.LogError($"{name} requires at least 4 CraftingSlot references.", this);
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            if (recipe != null && recipe.RequiredMaterials != null && i < recipe.RequiredMaterials.Length)
            {
                MaterialAmount material = recipe.RequiredMaterials[i];
                if (material != null && material.item != null)
                {
                    _slots[i].SetItem(
                        material.item,
                        material.item.icon,
                        GetItemCountInInventory(material.item),
                        material.amount * _selectedQuantity
                    );
                    continue;
                }
            }

            _slots[i].Clear();
        }

        if (recipe != null && recipe.ResultItem != null)
        {
            _slots[3].SetResult(recipe.ResultItem, recipe.ResultItem.icon, _selectedQuantity);
        }
        else
        {
            _slots[3].Clear();
        }
    }

    private void IncreaseQuantity()
    {
        _selectedQuantity++;
        UpdateQuantityDisplay();
    }

    private void DecreaseQuantity()
    {
        _selectedQuantity = Mathf.Max(1, _selectedQuantity - 1);
        UpdateQuantityDisplay();
    }

    private void UpdateQuantityDisplay()
    {
        if (quantityInputText != null)
        {
            quantityInputText.text = _selectedQuantity.ToString();
        }

        if (craftButton != null)
        {
            craftButton.interactable = _craftingStation != null
                && !_craftingStation.IsCrafting
                && _craftingStation.CanCraft(_selectedRecipe, _selectedQuantity);
        }

        DisplayIngredients(_selectedRecipe);
    }

    private void OnCraftButtonPressed()
    {
        if (_craftingStation == null || _selectedRecipe == null || _selectedQuantity <= 0)
        {
            return;
        }

        _craftingStation.StartCrafting(_selectedRecipe, _selectedQuantity);
    }

    public void UpdateCraftingProgress(int current, int total)
    {
        UpdateCraftingProgress(total > 0 ? (float)current / total : 0f);
    }

    public void UpdateCraftingProgress(float progress)
    {
        if (progressSlider != null)
        {
            progressSlider.value = Mathf.Clamp01(progress);
        }
    }

    public void OnCraftingComplete(int craftedCount)
    {
        UpdateQuantityDisplay();
        UpdateRecipeSelectionVisuals();
        Debug.Log($"Crafting completed: {craftedCount} item(s).");
    }
}
