using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Elevator.Input
{
    /// <summary>
    /// Single entry point for player input. Gameplay scripts read this asset instead of
    /// polling devices, so input can be rebound, disabled or replayed in one place.
    /// Continuous values are exposed as properties; discrete presses as events.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Input/Input Reader", fileName = "InputReader")]
    public sealed class InputReaderSO : ScriptableObject
    {
        private const string GameplayMap = "Gameplay";

        [SerializeField] private InputActionAsset actions;

        private InputActionMap _gameplay;
        private InputAction _move;
        private InputAction _shootDirection;
        private InputAction _fire;
        private InputAction _point;
        private InputAction _skillMobility;
        private InputAction _skillControl;
        private InputAction _skillUtility;
        private InputAction _pause;
        private InputAction _map;

        /// <summary>WASD / left stick, already normalised to max length 1.</summary>
        public Vector2 Move => _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// <summary>Arrow keys / right stick. Zero when no direction is held.</summary>
        public Vector2 ShootDirection => _shootDirection != null ? _shootDirection.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>True while the mouse fire button is held.</summary>
        public bool FireHeld => _fire != null && _fire.IsPressed();

        /// <summary>Pointer position in screen pixels.</summary>
        public Vector2 PointerScreenPosition => _point != null ? _point.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>True while the full map key (Tab / Select) is held.</summary>
        public bool MapHeld => _map != null && _map.IsPressed();

        public event Action<SkillSlot> SkillPressed;
        public event Action PausePressed;

        /// <summary>Left mouse press, for in-world clickables (buttons, consoles).</summary>
        public event Action PrimaryClicked;

        private void OnEnable()
        {
            // Only resolve actions here. Enabling from ScriptableObject.OnEnable is unreliable:
            // the Input System resets action state when entering play mode, which silently
            // disabled the map. Consumers call EnableGameplay() from their own OnEnable instead.
            EnsureInitialized();
        }

        private void OnDisable()
        {
            if (_gameplay == null) return;

            _skillMobility.performed -= OnSkillMobility;
            _skillControl.performed -= OnSkillControl;
            _skillUtility.performed -= OnSkillUtility;
            _pause.performed -= OnPause;
            _fire.started -= OnFireStarted;

            _gameplay.Disable();
            _gameplay = null;
        }

        /// <summary>Enables the gameplay map. Safe to call repeatedly.</summary>
        public void EnableGameplay()
        {
            EnsureInitialized();
            if (_gameplay != null && !_gameplay.enabled) _gameplay.Enable();
        }

        public void DisableGameplay() => _gameplay?.Disable();

        private void EnsureInitialized()
        {
            if (_gameplay != null || actions == null) return;

            _gameplay = actions.FindActionMap(GameplayMap, throwIfNotFound: true);
            _move = _gameplay.FindAction("Move", true);
            _shootDirection = _gameplay.FindAction("ShootDirection", true);
            _fire = _gameplay.FindAction("Fire", true);
            _point = _gameplay.FindAction("Point", true);
            _skillMobility = _gameplay.FindAction("SkillMobility", true);
            _skillControl = _gameplay.FindAction("SkillControl", true);
            _skillUtility = _gameplay.FindAction("SkillUtility", true);
            _pause = _gameplay.FindAction("Pause", true);
            _map = _gameplay.FindAction("Map", false);

            _skillMobility.performed += OnSkillMobility;
            _skillControl.performed += OnSkillControl;
            _skillUtility.performed += OnSkillUtility;
            _pause.performed += OnPause;
            _fire.started += OnFireStarted;
        }

        private void OnSkillMobility(InputAction.CallbackContext _) => SkillPressed?.Invoke(SkillSlot.Mobility);
        private void OnSkillControl(InputAction.CallbackContext _) => SkillPressed?.Invoke(SkillSlot.Control);
        private void OnSkillUtility(InputAction.CallbackContext _) => SkillPressed?.Invoke(SkillSlot.Utility);
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnFireStarted(InputAction.CallbackContext _) => PrimaryClicked?.Invoke();
    }
}
