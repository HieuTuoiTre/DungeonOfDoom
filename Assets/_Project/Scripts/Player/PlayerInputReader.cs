using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonOfDoom
{
    /// <summary>
    /// Reads Unity Input System actions from the "Player" map and exposes clean properties and events.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap _playerMap;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _dashAction;
        private InputAction _fireAction;
        private InputAction _aimAction;
        private InputAction _scrollWeaponAction;
        private InputAction _weapon1Action;
        private InputAction _weapon2Action;
        private InputAction _weapon3Action;
        private InputAction _pauseAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 AimScreenPosition { get; private set; }
        public bool IsFireHeld { get; private set; }

        public event Action OnJumpPressed;
        public event Action OnJumpReleased;
        public event Action OnDashPressed;
        public event Action<int> OnWeaponSlotRequested;
        public event Action<int> OnWeaponScroll;
        public event Action OnPausePressed;

        private void Awake()
        {
            if (inputActions == null)
            {
                Debug.LogError($"[{nameof(PlayerInputReader)}] InputActionAsset is not assigned.", this);
                return;
            }

            _playerMap = inputActions.FindActionMap("Player", true);
            _moveAction = _playerMap.FindAction("Move", true);
            _jumpAction = _playerMap.FindAction("Jump", true);
            _dashAction = _playerMap.FindAction("Dash", true);
            _fireAction = _playerMap.FindAction("Fire", true);
            _aimAction = _playerMap.FindAction("Aim", true);
            _scrollWeaponAction = _playerMap.FindAction("ScrollWeapon", true);
            _weapon1Action = _playerMap.FindAction("Weapon1", true);
            _weapon2Action = _playerMap.FindAction("Weapon2", true);
            _weapon3Action = _playerMap.FindAction("Weapon3", true);
            _pauseAction = _playerMap.FindAction("Pause", true);
        }

        private void OnEnable()
        {
            if (_playerMap == null)
            {
                return;
            }

            _jumpAction.performed += HandleJumpPerformed;
            _jumpAction.canceled += HandleJumpCanceled;
            _dashAction.performed += HandleDashPerformed;
            _fireAction.performed += HandleFireStarted;
            _fireAction.canceled += HandleFireCanceled;
            _scrollWeaponAction.performed += HandleScrollPerformed;
            _weapon1Action.performed += HandleWeapon1;
            _weapon2Action.performed += HandleWeapon2;
            _weapon3Action.performed += HandleWeapon3;
            _pauseAction.performed += HandlePause;

            _playerMap.Enable();
        }

        private void OnDisable()
        {
            if (_playerMap == null)
            {
                return;
            }

            _jumpAction.performed -= HandleJumpPerformed;
            _jumpAction.canceled -= HandleJumpCanceled;
            _dashAction.performed -= HandleDashPerformed;
            _fireAction.performed -= HandleFireStarted;
            _fireAction.canceled -= HandleFireCanceled;
            _scrollWeaponAction.performed -= HandleScrollPerformed;
            _weapon1Action.performed -= HandleWeapon1;
            _weapon2Action.performed -= HandleWeapon2;
            _weapon3Action.performed -= HandleWeapon3;
            _pauseAction.performed -= HandlePause;

            _playerMap.Disable();
            MoveInput = Vector2.zero;
            IsFireHeld = false;
        }

        private void Update()
        {
            if (_playerMap == null || !_playerMap.enabled || !_moveAction.enabled)
            {
                return;
            }

            MoveInput = _moveAction.ReadValue<Vector2>();
            AimScreenPosition = _aimAction.ReadValue<Vector2>();
        }

        public void SetGameplayEnabled(bool enabled)
        {
            if (_playerMap == null)
            {
                return;
            }

            SetActionEnabled(_moveAction, enabled);
            SetActionEnabled(_jumpAction, enabled);
            SetActionEnabled(_dashAction, enabled);
            SetActionEnabled(_fireAction, enabled);
            SetActionEnabled(_aimAction, enabled);
            SetActionEnabled(_scrollWeaponAction, enabled);
            SetActionEnabled(_weapon1Action, enabled);
            SetActionEnabled(_weapon2Action, enabled);
            SetActionEnabled(_weapon3Action, enabled);

            // Keep Pause (Esc) enabled so the user can toggle Pause and Resume cleanly.
            if (!_pauseAction.enabled)
            {
                _pauseAction.Enable();
            }

            if (!enabled)
            {
                MoveInput = Vector2.zero;
                IsFireHeld = false;
            }
        }

        private static void SetActionEnabled(InputAction action, bool enabled)
        {
            if (action == null)
            {
                return;
            }

            if (enabled)
            {
                if (!action.enabled) action.Enable();
            }
            else if (action.enabled)
            {
                action.Disable();
            }
        }

        private void HandleJumpPerformed(InputAction.CallbackContext ctx) => OnJumpPressed?.Invoke();
        private void HandleJumpCanceled(InputAction.CallbackContext ctx) => OnJumpReleased?.Invoke();
        private void HandleDashPerformed(InputAction.CallbackContext ctx) => OnDashPressed?.Invoke();
        private void HandleFireStarted(InputAction.CallbackContext ctx) => IsFireHeld = true;
        private void HandleFireCanceled(InputAction.CallbackContext ctx) => IsFireHeld = false;
        private void HandleWeapon1(InputAction.CallbackContext ctx) => OnWeaponSlotRequested?.Invoke(0);
        private void HandleWeapon2(InputAction.CallbackContext ctx) => OnWeaponSlotRequested?.Invoke(1);
        private void HandleWeapon3(InputAction.CallbackContext ctx) => OnWeaponSlotRequested?.Invoke(2);
        private void HandlePause(InputAction.CallbackContext ctx) => OnPausePressed?.Invoke();

        private void HandleScrollPerformed(InputAction.CallbackContext ctx)
        {
            float y = ctx.ReadValue<Vector2>().y;
            if (Mathf.Abs(y) > 0.01f)
            {
                OnWeaponScroll?.Invoke(y > 0f ? -1 : 1);
            }
        }
    }
}
