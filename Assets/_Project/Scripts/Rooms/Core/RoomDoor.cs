using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Doorway between two rooms. Locked = solid collider + bars slide in, or (painted rooms)
    /// the wooden door leaves in each room's doorway swing shut, or (glow doors) the warm light
    /// in the opening goes out.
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
        [Tooltip("Door leaves (pivot on the hinge); closed = their built scale, open = folded to the hinge.")]
        [SerializeField] private Transform[] leaves = new Transform[0];
        [SerializeField, Range(0f, 1f)] private float leafOpenWidth = 0.14f;
        [Tooltip("Light in the opening: breathes softly while open, dark while locked.")]
        [SerializeField] private SpriteRenderer glow;
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.6f;

        private Vector3 _barsClosedScale;
        private Vector3[] _leafClosed;
        private bool _locked;
        private float _glow;

        public bool IsLocked => _locked;

        private void Awake()
        {
            if (bars != null) _barsClosedScale = bars.localScale;
            _leafClosed = new Vector3[leaves.Length];
            for (int i = 0; i < leaves.Length; i++) if (leaves[i] != null) _leafClosed[i] = leaves[i].localScale;
            Apply(startLocked, instant: true);
            _glow = startLocked ? 0f : 1f;
        }

        private void Update()
        {
            if (glow == null) return;
            // Quick fade toward on/off, then a slow breath while open.
            _glow = Mathf.MoveTowards(_glow, _locked ? 0f : 1f, Time.deltaTime * (_locked ? 6f : 2.5f));
            float breath = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.2f);
            Color c = glow.color;
            c.a = glowAlpha * _glow * breath;
            glow.color = c;
        }

        public void Lock() => Apply(true, instant: false);
        public void Unlock() => Apply(false, instant: false);

        private void Apply(bool locked, bool instant)
        {
            _locked = locked;
            if (blocker != null) blocker.enabled = locked;
            SwingLeaves(locked, instant);
            if (bars == null)
            {
                if (!instant && leaves.Length == 0) moveSound.Play(); // glow doors still clunk
                return;
            }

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

        private void SwingLeaves(bool shut, bool instant)
        {
            if (leaves.Length == 0) return;
            if (!instant && bars == null) moveSound.Play();
            for (int i = 0; i < leaves.Length; i++)
            {
                Transform leaf = leaves[i];
                if (leaf == null) continue;
                Vector3 closed = _leafClosed[i];
                Vector3 target = shut ? closed : new Vector3(closed.x * leafOpenWidth, closed.y, closed.z);
                leaf.DOKill();
                if (instant) leaf.localScale = target;
                else leaf.DOScale(target, shut ? 0.22f : 0.35f).SetEase(shut ? Ease.OutBack : Ease.OutCubic).SetLink(gameObject);
            }
        }
    }
}
