using DG.Tweening;
using Elevator.Core.Utils;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Game feel "Stun Stars": three small yellow stars orbit an ellipse over the head (the ones
    /// behind the head darker and smaller) and the body wobbles; on recovery the stars pop outward
    /// and fade. Call <see cref="Show"/> / <see cref="Hide"/>; the component builds its own stars.
    /// </summary>
    public sealed class StunStars : MonoBehaviour
    {
        [SerializeField] private Vector2 ellipse = new Vector2(0.32f, 0.11f);
        [SerializeField, Min(0f)] private float headHeight = 1.1f;
        [SerializeField, Min(0f)] private float rotationsPerSecond = 1.5f;
        [SerializeField, Min(0f)] private float starSize = 0.2f;
        [SerializeField] private Color starColor = new Color(1f, 0.88f, 0.3f);
        [SerializeField, Min(0f)] private float wobbleDegrees = 4f;
        [SerializeField, Min(0f)] private float wobbleHz = 1f;
        [SerializeField, Min(0f)] private float popSeconds = 0.15f;

        private const int Count = 3;
        private readonly SpriteRenderer[] _stars = new SpriteRenderer[Count];
        private Transform _wobbleTarget;
        private SpriteRenderer _sortRef;
        private bool _on;
        private float _angle;

        /// <summary>Sets the star height above the pivot and what wobbles (and sorts) with them.</summary>
        public void Configure(float head, Transform wobble, SpriteRenderer sortReference)
        {
            headHeight = head;
            _wobbleTarget = wobble;
            _sortRef = sortReference;
        }

        public void Show()
        {
            if (_on) return;
            _on = true;
            for (int i = 0; i < Count; i++)
            {
                if (_stars[i] == null)
                {
                    var go = new GameObject("StunStar");
                    go.transform.SetParent(transform, false);
                    _stars[i] = go.AddComponent<SpriteRenderer>();
                    _stars[i].sprite = FxSprites.Star;
                }
                SpriteRenderer s = _stars[i];
                s.transform.DOKill();
                DOTween.Kill(s);
                s.gameObject.SetActive(true);
                s.color = starColor;
            }
        }

        public void Hide()
        {
            if (!_on) return;
            _on = false;
            if (_wobbleTarget != null) _wobbleTarget.localRotation = Quaternion.identity;
            foreach (SpriteRenderer s in _stars)
            {
                if (s == null) continue;
                Vector3 outward = (s.transform.localPosition - Vector3.up * headHeight).normalized * 0.35f;
                s.transform.DOLocalMove(s.transform.localPosition + outward, popSeconds).SetEase(Ease.OutQuad).SetLink(s.gameObject);
                DOTween.To(() => s.color, c => s.color = c, new Color(starColor.r, starColor.g, starColor.b, 0f), popSeconds)
                    .SetTarget(s).SetLink(s.gameObject).OnComplete(() => s.gameObject.SetActive(false));
            }
        }

        private void LateUpdate()
        {
            if (!_on) return;
            _angle += rotationsPerSecond * Mathf.PI * 2f * Time.deltaTime;
            Vector3 scale = transform.lossyScale;
            float sx = Mathf.Max(0.01f, Mathf.Abs(scale.x)), sy = Mathf.Max(0.01f, Mathf.Abs(scale.y));
            for (int i = 0; i < Count; i++)
            {
                SpriteRenderer s = _stars[i];
                if (s == null) continue;
                float a = _angle + i * Mathf.PI * 2f / Count;
                float depth = Mathf.Sin(a);                      // > 0 = in front of the head
                s.transform.localPosition = new Vector3(Mathf.Cos(a) * ellipse.x / sx, headHeight / sy + depth * ellipse.y / sy, 0f);
                float k = Mathf.Lerp(0.65f, 1f, depth * 0.5f + 0.5f);
                s.transform.localScale = new Vector3(starSize * k / sx, starSize * k / sy, 1f);
                s.transform.localRotation = Quaternion.Euler(0f, 0f, a * 40f);
                s.color = Color.Lerp(starColor * new Color(0.55f, 0.55f, 0.55f, 1f), starColor, depth * 0.5f + 0.5f);
                if (_sortRef != null)
                {
                    s.sortingLayerID = _sortRef.sortingLayerID;
                    s.sortingOrder = _sortRef.sortingOrder + (depth > 0f ? 2 : -1);
                }
            }
            if (_wobbleTarget != null)
                _wobbleTarget.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * wobbleHz * Mathf.PI * 2f) * wobbleDegrees);
        }

        private void OnDisable() => Hide();
    }
}
