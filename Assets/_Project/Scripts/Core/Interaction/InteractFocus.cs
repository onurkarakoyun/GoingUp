using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Interaction
{
    /// <summary>
    /// The thing the player would use by pressing Interact (E) right now: the nearest in-range
    /// interactable. While something is focused, E interacts instead of firing the utility skill.
    /// </summary>
    public static class InteractFocus
    {
        private static readonly List<IInteractable> InRange = new List<IInteractable>();

        public static IInteractable Current { get; private set; }
        public static bool HasFocus => Current != null;

        // Things that own the Interact key for a while (an open console, a grab to tear free).
        private static readonly HashSet<object> Holds = new HashSet<object>();
        private static float _lastUse = -10f;

        /// <summary>
        /// The Interact key is spoken for: a skill on the same key must not fire. True near a
        /// target, while something holds the key, and briefly after an interaction (the press
        /// that closed or solved a console).
        /// </summary>
        public static bool KeyBusy => HasFocus || Holds.Count > 0 || Time.unscaledTime - _lastUse < 0.3f;

        public static void Hold(object owner) { if (owner != null) Holds.Add(owner); }
        public static void Release(object owner) { if (owner != null && Holds.Remove(owner)) _lastUse = Time.unscaledTime; }

        /// <summary>Focus changed (prompt UI listens).</summary>
        public static event Action<IInteractable> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            InRange.Clear();
            Holds.Clear();
            _lastUse = -10f;
            Current = null;
            Changed = null;
        }

        public static void Enter(IInteractable target)
        {
            if (target == null || InRange.Contains(target)) return;
            InRange.Add(target);
            Refresh();
        }

        public static void Exit(IInteractable target)
        {
            if (!InRange.Remove(target)) return;
            Refresh();
        }

        /// <summary>Re-pick the focus (call when a target's priority or availability changed).</summary>
        public static void Refresh()
        {
            InRange.RemoveAll(t => t == null || (t is UnityEngine.Object o && o == null));
            IInteractable best = null;
            float bestScore = float.MaxValue;
            foreach (IInteractable t in InRange)
            {
                if (!t.CanInteract) continue;
                float score = t.FocusDistance;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            if (ReferenceEquals(best, Current)) return;
            Current = best;
            Changed?.Invoke(best);
        }

        /// <summary>Interact pressed: use the focused target. Returns true if something consumed it.</summary>
        public static bool TryInteract()
        {
            Refresh();
            if (Current == null) return false;
            _lastUse = Time.unscaledTime;
            Current.Interact();
            Refresh();
            return true;
        }
    }

    /// <summary>A focused target that also answers the Control skill key (Q): it eats the key when it acts.</summary>
    public interface IAltInteractable
    {
        bool TryAltInteract();
    }

    /// <summary>Something used with the Interact key when the player stands next to it.</summary>
    public interface IInteractable
    {
        bool CanInteract { get; }
        /// <summary>Distance to the player (lower wins focus).</summary>
        float FocusDistance { get; }
        /// <summary>Prompt card: title line (rich text). Empty: no card is shown.</summary>
        string PromptTitle { get; }
        /// <summary>Prompt card: description (rich text, may be empty).</summary>
        string PromptBody { get; }
        /// <summary>Prompt card: what E does, e.g. "Buy  -  45 scrap".</summary>
        string PromptAction { get; }
        /// <summary>World point the card floats above.</summary>
        Vector3 PromptAnchor { get; }
        void Interact();
    }

    /// <summary>Display names of the current key bindings, filled by the input reader (rebinding aware).</summary>
    public static class KeyHints
    {
        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>();

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        public static void Set(string action, string label) => Labels[action] = label;
        public static void NotifyChanged() => Changed?.Invoke();

        public static string Get(string action, string fallback) =>
            Labels.TryGetValue(action, out string l) && !string.IsNullOrEmpty(l) ? l : fallback;
    }
}
