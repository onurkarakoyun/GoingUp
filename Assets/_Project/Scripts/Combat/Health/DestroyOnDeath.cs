using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Timing;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>Implode animation then destroy. Enemies will extend this with particles later.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class DestroyOnDeath : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField, Min(0f)] private float implodeDuration = 0.2f;
        [Tooltip("Optional particle burst spawned at the death position.")]
        [SerializeField] private GameObject deathVfxPrefab;
        [SerializeField, Min(0f)] private float vfxLifetime = 1.5f;
        [SerializeField] private SoundCue deathSound;
        [Tooltip("Real-time freeze on death (bosses: longer).")]
        [SerializeField, Min(0f)] private float deathHitStop;
        [Tooltip("Optional slow motion after the freeze (0 = none).")]
        [SerializeField, Min(0f)] private float deathSlowSeconds;
        [SerializeField, Min(0f)] private float deathPopScale = 1.25f;

        [Header("Debris (Enemy Death Pop)")]
        [Tooltip("Chunks the body bursts into, coloured from its own sprite (0 = off).")]
        [SerializeField, Min(0)] private int debrisPieces = 28;
        [Tooltip("Launch speed range, world units/s (outward and upward).")]
        [SerializeField] private Vector2 debrisSpeed = new Vector2(1.5f, 3.4f);
        [SerializeField, Min(0f)] private float debrisGravity = 11f;
        [SerializeField, Min(0.05f)] private float debrisLifetime = 0.6f;
        [SerializeField, Min(0.01f)] private float debrisSize = 0.09f;

        private Health _health;
        private SpriteRenderer _body;
        private Color _bodyTint = Color.white;

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (visual == null) visual = transform;
        }

        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void OnDied()
        {
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>()) col.enabled = false;

            if (deathVfxPrefab != null)
            {
                GameObject vfx = Instantiate(deathVfxPrefab, transform.position, Quaternion.identity, transform.parent);
                Destroy(vfx, vfxLifetime);
            }

            deathSound.Play();
            if (deathHitStop > 0f) GameTime.HitStop(deathHitStop);
            if (deathSlowSeconds > 0f) GameTime.SlowMotion(0.35f, deathHitStop + deathSlowSeconds);

            _body = BiggestBody();
            if (_body != null) _bodyTint = _body.color;

            // Flash white, pop, then implode.
            foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>())
            {
                sr.DOKill();
                sr.color = new Color(1f, 1f, 1f, sr.color.a);
            }
            visual.DOKill();
            Vector3 baseScale = visual.localScale;
            DOTween.Sequence()
                .Append(visual.DOScale(baseScale * deathPopScale, 0.06f).SetEase(Ease.OutQuad))
                .AppendCallback(SpawnDebris)
                .Append(visual.DOScale(Vector3.zero, implodeDuration).SetEase(Ease.InBack))
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
        }

        /// <summary>Bursts the body into chunks, in its own (pre-flash) colours.</summary>
        private void SpawnDebris()
        {
            if (debrisPieces <= 0 || _body == null) return;
            Color flashed = _body.color;
            _body.color = new Color(_bodyTint.r, _bodyTint.g, _bodyTint.b, 1f);
            DeathDebris.Burst(_body, debrisPieces, debrisSpeed, debrisGravity, debrisLifetime, debrisSize);
            _body.color = flashed;
        }

        /// <summary>The largest visible body sprite (bosses have several renderers).</summary>
        private SpriteRenderer BiggestBody()
        {
            SpriteRenderer biggest = null;
            float area = 0f;
            foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!sr.enabled || sr.sprite == null) continue;
                Vector3 size = sr.bounds.size;
                if (size.x * size.y > area) { area = size.x * size.y; biggest = sr; }
            }
            return biggest;
        }
    }
}
