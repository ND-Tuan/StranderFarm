using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Crop : ItemObject
{
    [Header("Planting")]
    [SerializeField] private float _timeGrowing;
    [SerializeField] private Mesh[] _growthStages;

    [Header("Eating Animation")]
    [SerializeField] private Vector3 _mouthLocalOffset = new Vector3(0f, 0.25f, 0.2f);
    [SerializeField] private Vector3 _mouthLocalEulerAngles = new Vector3(-25f, 0f, 0f);
    [SerializeField, Min(0.01f)] private float _raiseDuration = 0.25f;
    [SerializeField, Min(0.01f)] private float _biteDuration = 0.12f;
    [SerializeField, Min(1)] private int _biteCount = 3;
    [SerializeField, Min(0f)] private float _biteMovement = 0.06f;

    private Coroutine _eatingRoutine;
    private bool _isEating;

    protected override void LeftClickBehaviour()
    {
        if (_isEating)
        {
            return;
        }

        if (float.IsNegativeInfinity(interactPos.x) &&
            float.IsNegativeInfinity(interactPos.y) &&
            float.IsNegativeInfinity(interactPos.z))
        {
            return;
        }

        if(Cursor.lockState != CursorLockMode.Locked)  return;

        // Get the Soil object at interactPos
        Collider[] colliders = Physics.OverlapSphere(interactPos, 0.1f);
        foreach (Collider collider in colliders)
        {
            Soild soil = collider.GetComponent<Soild>();
            if (soil != null && !soil._isInUse)
            {
                soil.SetCrops(inventoryCell.Item, _timeGrowing, _growthStages);
                InventoryController.Instance.UsingItem(1, inventoryCell);
                return;
            }
        }
    }

    protected override void RightClickBehaviour()
    {
        if (_isEating
            || Cursor.lockState != CursorLockMode.Locked
            || inventoryCell == null
            || !(inventoryCell.Item is FoodItem food))
        {
            return;
        }

        PlayerSurvival survival = FindFirstObjectByType<PlayerSurvival>();
        if (survival != null && survival.CurrentHunger < survival.MaximumHunger)
        {
            _eatingRoutine = StartCoroutine(EatAnimation(survival, food, inventoryCell));
        }
    }

    protected override void OnDisable()
    {
        if (_eatingRoutine != null)
        {
            StopCoroutine(_eatingRoutine);
            _eatingRoutine = null;
        }

        _isEating = false;
        base.OnDisable();
    }

    private IEnumerator EatAnimation(
        PlayerSurvival survival,
        FoodItem food,
        InventoryCell sourceCell
    )
    {
        _isEating = true;

        Vector3 startPosition = transform.localPosition;
        Quaternion startRotation = transform.localRotation;
        Vector3 mouthPosition = startPosition + _mouthLocalOffset;
        Quaternion mouthRotation = Quaternion.Euler(_mouthLocalEulerAngles);

        yield return AnimateTransform(
            startPosition,
            mouthPosition,
            startRotation,
            mouthRotation,
            _raiseDuration
        );

        for (int i = 0; i < _biteCount; i++)
        {
            Vector3 bitePosition = mouthPosition + Vector3.down * _biteMovement;
            yield return AnimateTransform(
                mouthPosition,
                bitePosition,
                mouthRotation,
                mouthRotation,
                _biteDuration
            );
            yield return AnimateTransform(
                bitePosition,
                mouthPosition,
                mouthRotation,
                mouthRotation,
                _biteDuration
            );
        }

        if (survival != null && sourceCell != null && sourceCell.Item == food
            && survival.ConsumeFood(food))
        {
            InventoryController.Instance.UsingItem(1, sourceCell);
        }

        if (gameObject.activeInHierarchy)
        {
            yield return AnimateTransform(
                transform.localPosition,
                startPosition,
                transform.localRotation,
                startRotation,
                _raiseDuration
            );
        }

        _isEating = false;
        _eatingRoutine = null;
    }

    private IEnumerator AnimateTransform(
        Vector3 fromPosition,
        Vector3 toPosition,
        Quaternion fromRotation,
        Quaternion toRotation,
        float duration
    )
    {
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / safeDuration));
            transform.localPosition = Vector3.LerpUnclamped(fromPosition, toPosition, progress);
            transform.localRotation = Quaternion.SlerpUnclamped(fromRotation, toRotation, progress);
            yield return null;
        }

        transform.localPosition = toPosition;
        transform.localRotation = toRotation;
    }

    public Mesh[] GetGrowState()
    {
        return _growthStages;
    }
    
    public float GetTimeGrowing()
    {
        return _timeGrowing;
    }


 
}
