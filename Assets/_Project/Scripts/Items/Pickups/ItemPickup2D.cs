using System;
using DG.Tweening;
using Elevator.Core.Feel;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>
    /// World pickup for a passive item. Shows the item icon with its name underneath; walking
    /// close opens a small card with what it does, so the choice is informed. Collected on touch.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ItemPickup2D : MonoBehaviour, IChoiceOption
    {
        [SerializeField] private ItemData item;
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private float iconWorldSize = 1.35f;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobDuration = 0.9f;

        [Header("Info card")]
        [SerializeField] private TMP_FontAsset infoFont;
        [Tooltip("The description opens when the player is this close.")]
        [SerializeField] private float infoRadius = 3.2f;
        [SerializeField] private float infoWidth = 2.9f;

        private bool _collected;
        private TextMeshPro _name, _desc;
        private SpriteRenderer _card;
        private Transform _player;
        private float _open;
        // Pick-one rooms keep every card open, so the choices can be compared before walking on one.
        private bool _alwaysOpen;

        // Only the item nearest the player opens its card, so neighbours never overlap.
        private static readonly System.Collections.Generic.List<ItemPickup2D> Active = new System.Collections.Generic.List<ItemPickup2D>();
        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        private bool IsNearest()
        {
            float mine = ((Vector2)(_player.position - transform.position)).sqrMagnitude;
            foreach (ItemPickup2D other in Active)
            {
                if (other == this || other._collected) continue;
                if (((Vector2)(_player.position - other.transform.position)).sqrMagnitude < mine) return false;
            }
            return true;
        }

        public ItemData Item => item;

        /// <summary>Taken by the player (for pick-1-of-N groups).</summary>
        public event Action<IChoiceOption> Chosen;

        public void SetItem(ItemData newItem)
        {
            item = newItem;
            ApplyVisual();
        }

        private void Start()
        {
            _alwaysOpen = GetComponentInParent<ChoiceGroup>() != null;
            if (_alwaysOpen) infoWidth = Mathf.Min(infoWidth, 2.6f);
            ApplyVisual();
            BuildInfo();
            if (iconRenderer != null)
            {
                Transform t = iconRenderer.transform;
                t.DOLocalMoveY(t.localPosition.y + bobHeight, bobDuration)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            }
        }

        private void ApplyVisual()
        {
            if (iconRenderer == null || item == null) return;
            iconRenderer.sprite = item.Icon;
            if (item.Icon != null)
            {
                float size = Mathf.Max(item.Icon.bounds.size.x, item.Icon.bounds.size.y);
                if (size > 0f) iconRenderer.transform.localScale = Vector3.one * (iconWorldSize / size);
            }
            name = $"ItemPickup_{item.Id}";
        }

        // ------------------------------------------------------------------ info card

        private void BuildInfo()
        {
            if (item == null || _name != null) return;
            int layer = iconRenderer != null ? iconRenderer.sortingLayerID : 0;
            int order = iconRenderer != null ? iconRenderer.sortingOrder + 20 : 30;
            // A warm glow behind the painted icon so it reads on the dark floors.
            if (iconRenderer != null)
                FxKit.Halo(iconRenderer.transform.parent != null ? iconRenderer.transform.parent : transform,
                    FxKit.Alpha(new Color(1f, 0.78f, 0.45f), 0.5f), iconWorldSize * 1.9f, layer, iconRenderer.sortingOrder - 1, 0.12f);

            var cardGo = new GameObject("Bilgi_Kartı");
            cardGo.transform.SetParent(transform, false);
            cardGo.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            _card = cardGo.AddComponent<SpriteRenderer>();
            _card.sprite = FxKit.Square;
            _card.sortingLayerID = layer;
            _card.sortingOrder = order;
            _card.color = new Color(0.07f, 0.045f, 0.09f, 0f);

            _name = Label("Ad", order + 1, 2.6f, new Color(1f, 0.82f, 0.4f), FontStyles.Bold);
            _name.text = Loc.Upper(Loc.Get($"item.{item.Id}.name", item.ItemName));
            // One line that shrinks to fit, so long names never run into the next item's.
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _name.rectTransform.sizeDelta = new Vector2(2.7f, 0.5f);
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 1.5f;
            _name.fontSizeMax = 2.6f;
            _name.transform.localPosition = new Vector3(0f, -0.98f, 0f);

            _desc = Label("Açıklama", order + 1, 2.1f, new Color(0.96f, 0.9f, 0.8f), FontStyles.Normal);
            _desc.text = Loc.Get($"item.{item.Id}.desc", item.Description);
            _desc.rectTransform.pivot = new Vector2(0.5f, 1f);
            _desc.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            _desc.alpha = 0f;
            _desc.ForceMeshUpdate();
            SizeCard();
        }

        private TextMeshPro Label(string label, int order, float size, Color color, FontStyles style)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var t = go.AddComponent<TextMeshPro>();
            if (infoFont != null) t.font = infoFont;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Top;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(infoWidth, 0.5f);
            t.sortingOrder = order;
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(15, 8, 20, 255);
            if (iconRenderer != null) t.GetComponent<MeshRenderer>().sortingLayerID = iconRenderer.sortingLayerID;
            return t;
        }

        private void SizeCard()
        {
            float h = _desc.preferredHeight;
            _desc.rectTransform.sizeDelta = new Vector2(infoWidth, h + 0.05f);
            float top = -0.8f, bottom = -1.2f - h - 0.12f;
            _card.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0f);
            _card.transform.localScale = new Vector3(infoWidth + 0.3f, top - bottom, 1f);
        }

        private void Update()
        {
            if (_desc == null) return;
            if (_player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _player = p.transform;
            }
            bool near = !_collected && (_alwaysOpen
                || (_player != null && Vector2.Distance(_player.position, transform.position) <= infoRadius && IsNearest()));
            _open = Mathf.MoveTowards(_open, near ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            _name.alpha = Mathf.MoveTowards(_name.alpha, _collected ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            _desc.alpha = _open;
            _card.color = new Color(0.07f, 0.045f, 0.09f, 0.82f * _open);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || item == null) return;

            IItemCollector collector = null;
            if (other.attachedRigidbody != null) other.attachedRigidbody.TryGetComponent(out collector);
            if (collector == null) other.TryGetComponent(out collector);
            if (collector == null || !collector.TryCollect(item)) return;

            _collected = true;
            Chosen?.Invoke(this);
            GetComponent<Collider2D>().enabled = false;
            if (shadow != null) shadow.enabled = false;

            Transform visual = iconRenderer != null ? iconRenderer.transform : transform;
            visual.DOKill();
            DOTween.Sequence()
                .Append(visual.DOScale(visual.localScale * 1.5f, 0.12f).SetEase(Ease.OutQuad))
                .Append(visual.DOScale(Vector3.zero, 0.18f).SetEase(Ease.InBack))
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
        }

        /// <summary>Another option of the group was taken: sink away without giving anything.</summary>
        public void Withdraw()
        {
            if (_collected) return;
            _collected = true;
            GetComponent<Collider2D>().enabled = false;
            if (shadow != null) shadow.enabled = false;
            Transform visual = iconRenderer != null ? iconRenderer.transform : transform;
            visual.DOKill();
            DOTween.Sequence()
                .Append(visual.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack))
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
            if (iconRenderer != null)
            {
                DOTween.To(() => iconRenderer.color, c => iconRenderer.color = c, new Color(0.3f, 0.3f, 0.3f, 0f), 0.35f)
                    .SetTarget(iconRenderer).SetLink(gameObject);
            }
        }
    }
}
