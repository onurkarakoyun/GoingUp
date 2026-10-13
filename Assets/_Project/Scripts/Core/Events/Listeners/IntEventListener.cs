using UnityEngine;
using UnityEngine.Events;

namespace Elevator.Core.Events
{
    /// <summary>Inspector bridge: forwards an int channel to a UnityEvent for designer wiring.</summary>
    public sealed class IntEventListener : MonoBehaviour
    {
        [SerializeField] private IntEventChannelSO channel;
        [SerializeField] private UnityEvent<int> response;

        private void OnEnable()
        {
            if (channel != null) channel.Raised += Respond;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= Respond;
        }

        private void Respond(int value) => response?.Invoke(value);
    }
}
