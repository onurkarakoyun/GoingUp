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
        /// The clean look (called on the template, so every clone inherits it): a dark rounded
        /// tile with a thin rim that shows the state (muted, light on hover, gold when picked),
        /// a soft dot behind the icon and a name that shrinks or trims instead of spilling.
        /// </summary>
        internal void ApplyStyle()
        {
            outlineIdle = new Color(0.32f, 0.24f, 0.38f, 1f);
            outlineHover = new Color(0.72f, 0.6f, 0.8f, 1f);
            outlineSelected = new Color(0.91f, 0.76f, 0.48f, 1f);

            // The card's own image is the rim; its "İç" child the fill.
            outline.sprite = UiShapes.Rounded;
            outline.type = Image.Type.Sliced;
            outline.pixelsPerUnitMultiplier = 1f;
            outline.color = outlineIdle;
            Transform inner = transform.Find("İç");
            if (inner != null)
            {
                var fill = inner.GetComponent<Image>();
                if (fill != null)
                {
                    fill.sprite = UiShapes.Rounded;
                    fill.type = Image.Type.Sliced;
                    fill.color = new Color(0.12f, 0.085f, 0.15f, 1f);
                }
                var irt = (RectTransform)inner;
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(2.5f, 2.5f); irt.offsetMax = new Vector2(-2.5f, -2.5f);
            }
            Transform back = transform.Find("Simge_Arkaplan");
            if (back != null)
            {
                var b = back.GetComponent<Image>();
                if (b != null) { b.sprite = UiShapes.SoftDot; b.type = Image.Type.Simple; b.color = new Color(0.55f, 0.4f, 0.7f, 0.28f); }
                var brt = (RectTransform)back;
                brt.anchoredPosition = new Vector2(0f, -10f);
                brt.sizeDelta = new Vector2(104f, 104f);
            }
            var irt2 = icon.rectTransform;
            irt2.anchoredPosition = new Vector2(0f, -22f);
            irt2.sizeDelta = new Vector2(78f, 78f);
            if (label != null)
            {
                RectTransform lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 0f);
                lrt.pivot = new Vector2(0.5f, 0f);
                lrt.anchoredPosition = new Vector2(0f, 8f);
                lrt.sizeDelta = new Vector2(-16f, 40f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 13f;
                label.fontSizeMax = 19f;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.color = new Color(0.93f, 0.88f, 0.8f, 1f);
            }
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
