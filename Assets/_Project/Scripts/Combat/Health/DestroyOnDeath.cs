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

        private Health _health;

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
                .Append(visual.DOScale(Vector3.zero, implodeDuration).SetEase(Ease.InBack))
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
        }
    }
}
