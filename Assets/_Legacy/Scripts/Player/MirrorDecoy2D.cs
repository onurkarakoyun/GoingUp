using DG.Tweening;
using ElevatorGame.Combat;
using UnityEngine;

namespace ElevatorGame.Player
{
    /// <summary>
    /// Holographic mirror decoy created during Space Dash.
    /// Distracts nearby enemies for 2 seconds then shatters into glass fragments.
    /// </summary>
    public class MirrorDecoy2D : MonoBehaviour
    {
        [SerializeField] private float lifetime = 2.0f;
        [SerializeField] private float tauntRadius = 8.0f;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            // Glitch / Hologram shimmer loop
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.4f, 0.85f, 1f, 0.75f);
                spriteRenderer.DOFade(0.35f, 0.2f).SetLoops(-1, LoopType.Yoyo);
            }

            // Distract nearby enemies
            TauntEnemies();

            // Shatter after lifetime
            DOVirtual.DelayedCall(lifetime, Shatter);
        }

        private void TauntEnemies()
        {
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
            {
                if (enemy != null && Vector2.Distance(transform.position, enemy.transform.position) <= tauntRadius)
                {
                    enemy.SetTargetOverride(transform, lifetime);
                }
            }
        }

        private void Shatter()
        {
            DOTween.Kill(transform);
            if (spriteRenderer != null) DOTween.Kill(spriteRenderer);

            // Pop shatter animation
            transform.DOScale(Vector3.zero, 0.15f)
                .SetEase(Ease.InBack)
                .OnComplete(() => Destroy(gameObject));
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
            if (spriteRenderer != null) DOTween.Kill(spriteRenderer);
        }
    }
}
