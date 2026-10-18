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
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private SoundCue pickupSound;
        [SerializeField, Min(0.5f)] private float holdSeconds = 2.6f;

        private readonly Queue<ItemData> _queue = new Queue<ItemData>();
        private CanvasGroup _group;
        private bool _showing;
        private Vector2 _home;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _home = ((RectTransform)transform).anchoredPosition;
        }

        private void OnEnable()
        {
            if (itemCollected != null) itemCollected.Raised += OnCollected;
        }

        private void OnDisable()
        {
            if (itemCollected != null) itemCollected.Raised -= OnCollected;
        }

        private void OnCollected(ItemData item)
        {
            if (item == null) return;
            pickupSound.Play();
            _queue.Enqueue(item);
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
            ItemData item = _queue.Dequeue();
            if (icon != null)
            {
                icon.sprite = item.Icon;
                icon.enabled = item.Icon != null;
                icon.preserveAspect = true;
            }
            if (title != null) title.text = Loc.Get($"item.{item.Id}.name", item.ItemName);
            if (description != null) description.text = Loc.Get($"item.{item.Id}.desc", item.Description);

            var rt = (RectTransform)transform;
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
    }
}
