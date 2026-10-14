using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Core.Audio
{
    /// <summary>
    /// Sound request channel. One asset for one-shot SFX, another for looping ambience
    /// (SoundId.None on the ambience channel = fade out). AudioManager listens to both.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Events/Sound Channel", fileName = "SoundChannel")]
    public sealed class SoundChannelSO : EventChannelSO<SoundId> { }
}
