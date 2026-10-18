using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Interaction
{
    /// <summary>Pick 1 of N: when one child option is taken, every other option withdraws.</summary>
    public sealed class ChoiceGroup : MonoBehaviour
    {
        private readonly List<IChoiceOption> _options = new List<IChoiceOption>();
        private bool _resolved;

        public bool Resolved => _resolved;

        /// <summary>Re-scans children (call after spawning options at runtime).</summary>
        public void Refresh()
        {
            foreach (IChoiceOption o in _options) o.Chosen -= OnChosen;
            _options.Clear();
            GetComponentsInChildren(true, _options);
            foreach (IChoiceOption o in _options) o.Chosen += OnChosen;
        }

        private void Start()
        {
            if (_options.Count == 0) Refresh();
        }

        private void OnDestroy()
        {
            foreach (IChoiceOption o in _options) if (o != null) o.Chosen -= OnChosen;
        }

        private void OnChosen(IChoiceOption chosen)
        {
            if (_resolved) return;
            _resolved = true;
            foreach (IChoiceOption o in _options)
            {
                if (o != null && !ReferenceEquals(o, chosen)) o.Withdraw();
            }
        }
    }
}
