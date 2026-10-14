using UnityEngine;

namespace Elevator.Core.Audio
{
    /// <summary>Requests this scene's ambience loop when it starts (None = silence).</summary>
    public sealed class SceneAmbience : MonoBehaviour
    {
        [SerializeField] private SoundChannelSO ambienceChannel;
        [SerializeField] private SoundId ambience = SoundId.AmbIndustrialDrone;

        private void Start()
        {
            if (ambienceChannel != null) ambienceChannel.Raise(ambience);
        }
    }
}
