using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.Core.Save;
using Elevator.Items;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Elevator.Rooms
{
    /// <summary>
    /// Scrap vending machine. Dark while its room is fighting; when the room is cleared it powers up
    /// and drops its stock (a repair kit + two random items) in a row on the floor, Hades-shop style.
    /// Walk up to one and press E to buy it with banked scrap. One purchase per machine: the rest
    /// sink back when something is bought.
    /// </summary>
    public sealed class VendingMachine : MonoBehaviour
    {
        [Header("Stock")]
        [SerializeField] private ItemDatabaseSO pool;
        [SerializeField] private RunStateSO runState;
        [SerializeField] private Sprite healIcon;
        [SerializeField, Min(1f)] private float healAmount = 40f;
        [SerializeField, Min(0)] private int healPrice = 20;
        [SerializeField, Min(0)] private int itemPrice = 45;

        [Header("Parts")]
        [SerializeField] private VendingSlot[] slots = new VendingSlot[3];
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Light2D lamp;
        [SerializeField] private TMP_Text info;
        [SerializeField, Min(0.1f)] private float iconSize = 0.34f;

        [Header("Floor offers")]
        [Tooltip("Where the products land, relative to the machine's base.")]
        [SerializeField] private Vector2[] offerSpots = { new Vector2(-1.5f, -1.5f), new Vector2(0f, -1.75f), new Vector2(1.5f, -1.5f) };
        [SerializeField, Min(0.1f)] private float offerIconSize = 0.7f;
        [SerializeField] private Sprite shadowSprite;
        [SerializeField] private Sprite glowSprite;
        [SerializeField] private Sprite scrapIcon;
        [SerializeField] private TMP_FontAsset priceFont;

        [Header("Audio")]
        [SerializeField] private SoundCue buySound;
        [SerializeField] private SoundCue denySound;
        [SerializeField] private SoundCue dropSound;

        private struct Offer
        {
            public ItemData Item; // null = repair kit
            public int Price;
        }

        private readonly Offer[] _offers = new Offer[3];
        private readonly List<ShopOffer> _floor = new List<ShopOffer>();
        private RoomController _room;
        private bool _sold;
        private bool _dispensed;

        internal bool CanBuy => !_sold && _dispensed;

        private void Awake()
        {
            _room = GetComponentInParent<RoomController>();
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += RefreshInfo;
            if (_room != null) _room.Cleared += OnRoomCleared;
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= RefreshInfo;
            if (_room != null) _room.Cleared -= OnRoomCleared;
        }

        private void Start()
        {
            Stock();
            if (lamp != null) lamp.intensity = 0f;
            if (_room == null || _room.State == RoomState.Cleared) Dispense(instant: true);
            RefreshInfo();
        }

        // ------------------------------------------------------------------ stock

        private void Stock()
        {
            List<ItemData> items = PickItems(2);
            _offers[0] = new Offer { Item = null, Price = healPrice };
            for (int i = 1; i < _offers.Length; i++)
                _offers[i] = i - 1 < items.Count ? new Offer { Item = items[i - 1], Price = itemPrice } : new Offer { Item = null, Price = healPrice };

            for (int i = 0; i < slots.Length && i < _offers.Length; i++)
                if (slots[i] != null) slots[i].SetIcon(IconOf(_offers[i]), iconSize);
        }

        private Sprite IconOf(Offer o) => o.Item != null ? o.Item.Icon : healIcon;

        private List<ItemData> PickItems(int count)
        {
            var owned = new HashSet<string>();
            if (runState != null && runState.HasActiveRun) owned.UnionWith(runState.Data.PassiveItemIds);
            var fresh = new List<ItemData>();
            if (pool != null)
                foreach (ItemData item in pool.Items)
                    if (item != null && !owned.Contains(item.Id)) fresh.Add(item);
            for (int i = fresh.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (fresh[i], fresh[j]) = (fresh[j], fresh[i]);
            }
            if (fresh.Count > count) fresh.RemoveRange(count, fresh.Count - count);
            return fresh;
        }

        // ------------------------------------------------------------------ dispensing

        private void OnRoomCleared(RoomController _) => Dispense(instant: false);

        private void Dispense(bool instant)
        {
            if (_dispensed) return;
            _dispensed = true;
            if (lamp != null)
            {
                lamp.intensity = 0.9f;
                if (!instant) DOTween.To(() => lamp.intensity, v => lamp.intensity = v, 2.2f, 0.12f).SetLoops(2, LoopType.Yoyo).SetLink(gameObject);
            }
            if (!instant && body != null) body.transform.DOPunchScale(new Vector3(0.05f, -0.06f, 0f), 0.35f, 8).SetLink(gameObject);

            for (int i = 0; i < _offers.Length && i < offerSpots.Length; i++)
            {
                if (i < slots.Length && slots[i] != null) slots[i].Empty();
                Vector3 from = i < slots.Length && slots[i] != null ? slots[i].transform.position : transform.position + Vector3.up;
                Vector3 to = transform.position + (Vector3)offerSpots[i];
                ShopOffer offer = CreateOffer(i, to);
                offer.DropFrom(from, instant ? 0f : 0.15f + i * 0.12f);
                _floor.Add(offer);
            }
            if (!instant) dropSound.Play();
            RefreshInfo();
        }

        private ShopOffer CreateOffer(int index, Vector3 position)
        {
            var go = new GameObject($"Offer_{index}");
            go.transform.SetParent(transform, true);
            go.transform.position = position;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;
            var offer = go.AddComponent<ShopOffer>();
            Offer o = _offers[index];
            offer.Build(this, index, IconOf(o), offerIconSize, o.Price, shadowSprite, glowSprite, scrapIcon, priceFont);
            return offer;
        }

        // ------------------------------------------------------------------ buying

        internal string TitleOf(int i)
        {
            Offer o = _offers[i];
            return o.Item != null ? Loc.Get($"item.{o.Item.Id}.name", o.Item.ItemName) : Loc.Get("ui.vending.heal", "Repair Kit");
        }

        internal string BodyOf(int i)
        {
            Offer o = _offers[i];
            return o.Item != null ? Loc.Get($"item.{o.Item.Id}.desc", o.Item.Description)
                                  : string.Format(Loc.Get("ui.vending.heal.desc", "Restores {0} health."), Mathf.RoundToInt(healAmount));
        }

        internal int PriceOf(int i) => _offers[i].Price;

        internal void Buy(int index, ShopOffer offer)
        {
            if (!CanBuy || index < 0 || index >= _offers.Length) return;
            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo == null) return;
            Offer o = _offers[index];
            if (MetaProgress.Scrap < o.Price)
            {
                Deny(offer);
                return;
            }
            if (o.Item == null)
            {
                if (!playerGo.TryGetComponent(out IHealable healable)) return;
                MetaProgress.TrySpend(o.Price);
                healable.Heal(healAmount);
            }
            else
            {
                if (!playerGo.TryGetComponent(out IItemCollector collector) || !collector.TryCollect(o.Item)) return;
                MetaProgress.TrySpend(o.Price);
            }

            _sold = true;
            buySound.Play();
            foreach (ShopOffer f in _floor)
            {
                if (f == null) continue;
                if (f == offer) f.Bought(playerGo.transform);
                else f.Withdraw();
            }
            if (lamp != null) lamp.intensity = 0f;
            if (body != null) body.color = new Color(0.65f, 0.65f, 0.65f);
            RefreshInfo();
        }

        private void Deny(ShopOffer offer)
        {
            denySound.Play();
            if (offer != null) offer.Shake();
        }

        private void RefreshInfo()
        {
            if (info == null) return;
            string text = _sold ? $"<color=#8C7F70>{Loc.Get("ui.vending.sold", "SOLD OUT")}</color>"
                        : !_dispensed ? $"<color=#8C7F70>{Loc.Get("ui.vending.locked", "Clear the room to use")}</color>"
                        : $"<color=#D9B36A>{Loc.Get("ui.vending.title", "VENDING MACHINE")}</color>  <size=75%>{Loc.Get("ui.vending.hint", "Pick one")}</size>";
            info.text = $"<mark=#0B0806C8>{text}</mark>";
        }
    }
}
