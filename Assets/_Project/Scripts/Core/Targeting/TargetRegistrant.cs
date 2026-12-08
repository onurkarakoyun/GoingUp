using UnityEngine;

namespace Elevator.Core.Targeting
{
    /// <summary>Registers this transform as an enemy target while enabled.</summary>
    public sealed class TargetRegistrant : MonoBehaviour
    {
        [SerializeField] private TargetRegistrySO registry;
        [SerializeField] private int priority;

        public TargetRegistrySO Registry => registry;
        public int Priority => priority;

        private void OnEnable()
        {
            if (registry != null) registry.Register(transform, priority);
        }

        private void OnDisable()
        {
            if (registry != null) registry.Unregister(transform);
        }
    }
}
