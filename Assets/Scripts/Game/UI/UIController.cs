using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class UIController : MonoBehaviour
{
    public static UIController Instance { get; private set; }
    public Color greenColor;
    public Color redColor;
    public Color blueColor;
    public Color orangeColor;
    
    [SerializeField] private Image HandModePanel;

    [Header("Damage Feedback")]
    [SerializeField, Min(0.01f)] private float damageFlashDuration = 0.16f;
    [SerializeField, Min(0.01f)] private float cameraShakeDuration = 0.18f;
    [SerializeField, Min(0f)] private float cameraShakeMagnitude = 0.08f;
    [SerializeField, Min(0.1f)] private float damageFeedbackCooldown = 1f;
    
    [Header("Amount Bar")]
    [SerializeField] private Slider EnergyAmountBar;
    [SerializeField] private TextMeshProUGUI EnergyAmountPercentageText;
    [SerializeField] private TextMeshProUGUI EnergyAmountText;
    [SerializeField] private TextMeshProUGUI EnergyAmountBarLabel;
    [SerializeField, Min(0.01f)] private float energyDisplayLerpSpeed = 8f;

    [Header("World Time")]
    [SerializeField] private TextMeshProUGUI WorldTimeText;

    [Header("Player Survival")]
    [SerializeField] private Slider HealthBar;
    [SerializeField] private TextMeshProUGUI HealthBarPercentageText;
    [SerializeField] private Slider HungerBar;
    [SerializeField] private TextMeshProUGUI HungerBarPercentageText;

    [Header("Player Assistant")]
    [SerializeField] private CanvasGroup AssistantPopupGroup;
    [SerializeField] private TextMeshProUGUI AssistantPopupText;
    [SerializeField, Min(0.1f)] private float assistantPopupFadeDuration = 0.25f;
    [SerializeField, Min(0.5f)] private float assistantPopupDefaultDuration = 4f;
  

    [Header("Main Panels")]
    [SerializeField] private GameObject BlurPanel;
    [SerializeField] private GameObject GameOverScreen;
    [SerializeField] private GameObject RespawnScreen;
    [SerializeField] private Button RespawnButton;

    [Header("Screens")]
    [SerializeField] private BioreactorUI BioreactorScreen;
    [SerializeField] private BioreactorUI CrystalReactorScreen;
    [SerializeField] private ChestUI ChestScreen;
    [SerializeField] private InventoryUI InventoryScreen;
    [SerializeField] private CraftingStationUI CraftingStationScreen;
    [SerializeField] private MerchantUI MerchantScreen;
    [SerializeField] private RoverTravelUI RoverScreen;
    [SerializeField] private NoteUI NoteScreen;
    [SerializeField] private EngineRepairUI EngineRepairScreen;

    private PlayerCharacterController _pendingRespawnPlayer;
    private Coroutine assistantPopupRoutine;
    private Coroutine deferredCursorRefreshRoutine;
    private Coroutine damageFeedbackRoutine;
    private Sequence assistantPopupSequence;
    private HandMode currentHandMode = HandMode.Interact;
    private bool damageFlashActive;
    private float lastDamageFeedbackTime = float.NegativeInfinity;
    private bool energyDisplayInitialized;
    private float displayedPower;
    private float targetPower;
    private float targetMaxPower = 1f;
    private float targetGenerationRate;
    private float targetConsumptionRate;
    private PauseMenuController pauseMenu;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        EnsureRespawnScreen();
        pauseMenu = GetComponent<PauseMenuController>();
        if (pauseMenu == null)
        {
            pauseMenu = gameObject.AddComponent<PauseMenuController>();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (pauseMenu != null && pauseMenu.IsOpen)
            {
                pauseMenu.HandleEscape();
            }
            else if (IsBlockingScreenOpen())
            {
                Close();
            }
            else if (pauseMenu != null)
            {
                pauseMenu.Open();
            }

            return;
        }

        if (pauseMenu != null && pauseMenu.IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            ToggleInventory();
        }

        UpdateSmoothedPowerStats();
    }

    private void Start()
    {
        SetHandMode(Hand.Instance != null ? Hand.Instance.CurrentMode : HandMode.Interact);
    }

    public void UpdatePowerStats(float currentPower, float maxPower, float generationRate, float consumptionRate)
    {
        targetPower = Mathf.Max(0f, currentPower);
        targetMaxPower = Mathf.Max(0.01f, maxPower);
        targetGenerationRate = generationRate;
        targetConsumptionRate = consumptionRate;

        if (!energyDisplayInitialized)
        {
            energyDisplayInitialized = true;
            displayedPower = targetPower;
            ApplyPowerStatsToUI();
        }
    }

    private void UpdateSmoothedPowerStats()
    {
        if (!energyDisplayInitialized)
        {
            return;
        }

        float lerpFactor = 1f - Mathf.Exp(-energyDisplayLerpSpeed * Time.unscaledDeltaTime);
        displayedPower = Mathf.Lerp(displayedPower, targetPower, lerpFactor);

        if (Mathf.Abs(displayedPower - targetPower) < 0.001f)
        {
            displayedPower = targetPower;
        }

        ApplyPowerStatsToUI();
    }

    private void ApplyPowerStatsToUI()
    {
        EnergyAmountText.text = $"{targetConsumptionRate:0.0}/ {targetGenerationRate:0.0}";
        float displayedPowerRatio = Mathf.Clamp01(displayedPower / targetMaxPower);
        EnergyAmountBar.value = displayedPowerRatio;
        EnergyAmountPercentageText.text = $"{displayedPowerRatio * 100f:0.0}%";
        if(targetConsumptionRate > targetGenerationRate)
        {

            EnergyAmountText.color = redColor; // Red color
            EnergyAmountBarLabel.color = redColor; // Red color
        }
        else
        {
            EnergyAmountText.color = blueColor; // Blue color
            EnergyAmountBarLabel.color = blueColor; // Blue color
        }

    }

    public void UpdateWorldTime(int day, float hour, bool isNight)
    {
        if (WorldTimeText == null)
        {
            return;
        }

        int totalMinutes = Mathf.FloorToInt(Mathf.Repeat(hour, 24f) * 60f);
        int displayHour = totalMinutes / 60;
        int displayMinute = totalMinutes % 60;
        string period = isNight ? "Night" : "Day";

        WorldTimeText.text = $"Day {day}  {displayHour:00}:{displayMinute:00}  {period}";
    }

    public void UpdatePlayerSurvival(float healthRatio, float hungerRatio)
    {
        if (HealthBar != null)
        {
            HealthBar.value = Mathf.Clamp01(healthRatio);
            HealthBarPercentageText.text = $"{Mathf.RoundToInt(healthRatio * 100)}%";
            
        }

        if (HungerBar != null)
        {
            HungerBar.value = Mathf.Clamp01(hungerRatio);
            if (HungerBarPercentageText != null)
            {
                HungerBarPercentageText.text = $"{Mathf.RoundToInt(hungerRatio * 100)}%";
            }
        }
    }

    public void SetHandMode(HandMode mode)
    {
        currentHandMode = mode;
        if (damageFlashActive)
        {
            return;
        }

        ApplyHandModeVisual();
    }

    private void ApplyHandModeVisual()
    {
        if (HandModePanel != null)
        {
            HandModePanel.gameObject.SetActive(currentHandMode != HandMode.Interact);
            if (currentHandMode == HandMode.Connect) HandModePanel.color = blueColor;
            else if (currentHandMode == HandMode.Demolish) HandModePanel.color = orangeColor;
        }
    }

    public void PlayPlayerDamageFeedback(Camera playerCamera)
    {
        if (Time.unscaledTime < lastDamageFeedbackTime + damageFeedbackCooldown)
        {
            return;
        }

        if (damageFeedbackRoutine != null)
        {
            return;
        }

        lastDamageFeedbackTime = Time.unscaledTime;
        damageFeedbackRoutine = StartCoroutine(PlayerDamageFeedbackRoutine(playerCamera));
    }

    private IEnumerator PlayerDamageFeedbackRoutine(Camera playerCamera)
    {
        damageFlashActive = true;
        if (HandModePanel != null)
        {
            HandModePanel.color = redColor;
            HandModePanel.gameObject.SetActive(true);
        }

        Transform cameraTransform = playerCamera != null ? playerCamera.transform : null;
        Vector3 appliedShakeOffset = Vector3.zero;
        float elapsed = 0f;
        float totalDuration = Mathf.Max(damageFlashDuration, cameraShakeDuration);

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (cameraTransform != null && elapsed <= cameraShakeDuration)
            {
                Vector3 cameraBasePosition = cameraTransform.localPosition - appliedShakeOffset;
                float strength = 1f - Mathf.Clamp01(elapsed / cameraShakeDuration);
                appliedShakeOffset = Random.insideUnitSphere * (cameraShakeMagnitude * strength);
                appliedShakeOffset.z *= 0.35f;
                cameraTransform.localPosition = cameraBasePosition + appliedShakeOffset;
            }
            else if (cameraTransform != null && appliedShakeOffset != Vector3.zero)
            {
                cameraTransform.localPosition -= appliedShakeOffset;
                appliedShakeOffset = Vector3.zero;
            }

            if (damageFlashActive && elapsed >= damageFlashDuration)
            {
                damageFlashActive = false;
                ApplyHandModeVisual();
            }

            yield return null;
        }

        if (cameraTransform != null)
        {
            cameraTransform.localPosition -= appliedShakeOffset;
        }

        damageFlashActive = false;
        ApplyHandModeVisual();
        damageFeedbackRoutine = null;
    }

    public bool IsBlockingScreenOpen()
    {
        return (RespawnScreen != null && RespawnScreen.activeSelf)
            || (GameOverScreen != null && GameOverScreen.activeSelf)
            || (InventoryScreen != null && InventoryScreen.IsOpen)
            || (BioreactorScreen != null && BioreactorScreen.gameObject.activeInHierarchy)
            || (CrystalReactorScreen != null && CrystalReactorScreen.gameObject.activeInHierarchy)
            || (ChestScreen != null && ChestScreen.gameObject.activeInHierarchy)
            || (CraftingStationScreen != null && CraftingStationScreen.gameObject.activeInHierarchy)
            || (MerchantScreen != null && MerchantScreen.gameObject.activeInHierarchy)
            || (RoverScreen != null && RoverScreen.gameObject.activeInHierarchy)
            || (NoteScreen != null && NoteScreen.gameObject.activeInHierarchy)
            || (EngineRepairScreen != null && EngineRepairScreen.gameObject.activeInHierarchy);
    }

    public bool IsPauseMenuOpen => pauseMenu != null && pauseMenu.IsOpen;

    public void ShowAssistantMessage(string message, float duration = -1f)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (AssistantPopupGroup == null || AssistantPopupText == null)
        {
            return;
        }

        if (assistantPopupRoutine != null)
        {
            StopCoroutine(assistantPopupRoutine);
        }

        assistantPopupSequence?.Kill();
        assistantPopupRoutine = StartCoroutine(ShowAssistantMessageRoutine(
            message,
            duration > 0f ? duration : assistantPopupDefaultDuration
        ));
    }

    private IEnumerator ShowAssistantMessageRoutine(string message, float duration)
    {
        AssistantPopupText.text = message;
        AssistantPopupGroup.gameObject.SetActive(true);
        AssistantPopupGroup.interactable = false;
        AssistantPopupGroup.blocksRaycasts = false;

        assistantPopupSequence = DOTween.Sequence()
            .SetUpdate(true)
            .Append(AssistantPopupGroup.DOFade(1f, assistantPopupFadeDuration));

        yield return new WaitForSecondsRealtime(duration);

        assistantPopupSequence?.Kill();
        assistantPopupSequence = DOTween.Sequence()
            .SetUpdate(true)
            .Append(AssistantPopupGroup.DOFade(0f, assistantPopupFadeDuration))
            .OnComplete(() => AssistantPopupGroup.gameObject.SetActive(false));

        yield return assistantPopupSequence.WaitForCompletion();
        assistantPopupRoutine = null;
    }

    public void DisplayGameOver()
    {
        DisplayRespawn(FindFirstObjectByType<PlayerCharacterController>());
    }

    public void DisplayRespawn(PlayerCharacterController player)
    {
        _pendingRespawnPlayer = player;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
         BlurPanel.SetActive(true);

        if (BlurPanel != null)
        {
            BlurPanel.SetActive(true);
        }

        if (GameOverScreen != null)
        {
            GameOverScreen.SetActive(false);
        }

        EnsureRespawnScreen();
        if (RespawnScreen != null)
        {
            RespawnScreen.SetActive(true);
        }
    }


    //Inventory UI Methods
    private void ToggleInventory()
    {
        if (InventoryScreen == null
            || (RespawnScreen != null && RespawnScreen.activeSelf)
            || (GameOverScreen != null && GameOverScreen.activeSelf))
        {
            return;
        }

        if (InventoryScreen.IsOpen)
        {
            // Context screens share the inventory. Closing it must close the whole UI,
            // otherwise the game remains paused with an invisible, locked cursor.
            if (IsContextScreenOpen()) Close();
            else HideInventory();
        }
        else
        {
            DisplayInventory();
        }
    }

    public void DisplayInventory()
    {
        if (InventoryScreen != null)
        {
            InventoryScreen.Show();
            if (BlurPanel != null) BlurPanel.SetActive(true);
            RefreshCursorState();
        }
    }

    public void HideInventory()
    {
        if (InventoryScreen != null)
        {
            InventoryScreen.Hide();
        }

        if (BlurPanel != null)
        {
            bool keepBlurVisible = (RespawnScreen != null && RespawnScreen.activeSelf)
                || (GameOverScreen != null && GameOverScreen.activeSelf)
                || IsContextScreenOpen();
            BlurPanel.SetActive(keepBlurVisible);
        }
        RefreshCursorState();
    }

    private bool IsContextScreenOpen()
    {
        return (BioreactorScreen != null && BioreactorScreen.gameObject.activeInHierarchy)
            || (CrystalReactorScreen != null && CrystalReactorScreen.gameObject.activeInHierarchy)
            || (ChestScreen != null && ChestScreen.gameObject.activeInHierarchy)
            || (CraftingStationScreen != null && CraftingStationScreen.gameObject.activeInHierarchy)
            || (MerchantScreen != null && MerchantScreen.gameObject.activeInHierarchy)
            || (RoverScreen != null && RoverScreen.gameObject.activeInHierarchy)
            || (NoteScreen != null && NoteScreen.gameObject.activeInHierarchy)
            || (EngineRepairScreen != null && EngineRepairScreen.gameObject.activeInHierarchy);
    }

    private void RefreshCursorState()
    {
        bool shouldShowCursor = (RespawnScreen != null && RespawnScreen.activeSelf)
            || (GameOverScreen != null && GameOverScreen.activeSelf)
            || (InventoryScreen != null && InventoryScreen.IsOpen)
            || IsContextScreenOpen();

        Cursor.lockState = shouldShowCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = shouldShowCursor;
    }

    private void ScheduleCursorRefresh()
    {
        if (deferredCursorRefreshRoutine != null)
        {
            StopCoroutine(deferredCursorRefreshRoutine);
        }

        deferredCursorRefreshRoutine = StartCoroutine(RefreshCursorNextFrame());
    }

    private IEnumerator RefreshCursorNextFrame()
    {
        // The Unity Editor can process Escape and release the cursor after Update.
        // Reapply the current UI state at the end of this frame and the next one so
        // the editor's Escape handling cannot overwrite the lock request.
        yield return new WaitForEndOfFrame();
        RefreshCursorState();
        yield return new WaitForEndOfFrame();
        deferredCursorRefreshRoutine = null;
        RefreshCursorState();
    }


    //Call display screen
    public void DisplayBioreactorScreen(Bioreactor bioreactor)
    {
        Time.timeScale = 0;
        BlurPanel.SetActive(true);
        BioreactorScreen.Show(new object[] { bioreactor});
        DisplayInventory();
    }

    public void DisplayCrystalReactorScreen(Bioreactor crystalReactor)
    {
        Time.timeScale = 0;
        BlurPanel.SetActive(true);
        CrystalReactorScreen.Show(new object[] { crystalReactor});
        DisplayInventory();
    }

    public void DisplayChestScreen(ChestOpener chestOpener)
    {
        if (ChestScreen == null)
        {
            chestOpener.CloseLid();
            return;
        }

        Time.timeScale = 0;
        BlurPanel.SetActive(true);
        ChestScreen.Show(new object[] { chestOpener });
        DisplayInventory();
    }
    
    public void UpdateBioreactorScreen(float progress)
    {
        BioreactorScreen.UpdateScreen(progress );
    }

    //Crafting Station UI Methods
    public void DisplayCraftingScreen(CraftingStation craftingStation)
    {
        Time.timeScale = 0;
        BlurPanel.SetActive(true);
        if (CraftingStationScreen != null)
        {
            CraftingStationScreen.Show(new object[] { craftingStation });
            DisplayInventory();
        }
    }

    public void UpdateCraftingProgress(int current, int total)
    {
        if (CraftingStationScreen != null)
        {
            CraftingStationScreen.UpdateCraftingProgress(current, total);
        }
    }

    public void OnCraftingComplete(int craftedCount)
    {
        if (CraftingStationScreen != null)
        {
            CraftingStationScreen.OnCraftingComplete(craftedCount);
        }
    }

    public void DisplayMerchantScreen(Merchant merchant)
    {
        Time.timeScale = 0f;
        BlurPanel.SetActive(true);

        if (MerchantScreen != null)
        {
            MerchantScreen.Show(new object[] { merchant });
            DisplayInventory();
        }
    }

    public void DisplayRoverScreen(Rover rover)
    {
        Time.timeScale = 0f;
        BlurPanel.SetActive(true);

        if (RoverScreen != null)
        {
            RoverScreen.Show(new object[] { rover });
            DisplayInventory();
        }
    }

    public void DisplayNoteScreen(Note note)
    {
        if (NoteScreen == null)
        {
            return;
        }

        Time.timeScale = 0f;
        BlurPanel.SetActive(true);
        NoteScreen.Show(new object[] { note });
        DisplayInventory();
    }

    public void DisplayEngineRepairScreen(Engine engine)
    {
        ResolveEngineRepairScreen();
        if (EngineRepairScreen == null)
        {
            Debug.LogWarning("No EngineRepairUI was found in the scene.", this);
            return;
        }

        Time.timeScale = 0f;
        if (BlurPanel != null)
        {
            BlurPanel.SetActive(true);
        }

        EngineRepairScreen.Show(new object[] { engine });
        DisplayInventory();
    }

    private void ResolveEngineRepairScreen()
    {
        if (EngineRepairScreen != null)
        {
            return;
        }

        EngineRepairUI[] screens = FindObjectsByType<EngineRepairUI>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        if (screens.Length > 0)
        {
            EngineRepairScreen = screens[0];
        }
    }

    public void OnClickShow(BasePanelController panel)
    {
        panel.Show();
    }

    public void OnClickCancel(BasePanelController panel)
    {
        panel.Hide();
        ScheduleCursorRefresh();
    }

    public void Close()
    {
        if (RespawnScreen != null && RespawnScreen.activeSelf)
        {
            return;
        }

        Time.timeScale = 1;
        BlurPanel.SetActive(false);
        if (BioreactorScreen != null)
            BioreactorScreen.Hide();
        if (CrystalReactorScreen != null)
            CrystalReactorScreen.Hide();
        if (ChestScreen != null)
            ChestScreen.Hide();
        if (CraftingStationScreen != null)
            CraftingStationScreen.Hide();
        if (MerchantScreen != null)
            MerchantScreen.Hide();
        if (RoverScreen != null)
            RoverScreen.Hide();
        if (NoteScreen != null)
            NoteScreen.Hide();
        if (EngineRepairScreen != null)
            EngineRepairScreen.Hide();
        
        HideInventory();

        RefreshCursorState();
        ScheduleCursorRefresh();
    }

    public void OnRespawnClicked()
    {
        InventoryController.Instance?.RemoveRandomItemStacks(1, 2);

        Time.timeScale = 1f;

        if (RespawnScreen != null)
        {
            RespawnScreen.SetActive(false);
        }

        if (BlurPanel != null)
        {
            BlurPanel.SetActive(false);
        }

        if (_pendingRespawnPlayer == null)
        {
            _pendingRespawnPlayer = FindFirstObjectByType<PlayerCharacterController>();
        }

        _pendingRespawnPlayer?.Respawn();
        _pendingRespawnPlayer = null;
        RefreshCursorState();
    }

    private void EnsureRespawnScreen()
    {

        if (RespawnButton != null)
        {
            RespawnButton.onClick.RemoveListener(OnRespawnClicked);
            RespawnButton.onClick.AddListener(OnRespawnClicked);
        }

        if (RespawnScreen != null)
        {
            RespawnScreen.SetActive(false);
        }
    }
    
}
