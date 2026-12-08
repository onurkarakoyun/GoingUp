using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>One floating "-10" / "+25" label. Pooled by DamageNumberSpawner.</summary>
    [RequireComponent(typeof(TextMeshPro))]
    public sealed class DamageNumber : MonoBehaviour
    {
        private TextMeshPro _text;
        private Sequence _sequence;

        private void Awake() => _text = GetComponent<TextMeshPro>();

        /// <summary>
        /// Pops up, arcs sideways and drops a little (a tossed number, not a balloon).
        /// Crits come in bigger with a wobble.
        /// </summary>
        public void Play(string value, Color color, Vector3 position, float rise, float duration, float popScale,
                         Action<DamageNumber> onFinished, bool crit = false)
        {
            _sequence?.Kill();

            float size = crit ? 1.55f : 1f;
            transform.position = position;
            transform.localScale = Vector3.one * popScale * size;
            transform.rotation = Quaternion.identity;
            _text.text = value;
            // Light top, full colour at the bottom: a painted, slightly raised look.
            _text.color = Color.white;
            _text.enableVertexGradient = true;
            Color top = Color.Lerp(color, Color.white, 0.55f);
            _text.colorGradient = new VertexGradient(top, top, color, color);
            _text.alpha = 1f;

            float drift = UnityEngine.Random.Range(0.35f, 0.7f) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            float peak = rise * (crit ? 1.3f : 1f);
            Vector3 start = position;
            float t = 0f;
            transform.localScale = Vector3.one * popScale * size * 1.35f;
            _sequence = DOTween.Sequence()
                .Append(transform.DOScale(popScale * size * 0.55f, duration * 0.2f).SetEase(Ease.OutBack))
                .Join(DOTween.To(() => t, v =>
                    {
                        t = v;
                        // Ballistic: up to the peak at ~40%, then falls back a bit below it.
                        float y = peak * (2.4f * v - 2.1f * v * v);
                        transform.position = start + new Vector3(drift * v, y, 0f);
                    }, 1f, duration).SetEase(Ease.Linear))
                .Insert(duration * 0.6f, DOTween.To(() => _text.alpha, a => _text.alpha = a, 0f, duration * 0.4f))
                .SetLink(gameObject)
                .OnComplete(() => onFinished?.Invoke(this));
            if (crit) _sequence.Join(transform.DOPunchRotation(new Vector3(0f, 0f, 14f), duration * 0.4f, 8, 0.6f));
        }

        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
        }
    }
}
