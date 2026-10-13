using UnityEngine;
using UnityEngine.Events;

namespace Elevator.Core.Events
{
    /// <summary>Inspector bridge: forwards a void channel to a UnityEvent for designer wiring.</summary>
    public sealed class VoidEventListener : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO channel;
        [SerializeField] private UnityEvent response;

        private void OnEnable()
        {
            if (channel != null) channel.Raised += Respond;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= Respond;
        }

        private void Respond() => response?.Invoke();
    }
}
