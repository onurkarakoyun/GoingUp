using System;
using UnityEngine;

namespace Elevator.Core.Events
{
    /// <summary>
    /// Base for all ScriptableObject event channels. Systems reference channel assets
    /// instead of each other, which keeps every subsystem decoupled and scene-independent.
    /// </summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        [TextArea(1, 3)]
        [SerializeField] private string description;

        public event Action<T> Raised;

        public bool HasListeners => Raised != null;

        public void Raise(T payload)
        {
            Raised?.Invoke(payload);
        }
    }

    /// <summary>Payload-less channel variant (e.g. "PlayerDied", "MiniBossDefeated").</summary>
    public abstract class EventChannelSO : ScriptableObject
    {
        [TextArea(1, 3)]
        [SerializeField] private string description;

        public event Action Raised;

        public bool HasListeners => Raised != null;

        public void Raise()
        {
            Raised?.Invoke();
        }
    }
}
