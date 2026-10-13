using DG.Tweening;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Expanding, fading ring (EMP visual). Sized so the ring edge matches the radius.</summary>
    public static class PulseRing
    {
        public static void Spawn(Vector2 center, float radius, Sprite sprite, Color color, float duration)
        {
            if (sprite == null) return;

            var go = new GameObject("PulseRing");
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 25;

            float spriteSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            float targetScale = spriteSize > 0f ? radius * 2f / spriteSize : radius * 2f;
            go.transform.localScale = Vector3.one * targetScale * 0.1f;

            DOTween.Sequence()
                .Append(go.transform.DOScale(targetScale, duration).SetEase(Ease.OutCubic))
                .Join(DOTween.To(() => sr.color.a, a => { Color c = sr.color; c.a = a; sr.color = c; }, 0f, duration).SetEase(Ease.InQuad))
                .SetLink(go)
                .OnComplete(() => Object.Destroy(go));
        }
    }
}
