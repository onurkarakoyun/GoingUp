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

        private bool _done;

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

        private void ApplyLabel()
        {
            if (label != null && weapon != null) label.text = Loc.Get($"weapon.{weapon.Id}.name", weapon.DisplayName);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_done || weapon == null || other.isTrigger) return;
            PlayerWeapon holder = other.attachedRigidbody != null
                ? other.attachedRigidbody.GetComponent<PlayerWeapon>()
                : other.GetComponent<PlayerWeapon>();
            if (holder == null || holder.Weapon == weapon) return;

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
