using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Red screen-edge vignette: flashes when the player is hurt, and beats with a heartbeat
    /// sound while health is low.
    /// </summary>
    public sealed class HurtVignetteHUD : MonoBehaviour
    {
        [SerializeField] private HealthChangedChannelSO channel;
        [SerializeField] private Image vignette;
        [SerializeField] private SoundCue heartbeat;
        [SerializeField, Range(0f, 1f)] private float hitAlpha = 0.6f;
        [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;
        [SerializeField, Min(0.2f)] private float beatPeriod = 0.9f;

        private Tween _flash;
        private Sequence _beat;
        private bool _low;
        private float _floor; // resting alpha (0, or the low-health glow)

        private void Awake() => SetAlpha(0f);

        private void OnEnable()
        {
            if (channel != null) channel.Raised += OnChanged;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= OnChanged;
            _beat?.Kill();
            _flash?.Kill();
        }

        private void OnChanged(HealthChangedArgs args)
        {
            bool low = args.Normalized <= lowThreshold && args.Current > 0f;
            if (low != _low)
            {
                _low = low;
                if (low) StartBeat();
                else { _beat?.Kill(); _floor = 0f; FadeTo(0f, 0.5f); }
            }
            if (args.Delta < 0f)
            {
                _flash?.Kill();
                _beat?.Pause();
                SetAlpha(hitAlpha);
                _flash = FadeTo(_floor, 0.45f).OnComplete(() => _beat?.Play());
            }
            if (args.Current <= 0f) { _beat?.Kill(); FadeTo(0.75f, 0.6f); }
        }

        private void StartBeat()
        {
            _beat?.Kill();
            _floor = 0.12f;
            // lub-dub: two quick swells per period, sound on the first.
            _beat = DOTween.Sequence()
                .AppendCallback(() => heartbeat.Play())
                .Append(Alpha(0.32f, beatPeriod * 0.1f)).Append(Alpha(0.16f, beatPeriod * 0.12f))
                .Append(Alpha(0.26f, beatPeriod * 0.1f)).Append(Alpha(_floor, beatPeriod * 0.3f))
                .AppendInterval(beatPeriod * 0.38f)
                .SetLoops(-1).SetUpdate(true).SetLink(gameObject);
        }

        private Tween Alpha(float a, float d) => DOTween.To(() => vignette.color.a, SetAlpha, a, d).SetEase(Ease.OutQuad);

        private Tween FadeTo(float a, float d) => Alpha(a, d).SetUpdate(true).SetLink(gameObject);

        private void SetAlpha(float a)
        {
            if (vignette == null) return;
            Color c = vignette.color;
            c.a = a;
            vignette.color = c;
        }
    }
}
