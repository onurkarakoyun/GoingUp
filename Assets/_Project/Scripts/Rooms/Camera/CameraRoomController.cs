using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Isaac-style camera: pans to the center of the room the player just entered.
    /// Sits on the camera rig; CameraShaker stays on the child camera.
    /// </summary>
    public sealed class CameraRoomController : MonoBehaviour
    {
        [SerializeField] private RoomEnteredChannelSO roomEntered;
        [SerializeField] private float panDuration = 0.35f;
        [SerializeField] private Ease ease = Ease.OutCubic;

        private Tween _pan;
        private string _currentRoom;

        public string CurrentRoom => _currentRoom;

        private void OnEnable()
        {
            if (roomEntered != null) roomEntered.Raised += OnRoomEntered;
        }

        private void OnDisable()
        {
            if (roomEntered != null) roomEntered.Raised -= OnRoomEntered;
        }

        private void OnRoomEntered(RoomInfo room)
        {
            if (room.Id == _currentRoom) return;
            bool first = _currentRoom == null;
            _currentRoom = room.Id;

            Vector3 target = new Vector3(room.Bounds.center.x, room.Bounds.center.y, transform.position.z);
            _pan?.Kill();
            if (first)
            {
                transform.position = target;
                return;
            }
            _pan = transform.DOMove(target, panDuration).SetEase(ease).SetLink(gameObject);
        }
    }
}
