using System;
using DG.Tweening;
using Elevator.Core.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Elevator.UI;

namespace Elevator.Menu.Compendium
{
    /// <summary>Square archive card: icon, thin outline, short name. Template is cloned per entry.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class CompendiumCardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image outline;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color outlineIdle = new Color(0.36f, 0.27f, 0.19f);
        [SerializeField] private Color outlineHover = new Color(0.62f, 0.45f, 0.28f);
        [SerializeField] private Color outlineSelected = new Color(0.85f, 0.47f, 0.14f);
        [SerializeField] private SoundCue hoverSound;

        private Button _button;
        private bool _selected;
        private Action<CompendiumCardView> _clicked;

        public CompendiumEntry Entry { get; private set; }
        public int Index { get; private set; }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(() => _clicked?.Invoke(this));
        }

        public void Bind(CompendiumEntry entry, int index, Action<CompendiumCardView> clicked)
        {
            Entry = entry;
            Index = index;
            _clicked = clicked;
            icon.sprite = entry.Icon;
            icon.color = entry.Icon != null ? entry.IconTint : new Color(0f, 0f, 0f, 0f);
            icon.preserveAspect = true;
            Tilt(icon.rectTransform, entry.IconAngle);
            RefreshText();
            SetSelected(false);
        }

        public void RefreshText()
        {
            if (label != null && Entry != null) label.text = Entry.Title();
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            outline.color = selected ? outlineSelected : outlineIdle;
            transform.DOKill();
            transform.localScale = Vector3.one;
            if (selected) transform.DOPunchScale(Vector3.one * 0.08f, 0.2f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_selected) return;
            outline.color = outlineHover;
            hoverSound.Play();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_selected) return;
            outline.color = outlineIdle;
        }

        /// <summary>
        /// The book look (called on the template, so every clone inherits it): the icon alone on
        /// the page, a soft glow behind it for the state (none, faint blue on hover, blue when picked).
        /// </summary>
        internal void ApplyStyle()
        {
            // Icon straight on the book page: no tile, only a glow that shows hover and pick.
            outlineIdle = new Color(1f, 1f, 1f, 0f);
            outlineHover = new Color(0.55f, 0.7f, 1f, 0.3f);
            outlineSelected = new Color(0.45f, 0.6f, 1f, 0.55f);
            outline.sprite = UiShapes.SoftDot;
            outline.type = Image.Type.Simple;
            outline.color = outlineIdle;
            Transform inner = transform.Find("İç");
            if (inner != null && inner.TryGetComponent(out Image fill)) fill.enabled = false;
            Transform back = transform.Find("Simge_Arkaplan");
            if (back != null && back.TryGetComponent(out Image b)) b.enabled = false;
            var irt2 = icon.rectTransform;
            irt2.anchoredPosition = new Vector2(0f, -20f);
            irt2.sizeDelta = new Vector2(100f, 100f);
            if (label != null) label.gameObject.SetActive(false);
        }

        /// <summary>Lean an icon: a long horizontal sprite tilted 45 degrees spans less of the box, so it grows a little.</summary>
        internal static void Tilt(RectTransform rt, float angle)
        {
            // Spin around the middle (card icons are pinned by their top-left corner).
            Vector2 centre = new Vector2(0.5f, 0.5f);
            if (rt.pivot != centre)
            {
                Vector2 d = centre - rt.pivot;
                rt.anchoredPosition += new Vector2(d.x * rt.rect.width, d.y * rt.rect.height);
                rt.pivot = centre;
            }
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            rt.localScale = Vector3.one * (Mathf.Approximately(angle, 0f) ? 1f : 1.25f);
        }
    }
}
