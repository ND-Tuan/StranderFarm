using UnityEngine;
using System.Collections;

public class Bioreactor : MonoBehaviour, IInteractable, IPowerGenerator
{
    [Header("Bioreactor")]  
    [SerializeField] private float powerGenerationAmount = 5f;
    [SerializeField] private float generationInterval = 1f; // Time in seconds between power generation
    [SerializeField, Range(0f, 1f)] private float progress;

    [SerializeField] Transform TopPart;
    [SerializeField] AutoRotating autorotating;
    [SerializeField] private float inactiveTopPartY = 1f;
    [SerializeField] private float activeTopPartY = 30f;
    [SerializeField, Min(0f)] private float topPartMoveSpeed = 30f;


    [SerializeField] private Chest _chest;
    
    private bool _isGeneratingPower = false;
    private bool _isPowerGenerationRegistered = false;
    private bool _isOperationalVisualActive = false;
    private Coroutine _generationRoutine;

    public string InteractMessage => throw new System.NotImplementedException();
    public float Progress => progress;
    public Chest FuelStorage => _chest;
    public bool IsGeneratingPower => _isGeneratingPower;
    public float PowerGenerationRate => powerGenerationAmount;

    private void Awake()
    {
        SetOperationalVisual(false);
        SetTopPartY(inactiveTopPartY);
    }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;
        if(_chest.IsPreviewObject )
        {
            return;
        }
        
        DisplayUI();
    }

    protected virtual void DisplayUI()
    {
        UIController.Instance.DisplayBioreactorScreen(this);
    }

    private void OnEnable()
    {
        _chest.callback += OnChestUpdated;

        OnChestUpdated();
    }

    private void OnChestUpdated()
    {
        TryStartGenerating();
    }

    private void Update()
    {
        TryStartGenerating();
        UpdateTopPartPosition();
    }

    private IEnumerator GeneratePower()
    {
        while (CheckFuel())
        {
            _isGeneratingPower = true;
            SetOperationalVisual(true);
            RegisterPowerGeneration();

            if (GameManager.Instance == null || !GameManager.Instance.IsPowerGeneratorActive(this))
            {
                _isGeneratingPower = false;
                progress = 0f;
                SetOperationalVisual(false);
                yield return null;
                continue;
            }

            ConsumeFuel();

            progress = 0f;
            float elapsedTime = 0f;
            float interval = Mathf.Max(0.01f, generationInterval);

            while (elapsedTime < interval)
            {
                elapsedTime += Time.unscaledDeltaTime;
                progress = Mathf.Clamp01(elapsedTime / interval);
                yield return null;
            }

            progress = 1f;
        }

        _isGeneratingPower = false;
        _generationRoutine = null;
        progress = 0f;
        SetOperationalVisual(false);
        UnregisterPowerGeneration();
    }

    private bool CheckFuel()
    {
        var cells = _chest.GetCells();
        return cells.Exists(cell => cell.item != null && cell.itemsCount > 0);
    }

    private void ConsumeFuel()
    {
        var cells = _chest.GetCells();
        var fuelCell = cells.Find(cell => cell.item != null);
        
        if (fuelCell != null)
        {
            fuelCell.itemsCount--;
            if (fuelCell.itemsCount <= 0)
            {
                fuelCell.item = null;
            }
            _chest.SaveItems(cells);
            _chest.UpdateStorage();
        }
    }

    void OnDisable()
    {
        _chest.callback -= OnChestUpdated;
        _isGeneratingPower = false;
        _generationRoutine = null;
        StopAllCoroutines();
        SetOperationalVisual(false);
        SetTopPartY(inactiveTopPartY);
        UnregisterPowerGeneration();
    }

    private void RegisterPowerGeneration()
    {
        if (_isPowerGenerationRegistered || GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.RegisterPowerGenerator(this);
        _isPowerGenerationRegistered = true;
    }

    private void TryStartGenerating()
    {
        if (_generationRoutine != null || !CheckFuel())
        {
            return;
        }

        _generationRoutine = StartCoroutine(GeneratePower());
    }

    private void UnregisterPowerGeneration()
    {
        if (!_isPowerGenerationRegistered || GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.UnregisterPowerGenerator(this);
        _isPowerGenerationRegistered = false;
    }

    private void SetOperationalVisual(bool isActive)
    {
        _isOperationalVisualActive = isActive;

        if (autorotating != null)
        {
            if (isActive)
            {
                autorotating.ResumeRotating();
            }
            else
            {
                autorotating.StopRotating();
            }
        }
    }

    private void UpdateTopPartPosition()
    {
        if (TopPart == null)
        {
            return;
        }

        float targetY = _isOperationalVisualActive ? activeTopPartY : inactiveTopPartY;
        float newY = Mathf.MoveTowards(
            TopPart.localPosition.y,
            targetY,
            Mathf.Max(0f, topPartMoveSpeed) * Time.deltaTime
        );

        SetTopPartY(newY);
    }

    private void SetTopPartY(float y)
    {
        if (TopPart == null)
        {
            return;
        }

        Vector3 position = TopPart.localPosition;
        position.y = y;
        TopPart.localPosition = position;
    }

}
