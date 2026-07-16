using DG.Tweening;
using System;
using UnityEngine;

// Handles chest interaction and lid animation. Chest keeps the stored data.
public class ChestOpener : MonoBehaviour, IInteractable
{
    [SerializeField] private Chest _chest;
    [SerializeField] private Transform _lid;
    [SerializeField] private float _openAngle = 60f;
    [SerializeField] private float _animationDuration = 0.25f;

    private Quaternion _closedRotation;
    private bool _isOpen;
    private bool _isOpening;

    public Chest Chest => _chest;
    public string InteractMessage => "Mo ruong";

    private void Awake()
    {
        if (_chest == null)
        {
            _chest = GetComponentInParent<Chest>();
        }

        if (_lid != null)
        {
            _closedRotation = _lid.localRotation;
        }
    }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;
        if (_chest == null || _chest.IsPreviewObject || _isOpening)
        {
            return;
        }

        OpenLid(() => UIController.Instance.DisplayChestScreen(this));
    }

    public void OpenLid(Action onComplete = null)
    {
        if (_lid == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (_isOpen)
        {
            onComplete?.Invoke();
            return;
        }

        _isOpen = true;
        _isOpening = true;
        _lid.DOKill();
        _lid.DOLocalRotateQuaternion(_closedRotation * Quaternion.Euler(0f, 0f, _openAngle), _animationDuration)
            .SetEase(Ease.OutSine)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _isOpening = false;
                onComplete?.Invoke();
            });
    }

    public void CloseLid()
    {
        if (_lid == null || (!_isOpen && !_isOpening))
        {
            return;
        }

        _isOpen = false;
        _isOpening = false;
        _lid.DOKill();
        _lid.DOLocalRotateQuaternion(_closedRotation, _animationDuration)
            .SetEase(Ease.InSine)
            .SetUpdate(true);
    }
}
