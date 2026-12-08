using DG.Tweening;
using Elevator.Core.Feel;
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
        private float _flare;
        private float _nextMote;
        private SpriteRenderer _bloom;
        private float _glowScale = 1f;

        /// <summary>Dims the doorway light while open (1 = full). Used by rooms whose open doors shouldn't shout "this way".</summary>
        public void SetGlowScale(float scale) => _glowScale = Mathf.Clamp01(scale);

        public bool IsLocked => _locked;

        private void Awake()
        {
            if (bars != null) _barsClosedScale = bars.localScale;
            _leafClosed = new Vector3[leaves.Length];
            for (int i = 0; i < leaves.Length; i++) if (leaves[i] != null) _leafClosed[i] = leaves[i].localScale;
            Apply(startLocked, instant: true);
            _glow = startLocked ? 0f : 1f;
        }

        private SpriteRenderer _spill;

        private void Start()
        {
            if (glow == null) return;
            // The flat lit rectangle read as a sticker in the arch. Instead the doorway is lit from
            // beyond: a soft warm glow deep in the opening and a fan of light spilling onto the
            // floor into the room (dust motes drift in it). Locked = the light goes out.
            Vector2 size = glow.bounds.size;
            Vector2 at = glow.transform.position;
            Vector2 inward = ((Vector2)transform.position - at).normalized;
            if (inward == Vector2.zero) inward = Vector2.down;
            bool horizontal = Mathf.Abs(inward.y) > Mathf.Abs(inward.x);
            float opening = horizontal ? size.x / 1.9f : size.y / 1.9f;
            glow.enabled = false;

            float deep = Mathf.Min(size.x, size.y) * 1.25f;
            _bloom = FxKit.Spawn("DoorLight_Deep", FxKit.Glow, at, FxKit.Alpha(FxKit.Gold, 0f), glow.sortingLayerID, glow.sortingOrder);
            _bloom.transform.SetParent(transform, true);
            SetWorldScale(_bloom.transform, new Vector2(horizontal ? opening * 1.6f : deep, horizontal ? deep : opening * 1.6f));

            Vector2 threshold = (Vector2)transform.position + inward * 0.2f;
            _spill = FxKit.Spawn("DoorLight_Spill", FxKit.Fan, threshold, FxKit.Alpha(FxKit.Gold, 0f), glow.sortingLayerID, glow.sortingOrder + 1);
            _spill.transform.SetParent(transform, true);
            _spill.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg - 90f);
            SetWorldScale(_spill.transform, new Vector2(opening * 2.1f, opening * 1.5f));
        }

        private static void SetWorldScale(Transform t, Vector2 world)
        {
            Vector3 p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(world.x / Mathf.Max(0.0001f, Mathf.Abs(p.x)), world.y / Mathf.Max(0.0001f, Mathf.Abs(p.y)), 1f);
        }

        private void Update()
        {
            if (glow == null) return;
            // Quick fade toward on/off, then a slow breath while open.
            _glow = Mathf.MoveTowards(_glow, _locked ? 0f : _glowScale, Time.deltaTime * (_locked ? 6f : 1.8f));
            _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 1.4f);
            float breath = 0.9f + 0.1f * Mathf.Sin(Time.time * 1.7f) + 0.03f * Mathf.Sin(Time.time * 5.3f);
            if (_bloom != null)
            {
                Color b = _bloom.color;
                b.a = Mathf.Clamp01(0.75f * glowAlpha * _glow * breath + _flare * 0.4f);
                _bloom.color = b;
            }
            if (_spill != null)
            {
                Color b = _spill.color;
                b.a = Mathf.Clamp01(0.42f * _glow * breath + _flare * 0.35f);
                _spill.color = b;
            }

            // Dust motes drifting out along the spill while the way is open.
            if (!_locked && _glow > 0.8f && _glowScale > 0.8f && _spill != null && Time.time >= _nextMote)
            {
                _nextMote = Time.time + Random.Range(0.3f, 0.7f);
                Vector2 inward = _spill.transform.up;
                Vector2 across = _spill.transform.right;
                float len = _spill.bounds.size.magnitude * 0.35f;
                Vector2 p = (Vector2)_spill.transform.position + inward * Random.Range(0.1f, len) + across * Random.Range(-0.6f, 0.6f);
                FxKit.Twinkle(p, FxKit.Gold, Random.Range(0.12f, 0.22f), glow.sortingLayerID, glow.sortingOrder + 2,
                              inward * 0.4f + Random.insideUnitCircle * 0.15f);
            }
        }

        public void Lock() => Apply(true, instant: false);
        public void Unlock() => Apply(false, instant: false);

        private void Apply(bool locked, bool instant)
        {
            if (!instant && _locked && !locked && glow != null) Flare();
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

        /// <summary>The moment a door opens: the light flares, a ring and sparkles spill into the room.</summary>
        private void Flare()
        {
            _flare = 1f;
            Vector2 at = glow.transform.position;
            Vector2 inward = ((Vector2)(transform.position - glow.transform.position)).normalized;
            FxKit.RingWave(at, FxKit.Alpha(FxKit.Gold, 0.9f), 0.6f, 4.2f, 0.55f, glow.sortingLayerID, glow.sortingOrder + 2, 0.7f);
            FxKit.Sparkles(at + inward * 0.6f, FxKit.Gold, 7, 1.8f, glow.sortingLayerID, glow.sortingOrder + 3, 0.32f);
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
