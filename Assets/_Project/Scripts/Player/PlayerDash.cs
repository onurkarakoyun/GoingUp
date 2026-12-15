using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Timing;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Dash (Space / Shift / pad A): a short burst the way you are moving (or facing when standing
    /// still), untouchable while it lasts, then a cooldown. The motor does the movement and
    /// PlayerFeel draws the afterimages. A thin bar under the feet fills during the cooldown and
    /// the feet flash when the dash is ready again; pressing too early gives a small "not yet" shake.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor2D))]
    public sealed class PlayerDash : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField, Min(1f)] private float speed = 15f;
        [SerializeField, Min(0.02f)] private float duration = 0.14f;
        [SerializeField, Min(0f)] private float cooldown = 0.9f;
        [Tooltip("Untouchable a little past the burst so a dash through a hit is safe.")]
        [SerializeField, Min(0f)] private float invulnerableExtra = 0.08f;

        [Header("Cooldown bar")]
        [SerializeField] private Vector2 barOffset = new Vector2(0f, -0.25f);
        [SerializeField] private Vector2 barSize = new Vector2(0.7f, 0.07f);
        [SerializeField] private Color barBack = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color barFill = new Color(0.55f, 0.85f, 1f, 0.95f);
        [SerializeField] private SoundCue dashSound;

        private PlayerMotor2D _motor;
        private PlayerWeapon _weapon;
        private InvulnerabilityWindow _iFrames;
        private Health _health;
        private PlayerStatManager _stats;
        private float _readyAt;
        private Transform _bar, _fill;
        private SpriteRenderer _backSr, _fillSr;
        private bool _cooling;
        private static Sprite _white;

        /// <summary>0..1, 1 when the dash is ready again (for a HUD pip).</summary>
        public float Readiness => Cooldown <= 0f ? 1f : Mathf.Clamp01(1f - (_readyAt - Time.time) / (Cooldown + duration));

        /// <summary>Seconds until the dash is ready again (0 when ready).</summary>
        public float Remaining => Mathf.Max(0f, _readyAt - Time.time);

        // Boost Shoes halve the recharge.
        private float Cooldown => _stats != null && _stats.CountEffect(Elevator.Items.ItemEffect.DashBoost) > 0 ? cooldown * 0.5f : cooldown;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor2D>();
            _weapon = GetComponent<PlayerWeapon>();
            _iFrames = GetComponent<InvulnerabilityWindow>();
            _health = GetComponent<Health>();
            _stats = GetComponent<PlayerStatManager>();
            BuildBar();
        }

        private static Sprite White
        {
            get
            {
                if (_white != null) return _white;
                var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point };
                tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                tex.Apply();
                _white = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0f, 0.5f), 2f);
                return _white;
            }
        }

        private void BuildBar()
        {
            _bar = new GameObject("DashCooldownBar").transform;
            _bar.SetParent(transform, false);
            _bar.localPosition = barOffset;
            _backSr = Bar("Back", barBack, 300);
            _fillSr = Bar("Fill", barFill, 301);
            _fill = _fillSr.transform;
            _bar.gameObject.SetActive(false);
        }

        private SpriteRenderer Bar(string name, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_bar, false);
            go.transform.localPosition = new Vector3(-barSize.x * 0.5f, 0f, 0f);
            go.transform.localScale = new Vector3(barSize.x, barSize.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = White;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            if (!_cooling) return;
            float left = _readyAt - Time.time;
            if (left > 0f)
            {
                float k = 1f - left / Mathf.Max(0.01f, Cooldown + duration);
                _fill.localScale = new Vector3(barSize.x * Mathf.Clamp01(k), barSize.y, 1f);
                return;
            }
            // Ready: the bar flashes full and fades away.
            _cooling = false;
            _fill.localScale = new Vector3(barSize.x, barSize.y, 1f);
            _fillSr.DOKill();
            _backSr.DOKill();
            _fillSr.color = Color.white;
            _bar.DOKill();
            _bar.localScale = Vector3.one;
            DOTween.Sequence().SetLink(_bar.gameObject)
                .Append(_bar.DOPunchScale(new Vector3(0.35f, 0.6f, 0f), 0.18f, 6, 0.5f))
                .Join(Tint(_fillSr, barFill, 0.12f))
                .Append(Tint(_fillSr, new Color(barFill.r, barFill.g, barFill.b, 0f), 0.18f))
                .Join(Tint(_backSr, new Color(barBack.r, barBack.g, barBack.b, 0f), 0.18f))
                .OnComplete(() => _bar.gameObject.SetActive(false));
        }

        private static Tween Tint(SpriteRenderer sr, Color to, float seconds) =>
            DOTween.To(() => sr.color, c => sr.color = c, to, seconds).SetTarget(sr);

        private void ShowBar()
        {
            _bar.DOKill();
            _fillSr.DOKill();
            _backSr.DOKill();
            _bar.localScale = Vector3.one;
            _bar.localPosition = barOffset;
            _backSr.color = barBack;
            _fillSr.color = barFill;
            _fill.localScale = new Vector3(0f, barSize.y, 1f);
            // Playtest: the bar under the player read as clutter, so it stays hidden; the cooldown still runs.
            _cooling = true;
        }

        private void OnEnable()
        {
            if (input == null) return;
            input.EnableGameplay();
            input.DashPressed += TryDash;
        }

        private void OnDisable()
        {
            if (input != null) input.DashPressed -= TryDash;
        }

        private void TryDash()
        {
            if (!isActiveAndEnabled || GameTime.IsPaused || Time.timeScale <= 0f) return;
            if (Time.time < _readyAt)
            {
                // Too early: the bar shivers so the cooldown is felt, not guessed.
                if (_bar != null && _bar.gameObject.activeSelf)
                {
                    _bar.DOComplete();
                    _bar.DOShakePosition(0.15f, new Vector3(0.06f, 0f, 0f), 30, 0f).SetLink(_bar.gameObject);
                }
                return;
            }
            if (_motor.IsDashing || !_motor.CanMove || _motor.IsStunned) return;
            if (_health != null && !_health.IsAlive) return;

            Vector2 dir = input.Move;
            if (dir.sqrMagnitude < 0.04f) dir = _weapon != null ? _weapon.Facing : _motor.LastMoveDirection;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();

            _motor.Dash(dir * speed, duration);
            if (_iFrames != null) _iFrames.Grant(duration + invulnerableExtra);
            _readyAt = Time.time + duration + Cooldown;
            dashSound.Play();
            if (Cooldown > 0f) ShowBar();
        }
    }
}
