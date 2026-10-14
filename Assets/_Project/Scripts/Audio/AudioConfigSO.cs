using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.Audio
{
    /// <summary>
    /// Loaded from Resources/AudioConfig by AudioManager's self-install, so every scene
    /// has sound even when played directly in the editor.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Audio/Audio Config", fileName = "AudioConfig")]
    public sealed class AudioConfigSO : ScriptableObject
    {
        public const string ResourcePath = "AudioConfig";

        public SoundLibrarySO Library;
        public SoundChannelSO SfxChannel;
        public SoundChannelSO AmbienceChannel;
        [Min(1)] public int SfxVoices = 12;
        [Min(0f)] public float AmbienceFadeSeconds = 1.5f;
    }
}
