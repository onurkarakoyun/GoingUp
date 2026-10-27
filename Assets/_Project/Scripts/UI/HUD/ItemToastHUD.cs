using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// "You got X" banner: item icon, name and what it does, shown for a moment when an item is
    /// collected. Several pickups in a row queue up.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ItemToastHUD : MonoBehaviour
    {
        [SerializeField] private ItemCollectedChannelSO itemCollected;
        [SerializeField] private SynergyChannelSO synergyActivated;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private SoundCue pickupSound;
        [SerializeField, Min(0.5f)] private float holdSeconds = 2.6f;

        private struct Entry
        {
            public Sprite Icon;
            public string Title, Description;
            public Color TitleColor;
        }

        private readonly Queue<Entry> _queue = new Queue<Entry>();
        private Color _titleColor;
        private CanvasGroup _group;
        private bool _showing;
        private Vector2 _home;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _home = ((RectTransform)transform).anchoredPosition;
            if (title != null) _titleColor = title.color;
        }

        private void OnEnable()
        {
            if (itemCollected != null) itemCollected.Raised += OnCollected;
            if (synergyActivated != null) synergyActivated.Raised += OnSynergy;
        }

        private void OnDisable()
        {
            if (itemCollected != null) itemCollected.Raised -= OnCollected;
            if (synergyActivated != null) synergyActivated.Raised -= OnSynergy;
        }

        private void OnCollected(ItemData item)
        {
            if (item == null) return;
            pickupSound.Play();
            _queue.Enqueue(new Entry
            {
                Icon = item.Icon,
                Title = Loc.Get($"item.{item.Id}.name", item.ItemName) + TagSuffix(item.Tags),
                Description = Loc.Get($"item.{item.Id}.desc", item.Description),
                TitleColor = _titleColor
            });
            if (!_showing) ShowNext();
        }

        /// <summary>"  <size=70%>[Electric / Metal]</size>" so the player can plan synergies.</summary>
        private static string TagSuffix(ItemTag tags)
        {
            if (tags == ItemTag.None) return "";
            var names = new List<string>();
            foreach (ItemTag t in new[] { ItemTag.Electric, ItemTag.Metal, ItemTag.Swift, ItemTag.Guard })
            {
                if ((tags & t) != 0) names.Add(Loc.Get($"tag.{t.ToString().ToLowerInvariant()}", t.ToString()));
            }
            return "  <size=70%><color=#B8B0A0>[" + string.Join(" / ", names) + "]</color></size>";
        }

        private void OnSynergy(ItemSynergySO synergy)
        {
            if (synergy == null) return;
            _queue.Enqueue(new Entry
            {
                Icon = synergy.Icon,
                Title = Loc.Get("ui.synergy_unlocked", "SYNERGY") + ": " + Loc.Get(synergy.NameKey, synergy.Id),
                Description = Loc.Get(synergy.DescKey, ""),
                TitleColor = synergy.Color
            });
            if (!_showing) ShowNext();
        }

        private void ShowNext()
        {
            if (_queue.Count == 0)
            {
                _showing = false;
                return;
            }
            _showing = true;
            Entry e = _queue.Dequeue();
            if (icon != null)
            {
                icon.sprite = e.Icon;
                icon.enabled = e.Icon != null;
                icon.preserveAspect = true;
            }
            if (title != null)
            {
                title.text = e.Title;
                title.color = e.TitleColor;
            }
            if (description != null) description.text = e.Description;

            var rt = (RectTransform)transform;
            FitToText(rt);
            Vector2 home = _home;
            _group.DOKill();
            rt.anchoredPosition = home + new Vector2(0f, -30f);
            DOTween.Sequence()
                .Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.2f))
                .Join(DOTween.To(() => rt.anchoredPosition, p => rt.anchoredPosition = p, home, 0.25f).SetEase(Ease.OutBack))
                .AppendInterval(holdSeconds)
                .Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, 0.35f))
                .SetTarget(_group).SetLink(gameObject)
                .OnComplete(ShowNext);
        }

        // Grow the card (upward) so long descriptions never spill out.
        private void FitToText(RectTransform card)
        {
            if (description == null) return;
            if (_baseHeight <= 0f) { _baseHeight = card.sizeDelta.y; _descBaseHeight = description.rectTransform.sizeDelta.y; }
            if (description.enableAutoSizing)
            {
                // The card grows instead; keep the text at its designed size.
                description.enableAutoSizing = false;
                description.fontSize = description.fontSizeMax;
                description.overflowMode = TMPro.TextOverflowModes.Overflow;
            }
            RectTransform d = description.rectTransform;
            float need = description.GetPreferredValues(description.text, d.rect.width, 0f).y;
            float extra = Mathf.Max(0f, need + 8f - _descBaseHeight);
            d.sizeDelta = new Vector2(d.sizeDelta.x, _descBaseHeight + extra);
            card.sizeDelta = new Vector2(card.sizeDelta.x, _baseHeight + extra);
        }

        private float _baseHeight, _descBaseHeight;
    }
}