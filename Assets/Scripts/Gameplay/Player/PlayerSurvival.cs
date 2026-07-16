using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public class PlayerSurvival : MonoBehaviour
{
    [Header("Hunger")]
    [SerializeField, Min(1f)] private float _maximumHunger = 100f;
    [SerializeField, Min(0f)] private float _hungerDrainPerSecond = 0.25f;

    [Header("Health Regeneration")]
    [SerializeField, Min(0f)] private float _healthRegenerationPerSecond = 1f;
    [SerializeField, Min(0f)] private float _hungerConsumedPerHealth = 1f;
    [SerializeField, Range(0f, 1f)] private float _minimumHungerRatioForRegeneration = 0.5f;

    [Header("Starvation")]
    [SerializeField, Min(0f)] private float _starvationDamagePerSecond = 2f;

    private Health _health;
    private float _currentHunger;

    public float CurrentHunger => _currentHunger;
    public float MaximumHunger => _maximumHunger;
    public float HungerRatio => _maximumHunger > 0f ? _currentHunger / _maximumHunger : 0f;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _currentHunger = _maximumHunger;
    }

    private void Update()
    {
        if (_health.CurrentHealth <= 0f)
        {
            UpdateUI();
            return;
        }

        _currentHunger = Mathf.Max(0f, _currentHunger - _hungerDrainPerSecond * Time.deltaTime);

        if (HungerRatio > _minimumHungerRatioForRegeneration
            && _health.CurrentHealth < _health.MaxHealth)
        {
            RegenerateHealth();
        }
        else if (_currentHunger <= 0f)
        {
            _health.TakeDamage(_starvationDamagePerSecond * Time.deltaTime, gameObject);
        }

        UpdateUI();
    }

    public bool ConsumeFood(FoodItem food)
    {
        if (food == null || _currentHunger >= _maximumHunger)
        {
            return false;
        }

        _currentHunger = Mathf.Min(_maximumHunger, _currentHunger + Mathf.Max(0f, food.healAmount));
        UpdateUI();
        return true;
    }

    public void SetHunger(float hunger)
    {
        _currentHunger = Mathf.Clamp(hunger, 0f, _maximumHunger);
        UpdateUI();
    }

    public void ResetSurvival()
    {
        _currentHunger = _maximumHunger;
        UpdateUI();
    }

    private void RegenerateHealth()
    {
        float minimumHungerForRegeneration = _maximumHunger
                                             * Mathf.Clamp01(_minimumHungerRatioForRegeneration);
        float availableHunger = Mathf.Max(0f, _currentHunger - minimumHungerForRegeneration);
        if (availableHunger <= 0f)
        {
            return;
        }

        float requestedHeal = Mathf.Min(
            _healthRegenerationPerSecond * Time.deltaTime,
            _health.MaxHealth - _health.CurrentHealth
        );
        float hungerCost = requestedHeal * _hungerConsumedPerHealth;

        if (hungerCost > availableHunger && _hungerConsumedPerHealth > 0f)
        {
            requestedHeal = availableHunger / _hungerConsumedPerHealth;
            hungerCost = availableHunger;
        }

        _currentHunger = Mathf.Max(0f, _currentHunger - hungerCost);
        _health.Heal(requestedHeal);
    }

    private void UpdateUI()
    {
        if (UIController.Instance != null)
        {
            UIController.Instance.UpdatePlayerSurvival(_health.GetRatio(), HungerRatio);
        }
    }
}
