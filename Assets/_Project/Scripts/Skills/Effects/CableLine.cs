using DG.Tweening;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Short-lived line between two points (Steel Cable visual).</summary>
    public static class CableLine
    {
        public static void Spawn(Vector2 from, Vector2 to, Material material, Color color, float width, float duration)
        {
            var go = new GameObject("CableLine");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = width;
            line.endWidth = width * 0.6f;
            line.useWorldSpace = true;
            line.sortingOrder = 24;
            if (material != null) line.sharedMaterial = material;
            line.startColor = color;
            line.endColor = color;

            DOTween.To(() => 1f, a =>
                {
                    Color c = color;
                    c.a = a;
                    line.startColor = c;
                    line.endColor = c;
                }, 0f, duration)
                .SetLink(go)
                .OnComplete(() => Object.Destroy(go));
        }
    }
}
