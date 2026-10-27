using DG.Tweening;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// A product lying on the floor in front of a vending machine, with its price tag above it.
    /// Stand on it and press Interact (E) to buy.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ShopOffer : MonoBehaviour, IInteractable
    {
        private VendingMachine _machine;
        private int _index;
        private SpriteRenderer _icon;
        private SpriteRenderer _glow;
        private SpriteRenderer _shadow;
        private TextMeshPro _price;
        private Transform _visual;
        private Transform _player;
        private bool _gone;
        private bool _focused;

        // ------------------------------------------------------------------ build

        internal void Build(VendingMachine machine, int index, Sprite icon, float iconSize, int price,
                            Sprite shadow, Sprite glow, Sprite scrap, TMP_FontAsset font)
        {
            _machine = machine;
            _index = index;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            if (shadow != null)
            {
                _shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
                _shadow.transform.SetParent(transform, false);
                _shadow.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                _shadow.sprite = shadow;
                _shadow.color = new Color(0f, 0f, 0f, 0.45f);
                _shadow.sortingOrder = 6;
                Fit(_shadow, iconSize * 1.1f);
                _shadow.transform.localScale = new Vector3(_shadow.transform.localScale.x, _shadow.transform.localScale.y * 0.35f, 1f);
            }
            if (glow != null)
            {
                _glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
                _glow.transform.SetParent(_visual, false);
                _glow.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                _glow.sprite = glow;
                _glow.color = new Color(1f, 0.75f, 0.35f, 0f);
                _glow.sortingOrder = 7;
                Fit(_glow, iconSize * 2.1f);
            }
            _icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            _icon.transform.SetParent(_visual, false);
            _icon.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            _icon.sprite = icon;
            _icon.sortingOrder = 8;
            Fit(_icon, iconSize);

            var tag = new GameObject("Price");
            tag.transform.SetParent(transform, false);
            tag.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            _price = tag.AddComponent<TextMeshPro>();
            if (font != null) _price.font = font;
            _price.fontSize = 3f;
            _price.alignment = TextAlignmentOptions.Center;
            _price.rectTransform.sizeDelta = new Vector2(2f, 0.6f);
            _price.sortingOrder = 30;
            _price.text = price.ToString();
            if (scrap != null)
            {
                var coin = new GameObject("Scrap").AddComponent<SpriteRenderer>();
                coin.transform.SetParent(tag.transform, false);
                coin.transform.localPosition = new Vector3(0.42f + 0.09f * price.ToString().Length, 0.02f, 0f);
                coin.sprite = scrap;
                coin.sortingOrder = 30;
                Fit(coin, 0.28f);
            }
            RefreshPriceColor();
        }

        private static void Fit(SpriteRenderer sr, float size)
        {
            if (sr.sprite == null) return;
            float s = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            if (s > 0f) sr.transform.localScale = Vector3.one * (size / s);
        }

        /// <summary>Pops out of the machine and lands on its spot.</summary>
        internal void DropFrom(Vector3 from, float delay)
        {
            Vector3 home = _visual.localPosition;
            if (delay <= 0f)
            {
                StartBob();
                return;
            }
            Vector3 local = transform.InverseTransformPoint(from);
            _visual.localPosition = local;
            _visual.localScale = Vector3.one * 0.4f;
            if (_price != null) _price.alpha = 0f;
            DOTween.Sequence().SetDelay(delay).SetLink(gameObject)
                .Append(_visual.DOLocalJump(home, 0.9f, 1, 0.45f).SetEase(Ease.OutQuad))
                .Join(_visual.DOScale(Vector3.one, 0.45f).SetEase(Ease.OutBack))
                .Append(_visual.DOPunchScale(new Vector3(0.15f, -0.15f, 0f), 0.2f, 6))
                .OnComplete(() =>
                {
                    if (_price != null) DOTween.To(() => _price.alpha, a => _price.alpha = a, 1f, 0.2f).SetLink(gameObject);
                    StartBob();
                });
        }

        private void StartBob()
        {
            if (_icon == null) return;
            Transform t = _icon.transform;
            t.DOLocalMoveY(t.localPosition.y + 0.1f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        }

        // ------------------------------------------------------------------ focus

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsPlayer(other)) InteractFocus.Enter(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayer(other)) InteractFocus.Exit(this);
        }

        private bool IsPlayer(Collider2D other)
        {
            if (other.isTrigger) return false;
            Rigidbody2D body = other.attachedRigidbody;
            bool p = body != null ? body.CompareTag("Player") : other.CompareTag("Player");
            if (p) _player = body != null ? body.transform : other.transform;
            return p;
        }

        private void OnEnable() => InteractFocus.Changed += OnFocusChanged;

        private void OnDisable()
        {
            InteractFocus.Changed -= OnFocusChanged;
            InteractFocus.Exit(this);
        }

        private void OnFocusChanged(IInteractable current)
        {
            bool on = ReferenceEquals(current, this);
            if (on == _focused) return;
            _focused = on;
            if (_glow != null)
            {
                _glow.DOKill();
                DOTween.To(() => _glow.color.a, a => _glow.color = new Color(1f, 0.75f, 0.35f, a), on ? 0.55f : 0f, 0.15f).SetTarget(_glow).SetLink(gameObject);
            }
            if (_visual != null)
            {
                _visual.DOKill();
                _visual.DOScale(on ? 1.15f : 1f, 0.15f).SetEase(Ease.OutBack).SetLink(gameObject);
            }
        }

        private void Update()
        {
            if (_focused) RefreshPriceColor();
        }

        private void RefreshPriceColor()
        {
            if (_price == null || _machine == null || _gone) return;
            _price.color = MetaProgress.Scrap >= _machine.PriceOf(_index) ? new Color(1f, 0.85f, 0.45f) : new Color(0.9f, 0.3f, 0.28f);
        }

        // ------------------------------------------------------------------ IInteractable

        public bool CanInteract => !_gone && _machine != null && _machine.CanBuy;

        public float FocusDistance => _player != null ? Vector2.Distance(_player.position, transform.position) : 99f;

        public string PromptTitle => _machine != null ? _machine.TitleOf(_index) : "";

        public string PromptBody => _machine != null ? _machine.BodyOf(_index) : "";

        public string PromptAction
        {
            get
            {
                if (_machine == null) return "";
                int price = _machine.PriceOf(_index);
                string color = MetaProgress.Scrap >= price ? "#7CD67C" : "#E63946";
                return $"{Loc.Get("ui.vending.buy", "Buy")}  <color={color}>{price} {Loc.Get("ui.vending.scrap", "scrap")}</color>";
            }
        }

        public Vector3 PromptAnchor => transform.position + Vector3.up * 1.6f;

        public void Interact() => _machine?.Buy(_index, this);

        // ------------------------------------------------------------------ outcomes

        internal void Bought(Transform player)
        {
            _gone = true;
            InteractFocus.Exit(this);
            if (_price != null) _price.enabled = false;
            if (_shadow != null) _shadow.enabled = false;
            if (_glow != null) _glow.enabled = false;
            _visual.DOKill();
            if (_icon != null) _icon.transform.DOKill();
            Vector3 target = player != null ? player.position + Vector3.up * 0.6f : transform.position;
            DOTween.Sequence().SetLink(gameObject)
                .Append(_visual.DOMove(target, 0.25f).SetEase(Ease.InQuad))
                .Join(_visual.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InBack))
                .OnComplete(() => Destroy(gameObject));
        }

        internal void Withdraw()
        {
            _gone = true;
            InteractFocus.Exit(this);
            if (_price != null) _price.color = new Color(0.45f, 0.42f, 0.38f);
            if (_glow != null) _glow.enabled = false;
            if (_icon != null)
            {
                _icon.transform.DOKill();
                _icon.color = new Color(0.35f, 0.35f, 0.35f, 0.75f);
            }
            DOTween.Sequence().SetDelay(0.4f).SetLink(gameObject)
                .Append(_visual.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack))
                .OnComplete(() => Destroy(gameObject));
        }

        internal void Shake()
        {
            if (_visual == null) return;
            _visual.DOKill(true);
            _visual.DOShakePosition(0.25f, new Vector3(0.08f, 0f, 0f), 30).SetLink(gameObject);
            if (_price != null) _price.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 8).SetLink(gameObject);
        }
    }
}
