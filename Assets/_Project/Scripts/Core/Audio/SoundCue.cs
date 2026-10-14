using System;

namespace Elevator.Core.Audio
{
    /// <summary>Inspector-friendly "play this sound" reference: channel + id.</summary>
    [Serializable]
    public struct SoundCue
    {
        public SoundChannelSO Channel;
        public SoundId Id;

        public SoundCue(SoundChannelSO channel, SoundId id)
        {
            Channel = channel;
            Id = id;
        }

        public bool IsSet => Channel != null && Id != SoundId.None;

        public void Play()
        {
            if (IsSet) Channel.Raise(Id);
        }
    }
}
