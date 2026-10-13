using DG.Tweening;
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

            visual.DOKill();
            visual.DOScale(Vector3.zero, implodeDuration)
                .SetEase(Ease.InBack)
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
        }
    }
}
