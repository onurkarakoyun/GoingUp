using System;
using DG.Tweening;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Weapon on a plinth. Touch to equip it (replaces the current weapon).</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class WeaponPedestal : MonoBehaviour, IChoiceOption
    {
        [SerializeField] private WeaponDataSO weapon;
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0.1f)] private float iconWorldSize = 1.1f;
        [SerializeField] private Elevator.Core.Audio.SoundCue equipSound;
        [Tooltip("Within this distance the label compares the weapon with the one in hand.")]
        [SerializeField, Min(0f)] private float compareRadius = 3.2f;
        [Tooltip("Weapon rack (practice range): stays after use and can be taken again any time.")]
        [SerializeField] private bool reusable;

        private bool _done;
        private PlayerWeapon _near;
        private float _nextScan;
        private static readonly Collider2D[] Scan = new Collider2D[8];

        public WeaponDataSO Weapon => weapon;
        public event Action<IChoiceOption> Chosen;

        public void SetWeapon(WeaponDataSO w)
        {
            weapon = w;
            Apply();
        }

        private void Start()
        {
            Apply();
            if (icon != null)
            {
                icon.transform.DOLocalMoveY(icon.transform.localPosition.y + 0.12f, 0.9f)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            }
            Loc.LanguageChanged += ApplyLabel;
        }

        private void OnDestroy() => Loc.LanguageChanged -= ApplyLabel;

        private void Apply()
        {
            if (weapon == null) return;
            if (icon != null)
            {
                icon.sprite = weapon.Icon != null ? weapon.Icon : weapon.HeldSprite;
                if (icon.sprite != null)
                {
                    float size = Mathf.Max(icon.sprite.bounds.size.x, icon.sprite.bounds.size.y);
                    if (size > 0f) icon.transform.localScale = Vector3.one * (iconWorldSize / size);
                }
                icon.transform.localRotation = Quaternion.Euler(0f, 0f, weapon.Kind == WeaponKind.Ranged ? 0f : 45f);
            }
            ApplyLabel();
        }

        private void Update()
        {
            if (_done || weapon == null || Time.time < _nextScan) return;
            _nextScan = Time.time + 0.15f;
            PlayerWeapon found = null;
            int n = Physics2D.OverlapCircleNonAlloc(transform.position, compareRadius, Scan);
            for (int i = 0; i < n && found == null; i++)
            {
                Collider2D c = Scan[i];
                if (c == null || c.isTrigger) continue;
                found = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<PlayerWeapon>() : c.GetComponent<PlayerWeapon>();
            }
            if (found == _near) return;
            _near = found;
            ApplyLabel();
        }

        private void ApplyLabel()
        {
            if (label == null || weapon == null) return;
            string name = Loc.Get($"weapon.{weapon.Id}.name", weapon.DisplayName);
            WeaponDataSO current = _near != null ? _near.Weapon : null;
            if (current == null || current == weapon)
            {
                label.text = name;
                return;
            }
            label.text = $"<b>{name}</b>\n<size=70%>"
                       + Compare(Loc.Get("ui.weapon.dps", "DPS"), weapon.DamagePerSecond, current.DamagePerSecond) + "\n"
                       + Compare(Loc.Get("ui.weapon.speed", "Speed"), weapon.AttackSpeed, current.AttackSpeed) + "\n"
                       + Compare(Loc.Get("ui.weapon.reach", "Reach"), weapon.Reach, current.Reach) + "</size>";
        }

        private static string Compare(string title, float value, float current)
        {
            float delta = value - current;
            string sign = delta > 0.05f ? "<color=#7CFF8A>+" : delta < -0.05f ? "<color=#FF6B5B>-" : "<color=#BBBBBB>=";
            return $"{title} {value:0.#} {sign}{Mathf.Abs(delta):0.#}</color>";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_done || weapon == null || other.isTrigger) return;
            PlayerWeapon holder = other.attachedRigidbody != null
                ? other.attachedRigidbody.GetComponent<PlayerWeapon>()
                : other.GetComponent<PlayerWeapon>();
            if (holder == null || holder.Weapon == weapon) return;

            if (reusable)
            {
                holder.Equip(weapon);
                equipSound.Play();
                if (icon != null)
                {
                    DOTween.Kill(this, complete: true); // only the punch, not the hover bob
                    icon.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 6, 0.5f).SetId(this).SetLink(gameObject);
                }
                _near = null; // refresh the comparison against the new weapon
                ApplyLabel();
                return;
            }

            _done = true;
            holder.Equip(weapon);
            equipSound.Play();
            Chosen?.Invoke(this);
            Vanish();
        }

        public void Withdraw()
        {
            if (_done) return;
            _done = true;
            Vanish();
        }

        private void Vanish()
        {
            GetComponent<Collider2D>().enabled = false;
            if (icon != null)
            {
                icon.transform.DOKill();
                icon.transform.DOScale(0f, 0.3f).SetEase(Ease.InBack).SetLink(gameObject);
            }
            if (label != null) label.gameObject.SetActive(false);
        }
    }
}
