using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Feel;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Shared boss helpers: floor markers, shock rings and area hits on the current target.</summary>
    internal static class BossFx
    {
        /// <summary>Flat floor marker (a soft white disc; falls back to the enemy's shadow) sized to <paramref name="radius"/>.</summary>
        public static SpriteRenderer Marker(EnemyBase owner, Sprite sprite, Vector2 position, float radius, Color color, Material material = null)
        {
            var sr = new GameObject("BossMarker").AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material; // unlit: telegraphs must read in dark rooms
            sr.sprite = sprite != null ? sprite : owner.Shadow != null ? owner.Shadow.sprite : null;
            sr.color = color;
            if (owner.Body != null)
            {
                sr.sortingLayerID = owner.Body.sortingLayerID;
                sr.sortingOrder = owner.Body.sortingOrder - 2;
            }
            sr.transform.position = position;
            sr.transform.localScale = MarkerScale(sr, radius);
            MarkerRim.Attach(sr, color);
            return sr;
        }

        public static Vector3 MarkerScale(SpriteRenderer sr, float radius)
        {
            Vector2 size = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            return new Vector3(radius * 2f / size.x, radius * 1.2f / size.y, 1f);
        }

        /// <summary>Expanding, fading ring that shows a shockwave's reach.</summary>
        public static void Shockwave(EnemyBase owner, Sprite sprite, Vector2 position, float radius, Color color, Material material = null, float seconds = 0.35f)
        {
            int layer = owner != null && owner.Body != null ? owner.Body.sortingLayerID : 0;
            int order = owner != null && owner.Body != null ? owner.Body.sortingOrder - 1 : 0;
            FxKit.RingWave(position, FxKit.Alpha(FxKit.Lighten(color, 0.3f), 0.9f), radius * 0.4f, radius * 2.1f, seconds * 1.1f, layer, order, 0.6f);
            FxKit.Sparkles(position, color, 6, radius, layer, order + 1, 0.35f);
            SpriteRenderer sr = Marker(owner, sprite, position, radius * 0.2f, color, material);
            sr.transform.DOScale(MarkerScale(sr, radius), seconds).SetEase(Ease.OutQuad).SetLink(sr.gameObject);
            Color end = new Color(color.r, color.g, color.b, 0f);
            DOTween.To(() => sr.color, c => sr.color = c, end, seconds).SetLink(sr.gameObject)
                .OnComplete(() => Object.Destroy(sr.gameObject));
        }

        /// <summary>Damages the owner's target if it stands within <paramref name="radius"/> of the point.</summary>
        public static bool HitTarget(EnemyBase owner, Vector2 point, float radius, float damage, float knockback)
        {
            Transform target = owner != null ? owner.Target : null;
            if (target == null || Vector2.Distance(target.position, point) > radius) return false;
            if (!target.TryGetComponent(out IDamageable damageable)) return false;
            Vector2 dir = ((Vector2)target.position - point).normalized;
            if (dir == Vector2.zero) dir = Vector2.down;
            return damageable.TakeDamage(new DamageInfo(damage, dir, knockback, point, Faction.Enemy, owner.gameObject));
        }

        public static void Flash(EnemyBase owner, Color color, float seconds)
        {
            SpriteRenderer body = owner.Body;
            if (body == null) return;
            Color baseColor = owner.Definition.Tint;
            DOTween.To(() => body.color, c => body.color = c, color, seconds * 0.5f)
                .SetLoops(2, LoopType.Yoyo).SetTarget(body).SetLink(owner.gameObject)
                .OnKill(() => { if (body != null) body.color = baseColor; });
        }
    }

    /// <summary>
    /// Crisp ring on the edge of a floor marker (the shared FxKit look), following the marker's
    /// size and fading with it.
    /// </summary>
    internal sealed class MarkerRim : MonoBehaviour
    {
        private SpriteRenderer _marker, _rim;
        private float _alpha;

        public static void Attach(SpriteRenderer marker, Color color)
        {
            var go = new GameObject("Rim");
            go.transform.SetParent(marker.transform, false);
            var rim = go.AddComponent<SpriteRenderer>();
            rim.sprite = FxKit.Ring;
            rim.color = FxKit.Alpha(FxKit.Lighten(color, 0.35f), 0.9f);
            rim.sortingLayerID = marker.sortingLayerID;
            rim.sortingOrder = marker.sortingOrder + 1;
            if (marker.sharedMaterial != null) rim.sharedMaterial = marker.sharedMaterial;
            Vector2 size = marker.sprite != null ? (Vector2)marker.sprite.bounds.size : Vector2.one;
            go.transform.localScale = new Vector3(size.x, size.y, 1f) * 0.98f;
            var r = go.AddComponent<MarkerRim>();
            r._marker = marker;
            r._rim = rim;
            r._alpha = Mathf.Max(0.01f, marker.color.a);
        }

        private void LateUpdate()
        {
            if (_marker == null) { Destroy(gameObject); return; }
            float k = Mathf.Clamp01(_marker.color.a / _alpha);
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 14f);
            Color c = _rim.color;
            c.a = 0.9f * k * pulse;
            _rim.color = c;
        }
    }

    /// <summary>Scales incoming damage; bosses flip it for vulnerable (x2) or untouchable (x0) moments.</summary>
    internal sealed class DamageScale : IDamageModifier
    {
        public float Scale = 1f;
        public int Order => 60;
        public float Modify(float amount, in DamageInfo info) => amount * Scale;
    }
}
