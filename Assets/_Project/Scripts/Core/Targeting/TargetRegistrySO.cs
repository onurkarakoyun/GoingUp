using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Targeting
{
    /// <summary>
    /// Runtime set of things enemies may target. The highest-priority entry wins,
    /// so a decoy (Mirror Dash) can pull aggro by registering with a higher priority.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Targeting/Target Registry", fileName = "TargetRegistry")]
    public sealed class TargetRegistrySO : ScriptableObject
    {
        private readonly struct Entry
        {
            public readonly Transform Transform;
            public readonly int Priority;

            public Entry(Transform transform, int priority)
            {
                Transform = transform;
                Priority = priority;
            }
        }

        [NonSerialized] private readonly List<Entry> _entries = new List<Entry>();

        private void OnEnable() => _entries.Clear();

        public void Register(Transform target, int priority)
        {
            Unregister(target);
            _entries.Add(new Entry(target, priority));
        }

        public void Unregister(Transform target)
        {
            _entries.RemoveAll(e => e.Transform == target || e.Transform == null);
        }

        /// <summary>Highest-priority live target, or null.</summary>
        public Transform Current
        {
            get
            {
                Transform best = null;
                int bestPriority = int.MinValue;
                foreach (Entry e in _entries)
                {
                    if (e.Transform == null || !e.Transform.gameObject.activeInHierarchy) continue;
                    if (e.Priority > bestPriority)
                    {
                        best = e.Transform;
                        bestPriority = e.Priority;
                    }
                }
                return best;
            }
        }
    }
}
