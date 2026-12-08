using DG.Tweening;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// A bedroom pillow that hops after the player. A hit knocks it back and dazes it; touching
    /// the player is the puzzle's fail. Moves itself inside the floor rect (no physics body).
    /// </summary>
    public sealed class PillowChaser : MonoBehaviour, IDamageable
    {
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Hop cycle (the drawn 5-frame animation).")]
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField] private float fps = 10f;
        [SerializeField] private float speed = 3f;
        [SerializeField] private float acceleration = 12f;
        [SerializeField] private float touchRadius = 0.7f;
        [SerializeField] private float knockbackSpeed = 9f;
        [SerializeField] private float dazeSeconds = 0.6f;
        [Tooltip("Drawn facing right? Flips toward the player.")]
        [SerializeField] private bool facesRight;

        private BedroomPuzzle _puzzle;
        private Vector3 _home;
        private Vector3 _baseScale;
        private Vector2 _velocity;
        private float _dazedUntil;
        private float _frameTime;
        private bool _chasing;
        private Color _baseColor;

        public Faction Faction => Faction.Enemy;
        public bool IsAlive => true;
        public Vector3 Home => _home;

        public void Init(BedroomPuzzle puzzle)
        {
            _puzzle = puzzle;
            _home = transform.position;
            _baseScale = body.transform.localScale;
            _baseColor = body.color;
            Sleep(instant: true);
        }

        /// <summary>Stand up and start hopping.</summary>
        public void Wake(float delay)
        {
            body.transform.DOKill();
            DOTween.Sequence().SetLink(gameObject).SetTarget(body.transform)
                .AppendInterval(delay)
                .Append(body.transform.DOScale(_baseScale, 0.35f).SetEase(Ease.OutBack))
                .Join(TweenColor(_baseColor, 0.35f))
                .AppendCallback(() => _chasing = true);
        }

        /// <summary>Flop down (asleep). Solved rooms keep their pillows like this.</summary>
        public void Sleep(bool instant = false)
        {
            _chasing = false;
            _velocity = Vector2.zero;
            Vector3 flat = new Vector3(_baseScale.x * 1.15f, _baseScale.y * 0.55f, _baseScale.z);
            Color dim = Color.Lerp(_baseColor, new Color(0.35f, 0.3f, 0.45f), 0.45f);
            body.transform.DOKill();
            if (frames.Length > 0) body.sprite = frames[0];
            if (instant)
            {
                body.transform.localScale = flat;
                body.color = dim;
                return;
            }
            body.transform.DOScale(flat, 0.4f).SetEase(Ease.OutBounce).SetLink(gameObject);
            TweenColor(dim, 0.4f).SetLink(gameObject);
        }

        /// <summary>Back to the starting spot after a fail, then wait.</summary>
        public void Retreat(float seconds)
        {
            _chasing = false;
            _velocity = Vector2.zero;
            transform.DOKill();
            transform.DOMove(_home, seconds).SetEase(Ease.OutCubic).SetLink(gameObject)
                .OnComplete(() => { if (_puzzle != null && _puzzle.IsRunning) _chasing = true; });
        }

        public void Freeze()
        {
            _chasing = false;
            _velocity = Vector2.zero;
            transform.DOKill();
        }

        private Tween TweenColor(Color to, float seconds) =>
            DOTween.To(() => body.color, c => body.color = c, to, seconds).SetTarget(body).SetLink(gameObject);

        public bool TakeDamage(in DamageInfo info)
        {
            if (info.SourceFaction != Faction.Player || !_chasing) return false;
            Vector2 dir = info.Direction.sqrMagnitude > 0.001f ? info.Direction
                : (Vector2)(transform.position - (info.Source != null ? info.Source.transform.position : transform.position - Vector3.up));
            _velocity = dir.normalized * knockbackSpeed;
            _dazedUntil = Time.time + dazeSeconds;

            body.transform.DOComplete();
            body.transform.DOPunchScale(new Vector3(0.25f, -0.2f, 0f), 0.25f, 8, 0.6f).SetLink(gameObject);
            body.color = Color.white;
            TweenColor(_baseColor, 0.18f).SetLink(gameObject);
            return true;
        }

        private void Update()
        {
            if (!_chasing || _puzzle == null) return;
            float dt = Time.deltaTime;
            bool dazed = Time.time < _dazedUntil;

            Vector2 pos = transform.position;
            Vector2 desired = Vector2.zero;
            Transform player = _puzzle.PlayerTransform;
            if (!dazed && player != null)
            {
                Vector2 to = (Vector2)player.position - pos;
                desired = to.normalized * speed * _puzzle.Rage + _puzzle.Separation(this) * 1.5f;
            }
            float accel = dazed ? 6f : acceleration;
            _velocity = Vector2.MoveTowards(_velocity, desired, accel * dt);

            pos += _velocity * dt;
            Rect floor = _puzzle.Floor;
            pos.x = Mathf.Clamp(pos.x, floor.xMin, floor.xMax);
            pos.y = Mathf.Clamp(pos.y, floor.yMin, floor.yMax);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);

            // Hop while moving; face the way it goes.
            if (frames.Length > 0)
            {
                _frameTime += dt * fps * Mathf.Clamp01(_velocity.magnitude / speed + 0.25f);
                body.sprite = frames[(int)_frameTime % frames.Length];
            }
            if (Mathf.Abs(_velocity.x) > 0.2f)
            {
                float sx = Mathf.Abs(body.transform.localScale.x) * ((_velocity.x > 0f) == facesRight ? 1f : -1f);
                body.transform.localScale = new Vector3(sx, body.transform.localScale.y, body.transform.localScale.z);
            }

            if (!dazed && player != null && Vector2.Distance(pos, player.position) < touchRadius)
                _puzzle.OnPillowTouched(this);
        }
    }
}
