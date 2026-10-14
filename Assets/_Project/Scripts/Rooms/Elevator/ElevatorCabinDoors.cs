using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>Top-down elevator cabin doors in the floor's lobby. Slide open on start.</summary>
    public sealed class ElevatorCabinDoors : MonoBehaviour
    {
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private Collider2D doorBlocker;
        [SerializeField] private float openDistance = 0.9f;
        [SerializeField] private float openDelay = 0.6f;
        [SerializeField] private float openDuration = 0.8f;
        [SerializeField] private bool openOnStart = true;

        [Header("Audio")]
        [SerializeField] private Elevator.Core.Audio.SoundCue dingSound;
        [SerializeField] private Elevator.Core.Audio.SoundCue doorSound;

        private Vector3 _leftClosed;
        private Vector3 _rightClosed;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _leftClosed = leftDoor.localPosition;
            _rightClosed = rightDoor.localPosition;
        }

        private void Start()
        {
            if (openOnStart) Open(openDelay);
        }

        public void Open(float delay = 0f)
        {
            IsOpen = true;
            DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() => { dingSound.Play(); doorSound.Play(); })
                .Append(leftDoor.DOLocalMoveX(_leftClosed.x - openDistance, openDuration).SetEase(Ease.InOutQuad))
                .Join(rightDoor.DOLocalMoveX(_rightClosed.x + openDistance, openDuration).SetEase(Ease.InOutQuad))
                .AppendCallback(() => { if (doorBlocker != null) doorBlocker.enabled = false; })
                .SetLink(gameObject);
        }

        public void Close()
        {
            IsOpen = false;
            if (doorBlocker != null) doorBlocker.enabled = true;
            doorSound.Play();
            DOTween.Sequence()
                .Append(leftDoor.DOLocalMoveX(_leftClosed.x, openDuration).SetEase(Ease.InOutQuad))
                .Join(rightDoor.DOLocalMoveX(_rightClosed.x, openDuration).SetEase(Ease.InOutQuad))
                .SetLink(gameObject);
        }
    }
}
