using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Floor soundtrack: the tense explore loop between fights, the combat loop while a room is
    /// locked, the boss loop for mini-boss / end-boss rooms. Crossfades through the ambience channel.
    /// </summary>
    public sealed class FloorMusicDirector : MonoBehaviour
    {
        [SerializeField] private SoundChannelSO musicChannel;
        [SerializeField] private SoundId explore = SoundId.MusicExplore;
        [SerializeField] private SoundId combat = SoundId.MusicCombat;
        [SerializeField] private SoundId boss = SoundId.MusicBoss;

        private RoomController[] _rooms = new RoomController[0];

        private void Start()
        {
            _rooms = FindObjectsByType<RoomController>(FindObjectsSortMode.None);
            foreach (RoomController r in _rooms)
            {
                r.Activated += OnActivated;
                r.Cleared += OnCleared;
            }
            Play(explore);
        }

        private void OnDestroy()
        {
            foreach (RoomController r in _rooms)
            {
                if (r == null) continue;
                r.Activated -= OnActivated;
                r.Cleared -= OnCleared;
            }
        }

        private void OnActivated(RoomController room)
        {
            bool isBoss = room.Type == RoomType.MiniBoss || room.Type == RoomType.EndBoss;
            Play(isBoss ? boss : combat);
        }

        private void OnCleared(RoomController room) => Play(explore);

        private void Play(SoundId id)
        {
            if (musicChannel != null) musicChannel.Raise(id);
        }
    }
}
