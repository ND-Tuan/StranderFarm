using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using ObserverPattern;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class CraftingStation : MonoBehaviour, IInteractable
{
    [Header("Power")]

    [SerializeField] private List<RecipeSO> availableRecipes = new List<RecipeSO>();
    [SerializeField] private string recipeLabel = "recipe";

    [SerializeField] private Transform _frame;
    [SerializeField] private Transform _laserHead;
    [SerializeField] private LineRenderer _laserLine;
    [SerializeField] private GameObject _cube;
    [SerializeField] private float craftingTimePerItem = 15f; // Thời gian chế tạo mỗi vật phẩm

    private InventoryController _inventory;
    private bool _isCrafting = false;
    private bool _isFrameDropping = false;
    private bool _isLaserHeadMoving = false;
    private float _craftingProgress;
    private readonly List<AsyncOperationHandle<RecipeSO>> _loadedRecipeHandles = new List<AsyncOperationHandle<RecipeSO>>();

    public string InteractMessage => "Chế tạo";

    public float CraftingProgress => _craftingProgress;

    private void Awake()
    {
        LoadRecipesFromAddressables();
    }

    private void Start()
    {
        _inventory = InventoryController.Instance;
    }

    private void OnDestroy()
    {
        foreach (AsyncOperationHandle<RecipeSO> handle in _loadedRecipeHandles)
        {
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
        }

        _loadedRecipeHandles.Clear();
    }

    private void LoadRecipesFromAddressables()
    {
        if (string.IsNullOrWhiteSpace(recipeLabel))
        {
            return;
        }

        var locationsHandle = Addressables.LoadResourceLocationsAsync(recipeLabel, typeof(RecipeSO));
        locationsHandle.WaitForCompletion();

        if (locationsHandle.Result == null || locationsHandle.Result.Count == 0)
        {
            Debug.LogWarning($"[{nameof(CraftingStation)}] No recipes found with Addressables label '{recipeLabel}'.", this);
            Addressables.Release(locationsHandle);
            return;
        }

        foreach (var location in locationsHandle.Result)
        {
            var recipeHandle = Addressables.LoadAssetAsync<RecipeSO>(location);
            RecipeSO recipe = recipeHandle.WaitForCompletion();

            if (recipe == null)
            {
                if (recipeHandle.IsValid())
                {
                    Addressables.Release(recipeHandle);
                }

                continue;
            }

            _loadedRecipeHandles.Add(recipeHandle);

            if (!availableRecipes.Contains(recipe))
            {
                availableRecipes.Add(recipe);
            }
        }

        Addressables.Release(locationsHandle);
    }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;

        if (_inventory == null)
            _inventory = InventoryController.Instance;

        UIController.Instance.DisplayCraftingScreen(this);
    }

    /// <summary>
    /// Lấy danh sách các công thức chế tạo có sẵn
    /// </summary>
    public List<RecipeSO> GetAvailableRecipes()
    {
        return new List<RecipeSO>(availableRecipes);
    }

    /// <summary>
    /// Kiểm tra xem inventory có đủ nguyên liệu để chế tạo không
    /// </summary>
    public bool CanCraft(RecipeSO recipe, int quantity)
    {
        if (recipe == null || quantity <= 0)
            return false;

        // Kiểm tra từng nguyên liệu
        foreach (var material in recipe.RequiredMaterials)
        {
            if (material == null || material.item == null) continue;

            int totalCount = GetItemCountInInventory(material.item);
            int neededCount = material.amount * quantity;

            if (totalCount < neededCount)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Lấy số lượng vật phẩm trong inventory
    /// </summary>
    private int GetItemCountInInventory(InventoryItem item)
    {
        int totalCount = 0;
        foreach (var cell in _inventory.inventoryCells)
        {
            if (cell.Item == item)
            {
                totalCount += cell.ItemsCount;
            }
        }
        return totalCount;
    }

    /// <summary>
    /// Bắt đầu chế tạo vật phẩm
    /// </summary>
    public void StartCrafting(RecipeSO recipe, int quantity)
    {
        if (_isCrafting || !CanCraft(recipe, quantity))
        {
            Debug.LogWarning("Không thể chế tạo: hoặc đang chế tạo hoặc không đủ nguyên liệu");
            return;
        }

        // Reset frame về vị trí mặc định 19
        ResetFramePosition();
        StartCoroutine(CraftingProcess(recipe, quantity));
    }

    private IEnumerator CraftingProcess(RecipeSO recipe, int quantity)
    {
        _isCrafting = true;
        _craftingProgress = 0f;
        float batchCraftingTime = Mathf.Max(0.01f, craftingTimePerItem);

        // Một batch chỉ chạy hoạt ảnh và tiến trình đúng một lần, không phụ thuộc số lượng.
        StartCoroutine(AnimateFrame(batchCraftingTime));
        StartCoroutine(AnimateLaserHead(batchCraftingTime));
        StartCoroutine(AnimateLaserLine(batchCraftingTime));

        // StartCrafting đã kiểm tra đủ nguyên liệu cho toàn bộ batch.
        ConsumeMaterials(recipe, quantity);

        float elapsedTime = 0f;
        while (elapsedTime < batchCraftingTime)
        {
            elapsedTime += Time.unscaledDeltaTime;
            _craftingProgress = Mathf.Clamp01(elapsedTime / batchCraftingTime);
            yield return null;
        }

        // Trả toàn bộ thành phẩm sau khi chu kỳ duy nhất hoàn tất.
        _inventory.AddItemsCount(recipe.ResultItem, quantity, out _);
        int craftedCount = quantity;

        _isCrafting = false;
        _craftingProgress = craftedCount > 0 ? 1f : 0f;

        Debug.Log($"Chế tạo hoàn thành: {craftedCount} {recipe.ResultItem.itemName}");

        // Thông báo hoàn thành
        UIController.Instance.OnCraftingComplete(craftedCount);
        
        // Reset vị trí frame
        ResetFramePosition();
    }

    /// <summary>
    /// Tiêu hao nguyên liệu từ inventory
    /// </summary>
    private void ConsumeMaterials(RecipeSO recipe, int quantity)
    {
        foreach (var material in recipe.RequiredMaterials)
        {
            if (material == null || material.item == null) continue;

            int amountToConsume = material.amount * quantity;

            // Tìm và tiêu hao vật phẩm
            foreach (var cell in _inventory.inventoryCells)
            {
                if (cell.Item == material.item && cell.ItemsCount > 0 && amountToConsume > 0)
                {
                    int toRemove = Mathf.Min(amountToConsume, cell.ItemsCount);
                    _inventory.UsingItem(toRemove, cell: cell);
                    amountToConsume -= toRemove;

                    if (amountToConsume <= 0)
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Dừng quá trình chế tạo
    /// </summary>
    public void StopCrafting()
    {
        if (_isCrafting)
        {
            StopAllCoroutines();
            _isCrafting = false;
            _craftingProgress = 0f;
            ResetFramePosition();
            _laserLine.enabled = false;
        }
    }

    /// <summary>
    /// Hoạt ảnh nâng frame: đầu tiên hạ từ 19 xuống 12.5 trong 2 giây, rồi nâng dần lên 19
    /// </summary>
    private IEnumerator AnimateFrame(float duration)
    {
        Vector3 framePos = _frame.localPosition;
        float startY = 19f;
        float minY = 12.5f;
        float elapsedTime = 0f;
        float dropDuration = 2f; // 2 giây để hạ
        float raiseDuration = duration - dropDuration; // Thời gian còn lại để nâng

        // Phase 1: Hạ frame từ 19 xuống 12.5
        _isFrameDropping = true;
        _cube.SetActive(false);
        while (elapsedTime < dropDuration && _isCrafting)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsedTime / dropDuration);
            
            framePos.y = Mathf.Lerp(startY, minY, progress);
            _frame.localPosition = framePos;
            
            yield return null;
        }
        _isFrameDropping = false;

        // Phase 2: Nâng frame từ 12.5 lên 19
        elapsedTime = 0f;
        _cube.SetActive(true);
        while (elapsedTime < raiseDuration && _isCrafting)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsedTime / raiseDuration);
            
            framePos.y = Mathf.Lerp(minY, startY, progress);
            _frame.localPosition = framePos;
            
            yield return null;
        }
        _cube.SetActive(false);
    }

    /// <summary>
    /// Hoạt ảnh laser head di chuyển ngẫu nhiên trong không gian xz từ -4 đến 4
    /// </summary>
    private IEnumerator AnimateLaserHead(float duration)
    {
        Vector3 laserHeadPos = _laserHead.localPosition;
        float timeSinceLastChange = 0f;
        float changeInterval = 0.3f; // Thay đổi hướng mỗi 0.3 giây
        Vector3 targetPos = laserHeadPos;
        float stopDistance = 0.1f; // Khoảng cách để coi là đã dừng

        while (_isCrafting)
        {
            timeSinceLastChange += Time.unscaledDeltaTime;
            
            if (timeSinceLastChange >= changeInterval)
            {
                timeSinceLastChange = 0f;
                // Vị trí ngẫu nhiên trong phạm vi xz từ -4 đến 4
                float randomX = Random.Range(-4f, 4f);
                float randomZ = Random.Range(-4f, 4f);
                targetPos = new Vector3(randomX, laserHeadPos.y, randomZ);
                _isLaserHeadMoving = true;
            }
            
            // Di chuyển mượt mà đến vị trí đích
            _laserHead.localPosition = Vector3.Lerp(_laserHead.localPosition, targetPos, Time.unscaledDeltaTime * 3f);
            
            // Kiểm tra xem đã đến gần vị trí đích chưa
            float distanceToTarget = Vector3.Distance(_laserHead.localPosition, targetPos);
            if (distanceToTarget < stopDistance)
            {
                _isLaserHeadMoving = false;
            }
            
            yield return null;
        }
    }

    /// <summary>
    /// Hoạt ảnh laser line bắn thỉnh thoảng tắt khi laser head di chuyển
    /// </summary>
    private IEnumerator AnimateLaserLine(float duration)
    {
        while (_isCrafting)
        {
            // Nếu frame đang hạ xuống thì tắt laser, còn lại laser bắn bình thường
            if (_isFrameDropping)
            {
                _laserLine.enabled = false;
            }
            else
            {
                // Tắt/bật laser line ngẫu nhiên (70% xác suất bật)
                _laserLine.enabled = Random.value > 0.3f;
            }
            
            // Cập nhật vị trí laser line
            // Điểm đầu luôn là vector 0
            _laserLine.SetPosition(0, Vector3.zero);
            
            // Điểm 2 là (0, 0, z) với z = (frame's y - 27) * 0.01
            float frameYPos = _frame.localPosition.y;
            float z = (frameYPos - 27) * 0.01f;
            _laserLine.SetPosition(1, new Vector3(0, 0, z));
            
            yield return new WaitForSecondsRealtime(0.08f);
        }
        
        // Tắt laser line khi chế tạo xong
        _laserLine.enabled = false;
    }

    /// <summary>
    /// Reset vị trí frame về vị trí mặc định (19)
    /// </summary>
    private void ResetFramePosition()
    {
        Vector3 framePos = _frame.localPosition;
        framePos.y = 19f;
        _frame.localPosition = framePos;
    }

    public bool IsCrafting => _isCrafting;

    

}
