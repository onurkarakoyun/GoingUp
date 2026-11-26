using DG.Tweening;
using Elevator.Core.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elevator.Menu
{
    /// <summary>
    /// Brass-and-walnut menu plaque. On hover the plate warms up, a soft amber glow flickers on behind
    /// it like an old bulb catching, and it lifts a little. (The lamp fields are optional leftovers.)
    /// Hover and gamepad/keyboard focus share the same look: hovering selects the plaque.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, Elevator.UI.IFocusVisual
    {
        [SerializeField] private Image plate;
        [SerializeField] private Image lamp;
        [SerializeField] private Image lampGlow;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color plateIdle = new Color(0.86f, 0.84f, 0.8f);
        [SerializeField] private Color plateHot = Color.white;
        [SerializeField] private Color plateOff = new Color(0.35f, 0.33f, 0.32f);
        [SerializeField] private Color glowColor = new Color(1f, 0.7f, 0.35f);
        [SerializeField] private Color labelIdle = new Color(0.86f, 0.78f, 0.66f);
        [SerializeField] private Color labelHot = new Color(1f, 0.93f, 0.8f);
        [SerializeField] private Color labelDisabled = new Color(0.4f, 0.37f, 0.33f);

        [Header("Audio")]
        [SerializeField] private SoundCue hoverSound;
        [SerializeField] private SoundCue pressSound;

        private Button _button;
        private bool _lampOn = true;

        public Button Button => _button != null ? _button : (_button = GetComponent<Button>());
        /// <summary>Glow behind the plate (the menu sparks these).</summary>
        public Image Lamp => lampGlow != null ? lampGlow : lamp;

        private void Awake()
        {
            _button = GetComponent<Button>();
            Refresh(false);
        }

        public void SetAvailable(bool available)
        {
            Button.interactable = available;
            Refresh(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Button.interactable || !_lampOn) return;
            // Hover selects, so a gamepad picks up where the mouse left off; OnSelect does the warm-up.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
            else WarmUp();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            else CoolDown();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (Button.interactable && _lampOn) WarmUp();
        }

        public void OnDeselect(BaseEventData eventData) => CoolDown();

        private void WarmUp()
        {
            Refresh(true);
            hoverSound.Play();
            // Button Press Juice: hover = 1.06 over 80 ms ease-out, label lifted 2 px.
            transform.DOKill();
            transform.DOScale(1.06f, 0.08f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            Lift(2f);
            Flicker();
        }

        private void CoolDown()
        {
            if (!_lampOn) return;
            Refresh(false);
            transform.DOKill();
            transform.DOScale(1f, 0.12f).SetUpdate(true).SetLink(gameObject);
            Lift(0f);
        }

        private Vector2? _labelRest;

        private void Lift(float pixels)
        {
            if (label == null) return;
            RectTransform rt = label.rectTransform;
            _labelRest ??= rt.anchoredPosition;
            rt.DOKill();
            DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, _labelRest.Value + new Vector2(0f, pixels), 0.08f)
                .SetEase(Ease.OutQuad).SetTarget(rt).SetUpdate(true).SetLink(gameObject);
        }

        // The bulb behind the plaque stutters before it catches.
        private void Flicker()
        {
            if (lampGlow == null) return;
            Color hot = new Color(glowColor.r, glowColor.g, glowColor.b, 0.55f);
            Color dim = new Color(glowColor.r, glowColor.g, glowColor.b, 0.1f);
            DOTween.Kill(lampGlow);
            DOTween.Sequence().SetTarget(lampGlow)
                .AppendCallback(() => lampGlow.color = dim).AppendInterval(0.04f)
                .AppendCallback(() => lampGlow.color = hot).AppendInterval(0.05f)
                .AppendCallback(() => lampGlow.color = dim).AppendInterval(0.03f)
                .AppendCallback(() => lampGlow.color = hot)
                .SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Quick bright flash + mechanical press.</summary>
        public Tween PlayPress()
        {
            if (plate != null) plate.color = plateHot;
            if (lampGlow != null) lampGlow.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.9f);
            pressSound.Play();
            // Press: squash to 0.94 in 40 ms, then overshoot to 1.08 and settle at 1.0 (160 ms, ease-out back).
            transform.DOKill();
            return DOTween.Sequence()
                .Append(transform.DOScale(0.94f, 0.04f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(1.08f, 0.06f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(1f, 0.1f).SetEase(Ease.OutBack))
                .SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Power cut: the plate goes dark.</summary>
        public void LampOff()
        {
            _lampOn = false;
            if (plate != null) plate.color = plateOff;
            if (lampGlow != null) lampGlow.color = new Color(0f, 0f, 0f, 0f);
            if (lamp != null) lamp.color = new Color(0.12f, 0.08f, 0.08f);
            if (label != null) label.color = labelDisabled;
        }

        private void Refresh(bool hover)
        {
            if (!_lampOn) return;
            bool available = Button.interactable;
            if (plate != null) plate.color = !available ? plateOff : hover ? plateHot : plateIdle;
            if (lampGlow != null) lampGlow.color = new Color(glowColor.r, glowColor.g, glowColor.b, available && hover ? 0.55f : 0f);
            if (label != null) label.color = !available ? labelDisabled : hover ? labelHot : labelIdle;
        }
    }
}
