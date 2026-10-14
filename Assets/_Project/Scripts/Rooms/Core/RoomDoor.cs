using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Doorway between two rooms. Locked = solid collider + bars slide in.
    /// Shared by both rooms; whichever room locks it last wins.
    /// </summary>
    public sealed class RoomDoor : MonoBehaviour
    {
        [SerializeField] private Collider2D blocker;
        [SerializeField] private Transform bars;
        [SerializeField] private SpriteRenderer barsRenderer;
        [SerializeField] private bool startLocked;
        [SerializeField] private float tweenDuration = 0.25f;
        [SerializeField] private Elevator.Core.Audio.SoundCue moveSound;

        private Vector3 _barsClosedScale;
        private bool _locked;

        public bool IsLocked => _locked;

        private void Awake()
        {
            if (bars != null) _barsClosedScale = bars.localScale;
            Apply(startLocked, instant: true);
        }

        public void Lock() => Apply(true, instant: false);
        public void Unlock() => Apply(false, instant: false);

        private void Apply(bool locked, bool instant)
        {
            _locked = locked;
            if (blocker != null) blocker.enabled = locked;
            if (bars == null) return;

            bars.DOKill();
            Vector3 target = locked ? _barsClosedScale : new Vector3(_barsClosedScale.x, 0f, _barsClosedScale.z);
            if (instant)
            {
                bars.localScale = target;
                if (barsRenderer != null) barsRenderer.enabled = locked;
                return;
            }

            if (barsRenderer != null) barsRenderer.enabled = true;
            moveSound.Play();
            bars.DOScale(target, tweenDuration)
                .SetEase(locked ? Ease.OutBounce : Ease.InQuad)
                .SetLink(gameObject)
                .OnComplete(() => { if (barsRenderer != null) barsRenderer.enabled = locked; });
        }
    }
}
