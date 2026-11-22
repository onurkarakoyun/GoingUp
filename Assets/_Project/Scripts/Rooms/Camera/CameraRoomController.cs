using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Isaac-style camera: frames the room the player just entered.
    /// Sits on the camera rig; CameraShaker stays on the child camera.
    /// Rooms far apart (door portals) are a cut, hidden by the transition fade; neighbours that
    /// touch still pan. A room can ask for its own zoom (painted rooms are framed whole).
    /// </summary>
    public sealed class CameraRoomController : MonoBehaviour
    {
        [SerializeField] private RoomEnteredChannelSO roomEntered;
        [SerializeField] private float panDuration = 0.35f;
        [SerializeField] private Ease ease = Ease.OutCubic;
        [Tooltip("Farther than this (world units) and the camera cuts instead of panning.")]
        [SerializeField] private float cutDistance = 24f;

        private Tween _pan;
        private string _currentRoom;
        private Camera _camera;
        private float _defaultSize;

        public string CurrentRoom => _currentRoom;

        private void Awake()
        {
            _camera = GetComponentInChildren<Camera>();
            if (_camera != null) _defaultSize = _camera.orthographicSize;
        }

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
            float size = room.CameraSize > 0f ? room.CameraSize : _defaultSize;
            _pan?.Kill();
            if (first || Vector2.Distance(transform.position, target) > cutDistance)
            {
                transform.position = target;
                if (_camera != null) _camera.orthographicSize = size;
                return;
            }
            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Join(transform.DOMove(target, panDuration).SetEase(ease));
            if (_camera != null && !Mathf.Approximately(_camera.orthographicSize, size))
                s.Join(_camera.DOOrthoSize(size, panDuration).SetEase(ease));
            _pan = s;
        }
    }
}
