using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Player health bar. The fill snaps to the new value and flashes; a trailing "chip" drains
    /// after a short delay so the lost chunk stays visible. Extras: tick marks every
    /// <c>tickEvery</c> HP, a light gleam that sweeps the bar now and then, a heart that beats
    /// (faster, with a red glow pulse, when health is low) and a green glow on heals.
    /// Listens to a channel only: no reference to the player.
    /// </summary>
    public sealed class HealthBarHUD : MonoBehaviour
    {
        [SerializeField] private HealthChangedChannelSO channel;

        [Header("Bar")]
        [SerializeField] private Image fill;
        [SerializeField] private Image fillShine;
        [SerializeField] private Image chip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform shakeTarget;
        [Tooltip("Gauge needle, turned by health: Z angle at 0 HP and at full HP.")]
        [SerializeField] private RectTransform needle;
        [SerializeField] private float needleEmptyAngle = 0f;
        [SerializeField] private float needleFullAngle = -270f;
        [Tooltip("Direction the needle tip points at Z = 0, in degrees (0 = right, counter-clockwise).")]
        [SerializeField] private float needleZeroDirection = 224f;
        [Tooltip("Speedometer numbers on the dial, every 'tickEvery' HP, this far from the needle hub.")]
        [SerializeField] private float dialRadius = 44f;
        [SerializeField] private float dialFontSize = 14f;
        [SerializeField] private Color dialColor = new Color(1f, 0.96f, 0.9f, 0.95f);
        private readonly List<TextMeshProUGUI> _dialNumbers = new List<TextMeshProUGUI>();
        // The first hit of the session gets a louder hit and a "mind your health" line next to the gauge.
        private static bool _warned;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetWarned() => _warned = false;

        [Header("Effects")]
        [SerializeField] private RectTransform heart;
        [SerializeField] private Image glow;
        [SerializeField] private RectTransform gleam;
        [SerializeField] private RectTransform ticksRoot;
        [SerializeField, Min(1f)] private float tickEvery = 20f;
        [SerializeField] private Color tickColor = new Color(0f, 0f, 0f, 0.45f);
        [SerializeField, Min(0.5f)] private float gleamInterval = 4.5f;
        [Tooltip("Beat all the time; off = still at full health, beats only when low.")]
        [SerializeField] private bool idleHeartbeat = true;
        [SerializeField, Min(0f)] private float hitPunch = 0.45f;
        [SerializeField, Min(0f)] private float healPunch = 0.3f;
        [SerializeField, Min(0f)] private float shakeStrength = 8f;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float chipDelay = 0.35f;
        [SerializeField, Min(0f)] private float chipDrainDuration = 0.4f;

        [Header("Colors")]
        [SerializeField] private Color healthyColor = new Color(0.82f, 0.12f, 0.14f);
        [SerializeField] private Color lowColor = new Color(1f, 0.42f, 0.08f);
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.95f, 0.85f);
        [SerializeField] private Color healGlowColor = new Color(0.35f, 1f, 0.45f, 0.75f);
        [SerializeField] private Color lowGlowColor = new Color(1f, 0.15f, 0.1f, 0.6f);
        [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;

        private readonly List<Image> _ticks = new List<Image>();
        private Tween _chipTween;
        private Tween _flashTween;
        private Tween _heartBeat;
        private Tween _lowPulse;
        private Tween _glowTween;
        private Sequence _gleamLoop;
        private Vector2 _shakeRest;
        private float _lastMax = -1f;
        private float _needleAngle;
        private bool _low;

        private Color BaseColor => _low ? lowColor : healthyColor;

        private void Awake()
        {
            if (shakeTarget != null) _shakeRest = shakeTarget.anchoredPosition;
            SetGlowAlpha(0f);
        }

        private void OnEnable()
        {
            if (channel != null) channel.Raised += OnHealthChanged;
            StartGleam();
            SetHeartRate(false);
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= OnHealthChanged;
            _gleamLoop?.Kill();
            _heartBeat?.Kill();
            _lowPulse?.Kill();
        }

        private void OnHealthChanged(HealthChangedArgs args)
        {
            float target = args.Normalized;
            DOTween.Kill(fill);
            if (args.Delta > 0f && Time.timeSinceLevelLoad > 1f)
                DOTween.To(() => fill.fillAmount, v => fill.fillAmount = v, target, 0.3f).SetEase(Ease.OutQuad).SetTarget(fill).SetLink(gameObject);
            else fill.fillAmount = target;
            if (fillShine != null) fillShine.fillAmount = target;
            if (needle != null)
            {
                // Tween the angle as a plain float: euler tweens take the short way round the 270° sweep.
                DOTween.Kill(needle);
                DOTween.To(() => _needleAngle, a => { _needleAngle = a; needle.localRotation = Quaternion.Euler(0f, 0f, a); },
                        Mathf.Lerp(needleEmptyAngle, needleFullAngle, target), 0.35f)
                    .SetEase(Ease.OutBack).SetTarget(needle).SetLink(gameObject);
            }
            if (label != null) label.text = $"{Mathf.CeilToInt(args.Current)} / {Mathf.CeilToInt(args.Max)}";
            if (!Mathf.Approximately(args.Max, _lastMax)) { BuildDial(args.Max); BuildTicks(args.Max); }

            bool low = target <= lowThreshold && target > 0f;
            if (low != _low)
            {
                _low = low;
                SetHeartRate(low);
            }

            _chipTween?.Kill();
            if (args.Delta < 0f)
            {
                if (chip != null)
                {
                    _chipTween = DOTween.To(() => chip.fillAmount, v => chip.fillAmount = v, target, chipDrainDuration)
                        .SetDelay(chipDelay).SetEase(Ease.OutQuad).SetLink(gameObject);
                }
                FlashFill();
                Shake();
                PunchHeart(hitPunch);
                if (!_warned && args.Current > 0f)
                {
                    _warned = true;
                    FirstHitWarning();
                }
            }
            else
            {
                if (chip != null) chip.fillAmount = target;
                if (args.Delta > 0f)
                {
                    Glow(healGlowColor, 0.6f);
                    PunchHeart(healPunch);
                }
            }
        }

        // ------------------------------------------------------------------ effects

        private void FlashFill()
        {
            _flashTween?.Kill();
            _lowPulse?.Kill();
            fill.color = hitFlashColor;
            _flashTween = DOTween.To(() => fill.color, c => fill.color = c, BaseColor, 0.25f)
                .SetEase(Ease.OutQuad).SetLink(gameObject)
                .OnComplete(() => { if (_low) StartLowPulse(); });
        }

        private void Shake()
        {
            if (shakeTarget == null) return;
            shakeTarget.DOKill(complete: true);
            shakeTarget.anchoredPosition = _shakeRest;
            DOTween.Shake(() => (Vector3)shakeTarget.anchoredPosition,
                          v => shakeTarget.anchoredPosition = v,
                          0.25f, shakeStrength, 25, 90f, true, true)
                .SetTarget(shakeTarget)
                .SetLink(gameObject)
                .OnKill(() => shakeTarget.anchoredPosition = _shakeRest);
        }

        private void FirstHitWarning()
        {
            Glow(new Color(1f, 0.15f, 0.1f, 1f), 1.6f);
            PunchHeart(hitPunch * 2.2f);
            if (label == null) return;
            var go = new GameObject("İlkHasar_Uyarısı", typeof(RectTransform));
            go.transform.SetParent(label.transform.parent, false);
            var rt = (RectTransform)go.transform;
            RectTransform src = label.rectTransform;
            rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax; rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = src.anchoredPosition;
            rt.sizeDelta = new Vector2(420f, 60f);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = label.font;
            t.fontSize = 34f;
            t.alignment = TextAlignmentOptions.Left;
            t.color = new Color(1f, 0.3f, 0.25f, 1f);
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(20, 0, 0, 255);
            t.raycastTarget = false;
            t.text = Loc.Get("ui.health_warning", "MIND YOUR HEALTH!");
            rt.localScale = Vector3.one * 0.6f;
            DOTween.Sequence()
                .Append(rt.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2.5f))
                .AppendInterval(2.4f)
                .Append(DOTween.To(() => t.alpha, a => t.alpha = a, 0f, 0.6f))
                .OnComplete(() => Destroy(go))
                .SetLink(go);
        }

        private void PunchHeart(float strength)
        {
            if (heart == null || strength <= 0f) return;
            _heartBeat?.Pause();
            heart.localScale = Vector3.one;
            heart.DOPunchScale(Vector3.one * strength, 0.3f, 6, 0.5f).SetLink(gameObject)
                .OnComplete(() => _heartBeat?.Play());
        }

        private void Glow(Color color, float duration)
        {
            if (glow == null) return;
            _glowTween?.Kill();
            glow.color = color;
            _glowTween = DOTween.To(() => glow.color, c => glow.color = c, new Color(color.r, color.g, color.b, 0f), duration)
                .SetEase(Ease.OutQuad).SetLink(gameObject);
        }

        private void SetGlowAlpha(float a)
        {
            if (glow != null) glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, a);
        }

        /// <summary>Heartbeat: calm normally, fast with a red glow pulse when low.</summary>
        private void SetHeartRate(bool low)
        {
            _heartBeat?.Kill();
            _lowPulse?.Kill();
            if (heart != null) heart.localScale = Vector3.one;
            if (heart != null && (low || idleHeartbeat))
            {
                float period = low ? 0.6f : 1.1f;
                float amount = low ? (idleHeartbeat ? 1.22f : 1.08f) : 1.08f;
                _heartBeat = DOTween.Sequence()
                    .Append(heart.DOScale(amount, period * 0.18f).SetEase(Ease.OutQuad))
                    .Append(heart.DOScale(1f, period * 0.22f).SetEase(Ease.InQuad))
                    .Append(heart.DOScale(amount * 0.97f, period * 0.15f).SetEase(Ease.OutQuad))
                    .Append(heart.DOScale(1f, period * 0.2f).SetEase(Ease.InQuad))
                    .AppendInterval(period * 0.25f)
                    .SetLoops(-1).SetLink(gameObject);
            }
            if (low) StartLowPulse();
            else
            {
                fill.color = healthyColor;
                if (_glowTween == null || !_glowTween.IsActive()) SetGlowAlpha(0f);
            }
        }

        private void StartLowPulse()
        {
            _lowPulse?.Kill();
            fill.color = lowColor;
            Color bright = Color.Lerp(lowColor, Color.white, 0.25f);
            var seq = DOTween.Sequence();
            seq.Append(DOTween.To(() => fill.color, c => fill.color = c, bright, 0.35f));
            if (glow != null) seq.Join(DOTween.To(() => glow.color, c => glow.color = c, lowGlowColor, 0.35f));
            seq.Append(DOTween.To(() => fill.color, c => fill.color = c, lowColor, 0.35f));
            if (glow != null)
            {
                Color faint = new Color(lowGlowColor.r, lowGlowColor.g, lowGlowColor.b, 0.1f);
                seq.Join(DOTween.To(() => glow.color, c => glow.color = c, faint, 0.35f));
            }
            _lowPulse = seq.SetLoops(-1).SetLink(gameObject);
        }

        private void StartGleam()
        {
            if (gleam == null) return;
            _gleamLoop?.Kill();
            var parent = (RectTransform)gleam.parent;
            float half = parent.rect.width * 0.5f + gleam.rect.width;
            gleam.anchoredPosition = new Vector2(-half, 0f);
            _gleamLoop = DOTween.Sequence()
                .AppendInterval(gleamInterval)
                .Append(DOTween.To(() => gleam.anchoredPosition.x, x => gleam.anchoredPosition = new Vector2(x, 0f), half, 0.7f)
                    .SetEase(Ease.InOutSine))
                .AppendCallback(() => gleam.anchoredPosition = new Vector2(-half, 0f))
                .SetLoops(-1).SetLink(gameObject);
        }

        /// <summary>
        /// Car-speedometer numbers round the dial (0, 20, 40 ...) placed where the needle points at
        /// that HP, ending on the max HP itself, which takes the last step's place.
        /// </summary>
        private void BuildDial(float max)
        {
            if (needle == null || label == null || max <= 0f) return;
            var values = new List<float>();
            for (float v = 0f; v <= max + 0.01f; v += tickEvery) values.Add(v);
            values[values.Count - 1] = max; // a separate max label would sit on top of the last step
            int count = values.Count;
            while (_dialNumbers.Count < count)
            {
                var go = new GameObject("Kadran_Sayısı", typeof(RectTransform));
                go.transform.SetParent(needle.parent, false);
                go.transform.SetSiblingIndex(needle.GetSiblingIndex()); // under the needle
                var t = go.AddComponent<TextMeshProUGUI>();
                t.font = label.font;
                t.fontSize = dialFontSize;
                t.color = dialColor;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.raycastTarget = false;
                t.rectTransform.sizeDelta = new Vector2(40f, 20f);
                _dialNumbers.Add(t);
            }
            for (int i = 0; i < _dialNumbers.Count; i++)
            {
                TextMeshProUGUI t = _dialNumbers[i];
                t.gameObject.SetActive(i < count);
                if (i >= count) continue;
                float value = values[i];
                float deg = needleZeroDirection + Mathf.Lerp(needleEmptyAngle, needleFullAngle, value / max);
                Vector3 dir = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0f);
                t.text = Mathf.RoundToInt(value).ToString();
                t.rectTransform.localPosition = needle.localPosition + dir * dialRadius;
            }
        }

        private void BuildTicks(float max)
        {
            _lastMax = max;
            if (ticksRoot == null || max <= 0f) return;
            int count = Mathf.Max(0, Mathf.CeilToInt(max / tickEvery) - 1);
            while (_ticks.Count < count)
            {
                var go = new GameObject("Tick", typeof(RectTransform));
                go.transform.SetParent(ticksRoot, false);
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                img.color = tickColor;
                _ticks.Add(img);
            }
            for (int i = 0; i < _ticks.Count; i++)
            {
                bool on = i < count;
                _ticks[i].gameObject.SetActive(on);
                if (!on) continue;
                float x = (i + 1) * tickEvery / max;
                RectTransform rt = _ticks[i].rectTransform;
                rt.anchorMin = new Vector2(x, 0f);
                rt.anchorMax = new Vector2(x, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(2f, 0f);
                rt.anchoredPosition = Vector2.zero;
            }
        }
    }
}
