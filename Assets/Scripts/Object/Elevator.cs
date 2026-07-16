using UnityEngine;
using System.Collections;

public class Elevator : MonoBehaviour, IInteractable
{
    [Header("Elevator")]
    [SerializeField] private Transform _plate;
    [SerializeField] private Transform _playerStandPoint;
    [SerializeField] private float _bottomY = -0.5f;
    [SerializeField] private float _topY = 3.14f;
    [SerializeField, Min(0.01f)] private float _moveDuration = 3f;

    [Header("Player")]
    [SerializeField] private PlayerCharacterController _player;

    private Coroutine _moveRoutine;
    private PlayerInputHandler _playerInput;
    private Transform _originalPlayerParent;
    private bool _playerAttached;

    public string InteractMessage => "Use elevator";

    private void Awake()
    {
        if (_plate == null)
        {
            _plate = transform;
        }
    }

    private void OnDisable()
    {
        if (_moveRoutine != null)
        {
            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
        }

        ReleasePlayer();
    }

    public void TakeAction()
    {
        if (!Hand.IsInteractMode) return;
        if (_moveRoutine != null)
        {
            return;
        }

        ResolvePlayer();
        if (_player == null)
        {
            Debug.LogWarning($"{name} cannot move because no player was found.", this);
            return;
        }

        _moveRoutine = StartCoroutine(MoveElevator());
    }

    private IEnumerator MoveElevator()
    {
        AttachPlayerToPlate();

        Vector3 startPosition = _plate.localPosition;
        float targetY = Mathf.Abs(startPosition.y - _bottomY) <= Mathf.Abs(startPosition.y - _topY)
            ? _topY
            : _bottomY;
        Vector3 targetPosition = new Vector3(startPosition.x, targetY, startPosition.z);

        float elapsed = 0f;
        while (elapsed < _moveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _moveDuration));
            _plate.localPosition = Vector3.LerpUnclamped(startPosition, targetPosition, progress);
            yield return null;
        }

        _plate.localPosition = targetPosition;
        ReleasePlayer();
        _moveRoutine = null;
    }

    private void AttachPlayerToPlate()
    {
        Transform playerTransform = _player.transform;
        _originalPlayerParent = playerTransform.parent;
        _playerAttached = true;

        CharacterController controller = _player.GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        playerTransform.position = _playerStandPoint != null ? _playerStandPoint.position : _plate.position;

        if (controller != null)
        {
            controller.enabled = true;
        }

        _player.CharacterVelocity = Vector3.zero;
        playerTransform.SetParent(_plate, true);

        if (_playerInput != null)
        {
            _playerInput.SetMovementInputLocked(true);
        }
    }

    private void ReleasePlayer()
    {
        if (!_playerAttached)
        {
            return;
        }

        if (_player != null)
        {
            _player.CharacterVelocity = Vector3.zero;
            _player.transform.SetParent(_originalPlayerParent, true);
        }

        if (_playerInput != null)
        {
            _playerInput.SetMovementInputLocked(false);
        }

        _originalPlayerParent = null;
        _playerAttached = false;
    }

    private void ResolvePlayer()
    {
        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerCharacterController>();
        }

        if (_playerInput == null && _player != null)
        {
            _playerInput = _player.GetComponent<PlayerInputHandler>();
        }
    }
}
