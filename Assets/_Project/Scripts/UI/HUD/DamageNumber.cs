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

        public void Play(string value, Color color, Vector3 position, float rise, float duration, float popScale,
                         Action<DamageNumber> onFinished)
        {
            _sequence?.Kill();

            transform.position = position;
            transform.localScale = Vector3.one * popScale;
            _text.text = value;
            _text.color = color;
            _text.alpha = 1f;

            _sequence = DOTween.Sequence()
                .Append(transform.DOScale(1f, duration * 0.25f).SetEase(Ease.OutBack))
                .Join(transform.DOMoveY(position.y + rise, duration).SetEase(Ease.OutCubic))
                .Insert(duration * 0.5f, DOTween.To(() => _text.alpha, a => _text.alpha = a, 0f, duration * 0.5f))
                .SetLink(gameObject)
                .OnComplete(() => onFinished?.Invoke(this));
        }

        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
        }
    }
}
