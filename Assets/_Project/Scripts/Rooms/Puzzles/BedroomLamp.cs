using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Bedroom lamp: E (or a hit) switches it on for a few seconds. It stutters before it dies,
    /// so the player can see which one to run back to.
    /// </summary>
    public sealed class BedroomLamp : MonoBehaviour, IInteractable, IDamageable
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite offSprite;
        [SerializeField] private Sprite litSprite;
        [Tooltip("Soft glow behind the lamp while lit (optional).")]
        [SerializeField] private SpriteRenderer glow;
        [Tooltip("Seconds before going out that the bulb starts to stutter.")]
        [SerializeField] private float warnSeconds = 1.3f;
        [Tooltip("A hit only switches it on from this close (no lighting lamps from across the room).")]
        [SerializeField] private float hitReach = 2.4f;

        private BedroomPuzzle _puzzle;
        private float _litUntil = -1f;
        private bool _forever;
        private Transform _player;
        private Vector3 _baseScale;

        public bool IsLit => _forever || Time.time < _litUntil;

        public Faction Faction => Faction.Neutral;
        public bool IsAlive => true;

        public void Init(BedroomPuzzle puzzle)
        {
            _puzzle = puzzle;
            _baseScale = body.transform.localScale;
            Show(false);
        }

        public bool TakeDamage(in DamageInfo info)
        {
            if (info.SourceFaction != Faction.Player || !CanInteract) return false;
            if (info.Source != null && Vector2.Distance(info.Source.transform.position, transform.position) > hitReach) return false;
            Interact();
            return true;
        }

        // ------------------------------------------------------------------ interact

        public bool CanInteract => _puzzle != null && _puzzle.IsRunning && !IsLit;
        public float FocusDistance => _player != null ? Vector2.Distance(_player.position, transform.position) : 99f;
        public string PromptTitle => Loc.Get("puzzle.lamp.title", "Lamp");
        public string PromptBody => Loc.Get("puzzle.lamp.body", "Light all three before the first one goes out.");
        public string PromptAction => Loc.Get("puzzle.lamp.action", "Switch on");
        public Vector3 PromptAnchor => transform.position + Vector3.up * 2.2f;

        public void Interact()
        {
            if (!CanInteract) return;
            SwitchOn(_puzzle.LitSeconds);
            _puzzle.OnLampLit(this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            _player = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
            InteractFocus.Enter(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayer(other)) InteractFocus.Exit(this);
        }

        private void OnDisable() => InteractFocus.Exit(this);

        private static bool IsPlayer(Collider2D other)
        {
            if (other.isTrigger) return false;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null ? body.CompareTag("Player") : other.CompareTag("Player");
        }

        // ------------------------------------------------------------------ state

        public void SwitchOn(float seconds)
        {
            _litUntil = Time.time + seconds;
            Show(true);
            body.transform.DOKill();
            body.transform.localScale = _baseScale;
            body.transform.DOPunchScale(new Vector3(0.12f, 0.18f, 0f), 0.3f, 6, 0.6f).SetLink(gameObject);
            InteractFocus.Refresh();
        }

        public void SwitchOff()
        {
            _forever = false;
            _litUntil = -1f;
            Show(false);
            InteractFocus.Refresh();
        }

        public void StayOn()
        {
            _forever = true;
            Show(true);
        }

        /// <summary>A quick on/off flash (the room's "light us" hint).</summary>
        public Tween Blink(float seconds) =>
            DOTween.Sequence().SetLink(gameObject)
                .AppendCallback(() => Show(true))
                .AppendInterval(seconds)
                .AppendCallback(() => Show(IsLit));

        private void Update()
        {
            if (_forever || _litUntil < 0f) return;
            float left = _litUntil - Time.time;
            if (left <= 0f)
            {
                SwitchOff();
                _puzzle?.OnLampOut(this);
                return;
            }
            // Stutter faster as it runs out.
            if (left < warnSeconds)
            {
                float rate = Mathf.Lerp(16f, 5f, left / warnSeconds);
                Show(Mathf.Sin(Time.time * rate * Mathf.PI) > -0.35f);
            }
        }

        private void Show(bool lit)
        {
            body.sprite = lit ? litSprite : offSprite;
            if (glow != null) glow.enabled = lit;
        }
    }
}
