using System;
using Elevator.Core.Interaction;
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
        private const string BindingsKey = "input.bindings";

        [SerializeField] private InputActionAsset actions;

        private InputActionMap _gameplay;
        private InputAction _move;
        private InputAction _shootDirection;
        private InputAction _fire;
        private InputAction _point;
        private InputAction _skillMobility;
        private InputAction _skillControl;
        private InputAction _skillUtility;
        private InputAction _skillGadget, _skillTrick;
        private InputAction _pause;
        private InputAction _map;
        private InputAction _mapZoom;
        private InputAction _interact;
        private InputAction _dash;

        /// <summary>The action asset (settings rebinding screen).</summary>
        public InputActionAsset Actions => actions;

        /// <summary>Raised after a binding changed or was reset.</summary>
        public event Action BindingsChanged;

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

        /// <summary>True while the big-map key (Caps Lock) is held.</summary>
        public bool MapZoomHeld => _mapZoom != null && _mapZoom.IsPressed();

        /// <summary>Interact (E) pressed with nothing focused nearby.</summary>
        public event Action InteractPressed;

        /// <summary>Dash (Space / Shift / pad A).</summary>
        public event Action DashPressed;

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
            if (_skillGadget != null) _skillGadget.performed -= OnSkillGadget;
            if (_skillTrick != null) _skillTrick.performed -= OnSkillTrick;
            _pause.performed -= OnPause;
            _fire.started -= OnFireStarted;
            if (_interact != null) _interact.performed -= OnInteract;
            if (_dash != null) _dash.performed -= OnDash;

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
            // The actions asset was reimported (edited bindings): the cached map is orphaned and
            // never sees input again, so clicks stop working. Drop it and bind the new one.
            if (_gameplay != null && _gameplay.asset != actions) OnDisable();
            if (_gameplay != null || actions == null) return;

            _gameplay = actions.FindActionMap(GameplayMap, throwIfNotFound: true);
            _move = _gameplay.FindAction("Move", true);
            _shootDirection = _gameplay.FindAction("ShootDirection", true);
            _fire = _gameplay.FindAction("Fire", true);
            _point = _gameplay.FindAction("Point", true);
            _skillMobility = _gameplay.FindAction("SkillMobility", true);
            _skillControl = _gameplay.FindAction("SkillControl", true);
            _skillUtility = _gameplay.FindAction("SkillUtility", true);
            _skillGadget = _gameplay.FindAction("SkillGadget", false);
            _skillTrick = _gameplay.FindAction("SkillTrick", false);
            _pause = _gameplay.FindAction("Pause", true);
            _map = _gameplay.FindAction("Map", false);
            _mapZoom = _gameplay.FindAction("MapZoom", false);
            _interact = _gameplay.FindAction("Interact", false);
            _dash = _gameplay.FindAction("Dash", false);
            LoadBindings();

            _skillMobility.performed += OnSkillMobility;
            _skillControl.performed += OnSkillControl;
            _skillUtility.performed += OnSkillUtility;
            if (_skillGadget != null) _skillGadget.performed += OnSkillGadget;
            if (_skillTrick != null) _skillTrick.performed += OnSkillTrick;
            _pause.performed += OnPause;
            _fire.started += OnFireStarted;
            if (_interact != null) _interact.performed += OnInteract;
            if (_dash != null) _dash.performed += OnDash;
        }

        private void OnDash(InputAction.CallbackContext _) => DashPressed?.Invoke();

        private void OnSkillMobility(InputAction.CallbackContext _) => SkillPressed?.Invoke(SkillSlot.Mobility);
        private void OnSkillControl(InputAction.CallbackContext _)
        {
            if (InteractFocus.Current is IAltInteractable alt && alt.TryAltInteract()) return;
            SkillPressed?.Invoke(SkillSlot.Control);
        }
        private void OnSkillGadget(InputAction.CallbackContext _) => SkillPressed?.Invoke(SkillSlot.Gadget);
        private void OnSkillTrick(InputAction.CallbackContext _) => SkillPressed?.Invoke(SkillSlot.Trick);
        private void OnSkillUtility(InputAction.CallbackContext _)
        {
            // Same key as Interact by default: standing at a shop, E buys instead of casting.
            if (InteractFocus.KeyBusy && SharesKeyWithInteract(_skillUtility)) return;
            SkillPressed?.Invoke(SkillSlot.Utility);
        }

        private void OnInteract(InputAction.CallbackContext _)
        {
            if (!InteractFocus.TryInteract()) InteractPressed?.Invoke();
        }

        private bool SharesKeyWithInteract(InputAction action)
        {
            if (_interact == null || action == null) return false;
            foreach (InputBinding a in action.bindings)
                foreach (InputBinding b in _interact.bindings)
                    if (!string.IsNullOrEmpty(a.effectivePath) && a.effectivePath == b.effectivePath) return true;
            return false;
        }

        // ------------------------------------------------------------------ rebinding

        /// <summary>Keyboard/mouse binding label of an action (first non-composite binding), e.g. "E".</summary>
        public string KeyLabel(string actionName)
        {
            EnsureInitialized();
            InputAction a = _gameplay?.FindAction(actionName, false);
            if (a == null) return actionName;
            int i = KeyboardBindingIndex(a);
            return i >= 0 ? a.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions).ToUpperInvariant() : "-";
        }

        /// <summary>Index of the first keyboard/mouse binding (skips composites and gamepad).</summary>
        public static int KeyboardBindingIndex(InputAction a)
        {
            for (int i = 0; i < a.bindings.Count; i++)
            {
                InputBinding b = a.bindings[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                string p = b.effectivePath ?? "";
                if (p.StartsWith("<Keyboard>") || p.StartsWith("<Mouse>")) return i;
            }
            return -1;
        }

        public void SaveBindings()
        {
            if (actions == null) return;
            PlayerPrefs.SetString(BindingsKey, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            PublishLabels();
            BindingsChanged?.Invoke();
        }

        public void ResetBindings()
        {
            if (actions == null) return;
            actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(BindingsKey);
            PublishLabels();
            BindingsChanged?.Invoke();
        }

        private void LoadBindings()
        {
            string json = PlayerPrefs.GetString(BindingsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { actions.LoadBindingOverridesFromJson(json); }
                catch (Exception e) { Debug.LogWarning($"[Input] Bad saved bindings, using defaults: {e.Message}"); }
            }
            PublishLabels();
        }

        private void PublishLabels()
        {
            if (_gameplay == null) return;
            foreach (InputAction a in _gameplay.actions) KeyHints.Set(a.name, KeyLabel(a.name));
            KeyHints.NotifyChanged();
        }
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnFireStarted(InputAction.CallbackContext _) => PrimaryClicked?.Invoke();
    }
}
