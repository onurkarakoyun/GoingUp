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
    /// Scrap vending machine: one heal + two random items behind the glass. Buy ONE of them with
    /// banked scrap (MetaProgress), then the machine goes dark. Usable once its room is cleared.
    /// Hover a compartment for name/price, click it to buy (must stand close).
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
        [SerializeField, Min(0.5f)] private float useRadius = 3.2f;
        [SerializeField, Min(0.1f)] private float iconSize = 0.34f;

        [Header("Audio")]
        [SerializeField] private SoundCue buySound;
        [SerializeField] private SoundCue denySound;
        [SerializeField] private SoundCue hoverSound;

        private struct Offer
        {
            public ItemData Item; // null = heal
            public int Price;
        }

        private readonly Offer[] _offers = new Offer[3];
        private RoomController _room;
        private Transform _player;
        private bool _sold;
        private int _hovered = -1;
        private float _hintUntil;
        private string _hint;

        private bool Powered => !_sold && (_room == null || _room.State == RoomState.Cleared);

        private void Awake()
        {
            _room = GetComponentInParent<RoomController>();
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) slots[i].Bind(this, i);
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
            ApplyPower();
            RefreshInfo();
        }

        private void Update()
        {
            if (_hint != null && Time.time > _hintUntil)
            {
                _hint = null;
                RefreshInfo();
            }
        }

        // ------------------------------------------------------------------ stock

        private void Stock()
        {
            List<ItemData> items = PickItems(2);
            _offers[0] = new Offer { Item = null, Price = healPrice };
            for (int i = 1; i < _offers.Length; i++)
                _offers[i] = new Offer { Item = i - 1 < items.Count ? items[i - 1] : null, Price = i - 1 < items.Count ? itemPrice : healPrice };

            for (int i = 0; i < slots.Length && i < _offers.Length; i++)
            {
                if (slots[i] == null) continue;
                Sprite s = _offers[i].Item != null ? _offers[i].Item.Icon : healIcon;
                slots[i].SetIcon(s, iconSize);
                slots[i].SetPrice(_offers[i].Price.ToString());
            }
        }

        private List<ItemData> PickItems(int count)
        {
            var owned = new HashSet<string>();
            if (runState != null && runState.HasActiveRun) owned.UnionWith(runState.Data.PassiveItemIds);
            var fresh = new List<ItemData>();
            if (pool != null)
            {
                foreach (ItemData item in pool.Items)
                    if (item != null && !owned.Contains(item.Id)) fresh.Add(item);
            }
            for (int i = fresh.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (fresh[i], fresh[j]) = (fresh[j], fresh[i]);
            }
            if (fresh.Count > count) fresh.RemoveRange(count, fresh.Count - count);
            return fresh;
        }

        // ------------------------------------------------------------------ slots

        internal bool SlotInteractable => Powered;

        internal void OnSlotHover(int index, bool on)
        {
            if (on)
            {
                _hovered = index;
                hoverSound.Play();
            }
            else if (_hovered == index)
            {
                _hovered = -1;
            }
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) slots[i].SetHighlight(i == _hovered && Powered);
            RefreshInfo();
        }

        internal void OnSlotClicked(int index)
        {
            if (!Powered || index < 0 || index >= _offers.Length) return;
            Transform player = FindPlayer();
            if (player == null || Vector2.Distance(player.position, transform.position) > useRadius)
            {
                Deny(Loc.Get("ui.vending.closer", "Step closer"));
                return;
            }
            Offer o = _offers[index];
            if (o.Item == null)
            {
                if (!player.TryGetComponent(out IHealable healable)) return;
                if (!MetaProgress.TrySpend(o.Price))
                {
                    Deny(Loc.Get("ui.vending.poor", "Not enough scrap"));
                    return;
                }
                healable.Heal(healAmount);
            }
            else
            {
                if (!player.TryGetComponent(out IItemCollector collector))
                {
                    Deny(Loc.Get("ui.vending.closer", "Step closer"));
                    return;
                }
                if (MetaProgress.Scrap < o.Price)
                {
                    Deny(Loc.Get("ui.vending.poor", "Not enough scrap"));
                    return;
                }
                if (!collector.TryCollect(o.Item)) return;
                MetaProgress.TrySpend(o.Price);
            }

            _sold = true;
            buySound.Play();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                if (i == index) slots[i].Dispense();
                else slots[i].Withdraw();
            }
            if (body != null) body.transform.DOPunchScale(new Vector3(0.04f, -0.05f, 0f), 0.3f, 8).SetLink(gameObject);
            ApplyPower();
            RefreshInfo();
        }

        private void Deny(string message)
        {
            denySound.Play();
            if (body != null) body.transform.DOShakePosition(0.25f, new Vector3(0.06f, 0f, 0f), 30).SetLink(gameObject);
            _hint = message;
            _hintUntil = Time.time + 1.6f;
            RefreshInfo();
        }

        private Transform FindPlayer()
        {
            if (_player == null)
            {
                GameObject go = GameObject.FindWithTag("Player");
                _player = go != null ? go.transform : null;
            }
            return _player;
        }

        // ------------------------------------------------------------------ visuals

        private void OnRoomCleared(RoomController _)
        {
            ApplyPower();
            RefreshInfo();
            if (lamp != null) DOTween.To(() => lamp.intensity, v => lamp.intensity = v, 2.2f, 0.12f).SetLoops(2, LoopType.Yoyo).SetLink(gameObject);
        }

        private void ApplyPower()
        {
            bool on = Powered;
            if (lamp != null) lamp.intensity = on ? 0.9f : 0f;
            if (body != null) body.color = on || !_sold ? Color.white : new Color(0.6f, 0.6f, 0.6f);
        }

        private void Show(string text) => info.text = $"<mark=#0B0806C8>{text}</mark>";

        private void RefreshInfo()
        {
            if (info == null) return;
            if (_hint != null)
            {
                Show($"<color=#E63946>{_hint}</color>");
                return;
            }
            if (_sold)
            {
                Show($"<color=#8C7F70>{Loc.Get("ui.vending.sold", "SOLD OUT")}</color>");
                return;
            }
            if (!Powered)
            {
                Show($"<color=#8C7F70>{Loc.Get("ui.vending.locked", "Clear the room to use")}</color>");
                return;
            }
            if (_hovered < 0 || _hovered >= _offers.Length)
            {
                Show($"<color=#D9B36A>{Loc.Get("ui.vending.title", "VENDING MACHINE")}</color>\n<size=70%>{Loc.Get("ui.vending.hint", "Pick one")}</size>");
                return;
            }
            Offer o = _offers[_hovered];
            string name = o.Item != null ? Loc.Get($"item.{o.Item.Id}.name", o.Item.ItemName) : Loc.Get("ui.vending.heal", "Repair Kit");
            string desc = o.Item != null ? Loc.Get($"item.{o.Item.Id}.desc", o.Item.Description)
                                         : string.Format(Loc.Get("ui.vending.heal.desc", "Restores {0} health."), Mathf.RoundToInt(healAmount));
            string priceColor = MetaProgress.Scrap >= o.Price ? "#7CD67C" : "#E63946";
            Show($"<color=#D9B36A>{name}</color>  <color={priceColor}>{o.Price} {Loc.Get("ui.vending.scrap", "scrap")}</color>\n<size=70%>{desc}</size>");
        }
    }
}
