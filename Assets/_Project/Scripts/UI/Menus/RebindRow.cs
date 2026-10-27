using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// One line of the Controls page: action name + its keyboard key. Click the key, press a new
    /// one (Esc cancels). Saved through the input reader so it survives restarts.
    /// </summary>
    public sealed class RebindRow : MonoBehaviour
    {
        [SerializeField] private string actionName = "SkillUtility";
        [Tooltip("For composites (Move): which part to rebind, e.g. up / down / left / right. Empty = first key binding.")]
        [SerializeField] private string compositePart = "";
        [SerializeField] private TMP_Text keyLabel;
        [SerializeField] private Button keyButton;

        private InputReaderSO _input;
        private SoundCue _click;
        private InputActionRebindingExtensions.RebindingOperation _op;

        /// <summary>A row is waiting for a key (the options panel ignores Esc meanwhile).</summary>
        public static bool Listening { get; private set; }

        internal void Init(InputReaderSO input, SoundCue click)
        {
            _input = input;
            _click = click;
            if (keyButton != null) keyButton.onClick.AddListener(StartRebind);
            Refresh();
        }

        private void OnDisable() => Cancel();

        private InputAction Action => _input != null && _input.Actions != null ? _input.Actions.FindAction(actionName, false) : null;

        private int BindingIndex(InputAction a)
        {
            if (a == null) return -1;
            if (string.IsNullOrEmpty(compositePart)) return InputReaderSO.KeyboardBindingIndex(a);
            for (int i = 0; i < a.bindings.Count; i++)
            {
                InputBinding b = a.bindings[i];
                if (b.isPartOfComposite && b.name == compositePart && (b.effectivePath ?? "").StartsWith("<Keyboard>")) return i;
            }
            return -1;
        }

        public void Refresh()
        {
            if (keyLabel == null) return;
            InputAction a = Action;
            int i = BindingIndex(a);
            keyLabel.text = i >= 0 ? a.GetBindingDisplayString(i).ToUpperInvariant() : "-";
        }

        private void StartRebind()
        {
            InputAction a = Action;
            int index = BindingIndex(a);
            if (a == null || index < 0 || Listening) return;
            Listening = true;
            keyLabel.text = Loc.Get("ui.controls.press", "Press a key...");
            bool wasEnabled = a.enabled;
            a.Disable();
            _op = a.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Gamepad>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.08f)
                .OnComplete(op => Finish(a, wasEnabled, true))
                .OnCancel(op => Finish(a, wasEnabled, false))
                .Start();
        }

        private void Finish(InputAction a, bool wasEnabled, bool changed)
        {
            _op?.Dispose();
            _op = null;
            if (wasEnabled) a.Enable();
            Listening = false;
            if (changed)
            {
                _click.Play();
                _input.SaveBindings();
            }
            Refresh();
        }

        private void Cancel()
        {
            if (_op == null) return;
            _op.Cancel();
        }
    }
}
