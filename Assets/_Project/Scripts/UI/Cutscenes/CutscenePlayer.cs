using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Full-screen cutscene overlay: panels cross-fade with a Ken Burns drift and a typed caption.
    /// Space / click / E advances; hold Esc skips the rest.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class CutscenePlayer : MonoBehaviour, Elevator.Core.GameFlow.ICutscenePlayer
    {
        [SerializeField] private RawImage imageA;
        [SerializeField] private RawImage imageB;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private Image skipRing;
        [SerializeField, Min(0.1f)] private float fade = 0.8f;
        [SerializeField, Min(5f)] private float charsPerSecond = 38f;
        [SerializeField, Min(0.2f)] private float holdToSkip = 0.9f;
        [SerializeField] private SoundCue pageSound;
        [SerializeField] private SoundChannelSO musicChannel;
        [SerializeField] private SoundId music = SoundId.MusicMenu;

        public static CutscenePlayer Instance { get; private set; }

        private CanvasGroup _group;
        private bool _advance;
        private float _skipHeld;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = _group.interactable = false;
        }

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            Elevator.Core.Timing.GameTime.Resume(this);
            SfxGate.Release(this);
            if (Instance == this) Instance = null;
        }

        /// <summary>True if this cutscene should play now (not already seen in this slot).</summary>
        public static bool ShouldPlay(CutsceneSO cutscene) =>
            cutscene != null && cutscene.Panels.Length > 0 &&
            (!cutscene.OncePerSlot || PlayerPrefs.GetInt(SaveSlots.Key("cutscene." + cutscene.Id), 0) == 0);

        public async Awaitable PlayIfNew(ScriptableObject cutscene)
        {
            if (cutscene is CutsceneSO c && ShouldPlay(c)) await PlayAsync(c);
        }

        public async Awaitable PlayAsync(CutsceneSO cutscene)
        {
            if (cutscene == null || cutscene.Panels.Length == 0) return;
            if (cutscene.OncePerSlot)
            {
                PlayerPrefs.SetInt(SaveSlots.Key("cutscene." + cutscene.Id), 1);
                PlayerPrefs.Save();
            }
            // Music only, and the world holds still behind the panels (nothing can hurt the player).
            SfxGate.Hold(this);
            Elevator.Core.Timing.GameTime.Pause(this);
            if (musicChannel != null && music != SoundId.None) musicChannel.Raise(music);

            _group.blocksRaycasts = true;
            imageA.color = imageB.color = new Color(1f, 1f, 1f, 0f);
            caption.text = "";
            if (hint != null) hint.text = Loc.Get("ui.cutscene.hint", "Space: next   ·   hold Esc: skip");
            await Fade(_group, 1f, 0.4f);

            RawImage front = imageA, back = imageB;
            bool skipped = false;
            foreach (CutsceneSO.Panel p in cutscene.Panels)
            {
                if (skipped) break;
                ShowImage(back, p);
                back.transform.SetAsLastSibling();
                caption.transform.parent.SetAsLastSibling();
                Tween inTween = DOTween.To(() => back.color.a, a => back.color = new Color(1f, 1f, 1f, a), 1f, fade).SetUpdate(true).SetLink(gameObject);
                DOTween.To(() => front.color.a, a => front.color = new Color(1f, 1f, 1f, a), 0f, fade).SetUpdate(true).SetLink(gameObject);
                pageSound.Play();

                string text = Loc.Get(p.CaptionKey, p.CaptionFallback);
                caption.text = text;
                caption.maxVisibleCharacters = 0;
                float t = 0f, typed = 0f;
                _advance = false;
                while (t < p.Seconds + text.Length / charsPerSecond)
                {
                    float dt = Time.unscaledDeltaTime;
                    t += dt;
                    typed = Mathf.Min(text.Length, typed + dt * charsPerSecond);
                    caption.maxVisibleCharacters = Mathf.FloorToInt(typed);
                    Drift(back, p, t / (p.Seconds + text.Length / charsPerSecond));
                    if (SkipHeld(dt)) { skipped = true; break; }
                    if (_advance || AdvancePressed())
                    {
                        if (typed < text.Length) { typed = text.Length; _advance = false; }
                        else break;
                    }
                    await Awaitable.NextFrameAsync();
                }
                if (inTween.IsActive()) inTween.Complete();
                (front, back) = (back, front);
            }

            await Fade(_group, 0f, 0.6f);
            _group.blocksRaycasts = false;
            if (skipRing != null) skipRing.fillAmount = 0f;
            Elevator.Core.Timing.GameTime.Resume(this);
            SfxGate.Release(this);
        }

        private static void ShowImage(RawImage img, CutsceneSO.Panel p)
        {
            img.texture = p.Image != null ? p.Image.texture : null;
            img.uvRect = p.Image != null ? UvOf(p.Image) : new Rect(0, 0, 1, 1);
            Fit(img, p.Image);
            img.color = new Color(1f, 1f, 1f, 0f);
        }

        private static Rect UvOf(Sprite s)
        {
            Rect r = s.textureRect;
            float w = s.texture.width, h = s.texture.height;
            return new Rect(r.x / w, r.y / h, r.width / w, r.height / h);
        }

        /// <summary>Cover the screen keeping the art's aspect.</summary>
        private static void Fit(RawImage img, Sprite s)
        {
            var parent = (RectTransform)img.rectTransform.parent;
            Vector2 area = parent.rect.size;
            float aspect = s != null ? s.rect.width / s.rect.height : 16f / 9f;
            float w = area.x, h = area.x / aspect;
            if (h < area.y) { h = area.y; w = h * aspect; }
            img.rectTransform.sizeDelta = new Vector2(w, h);
        }

        private static void Drift(RawImage img, CutsceneSO.Panel p, float k)
        {
            k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
            var parent = (RectTransform)img.rectTransform.parent;
            img.rectTransform.localScale = Vector3.one * Mathf.Lerp(p.Zoom.x, p.Zoom.y, k);
            Vector2 off = Vector2.Lerp(p.PanFrom, p.PanTo, k);
            img.rectTransform.anchoredPosition = new Vector2(off.x * parent.rect.width, off.y * parent.rect.height);
        }

        private static bool AdvancePressed()
        {
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) ||
                   (m != null && m.leftButton.wasPressedThisFrame);
        }

        private bool SkipHeld(float dt)
        {
            Keyboard k = Keyboard.current;
            bool held = k != null && k.escapeKey.isPressed;
            _skipHeld = held ? _skipHeld + dt : 0f;
            if (skipRing != null) skipRing.fillAmount = Mathf.Clamp01(_skipHeld / holdToSkip);
            return _skipHeld >= holdToSkip;
        }

        private async Awaitable Fade(CanvasGroup g, float to, float seconds)
        {
            Tween t = DOTween.To(() => g.alpha, a => g.alpha = a, to, seconds).SetUpdate(true).SetLink(gameObject);
            while (t.IsActive() && t.IsPlaying()) await Awaitable.NextFrameAsync();
        }
    }
}
