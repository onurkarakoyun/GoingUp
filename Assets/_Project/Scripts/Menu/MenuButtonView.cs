using DG.Tweening;
using Elevator.Core.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elevator.Menu
{
    /// <summary>Riveted metal menu button with a red warning lamp that brightens on hover.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image lamp;
        [SerializeField] private Image lampGlow;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color lampIdle = new Color(0.62f, 0.13f, 0.15f);
        [SerializeField] private Color lampHot = new Color(1f, 0.32f, 0.33f);
        [SerializeField] private Color lampDisabled = new Color(0.22f, 0.2f, 0.2f);
        [SerializeField] private Color labelIdle = new Color(0.86f, 0.78f, 0.66f);
        [SerializeField] private Color labelHot = new Color(1f, 0.93f, 0.8f);
        [SerializeField] private Color labelDisabled = new Color(0.4f, 0.37f, 0.33f);

        [Header("Audio")]
        [SerializeField] private SoundCue hoverSound;
        [SerializeField] private SoundCue pressSound;

        private Button _button;
        private bool _lampOn = true;

        public Button Button => _button != null ? _button : (_button = GetComponent<Button>());
        public Image Lamp => lamp;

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
            Refresh(true);
            hoverSound.Play();
            lamp.transform.DOKill();
            lamp.transform.DOScale(1.18f, 0.12f).SetUpdate(true).SetLink(gameObject);
            transform.DOKill();
            transform.DOScale(1.04f, 0.12f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            Flicker();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_lampOn) return;
            Refresh(false);
            lamp.transform.DOKill();
            lamp.transform.DOScale(1f, 0.12f).SetUpdate(true).SetLink(gameObject);
            transform.DOKill();
            transform.DOScale(1f, 0.12f).SetUpdate(true).SetLink(gameObject);
        }

        // The old bulb stutters before it catches.
        private void Flicker()
        {
            if (lampGlow == null) return;
            Color hot = new Color(lampHot.r, lampHot.g, lampHot.b, 0.75f);
            Color dim = new Color(lampHot.r, lampHot.g, lampHot.b, 0.15f);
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
            SetLamp(lampHot * 1.3f, 1f);
            pressSound.Play();
            return DOTween.Sequence()
                .Append(transform.DOPunchScale(new Vector3(-0.08f, -0.12f, 0f), 0.25f, 8, 0.6f))
                .Join(lamp.transform.DOPunchScale(Vector3.one * 0.5f, 0.25f, 6, 0.5f))
                .SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Lamp goes dark (power cut).</summary>
        public void LampOff()
        {
            _lampOn = false;
            lamp.transform.DOKill();
            lamp.transform.localScale = Vector3.one;
            SetLamp(new Color(0.12f, 0.08f, 0.08f), 0f);
        }

        private void Refresh(bool hover)
        {
            if (!_lampOn) return;
            bool available = Button.interactable;
            if (!available)
            {
                SetLamp(lampDisabled, 0f);
                if (label != null) label.color = labelDisabled;
                return;
            }
            SetLamp(hover ? lampHot : lampIdle, hover ? 0.75f : 0.25f);
            if (label != null) label.color = hover ? labelHot : labelIdle;
        }

        private void SetLamp(Color color, float glowAlpha)
        {
            if (lamp != null) lamp.color = color;
            if (lampGlow != null) lampGlow.color = new Color(color.r, color.g, color.b, glowAlpha);
        }
    }
}
