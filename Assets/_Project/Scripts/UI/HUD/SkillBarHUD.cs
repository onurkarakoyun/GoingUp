using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Input;
using Elevator.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>Row of active item slots (R / Q / E / X / C); only filled slots show. Reads the shared loadout state each frame.</summary>
    public sealed class SkillBarHUD : MonoBehaviour
    {
        [SerializeField] private SkillLoadoutStateSO loadout;
        [Tooltip("Index = SkillSlot: 0 R, 1 Q, 2 E, 3 X, 4 C.")]
        [SerializeField] private SkillSlotView[] slots = new SkillSlotView[SkillLoadoutStateSO.SlotCount];
        [SerializeField] private Color emptyIconColor = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color readyFrameColor = new Color(1f, 0.82f, 0.45f);
        [SerializeField] private Color coolingFrameColor = new Color(0.35f, 0.32f, 0.3f);
        [SerializeField] private SoundCue readySound;
        [Tooltip("Always-on dash slot next to the item keys.")]
        [SerializeField] private SkillSlotView dashSlot;
        [SerializeField] private Sprite dashIcon;

        [Tooltip("Icon tint while the skill cannot be used right now (e.g. Rewinderfly near enemies).")]
        [SerializeField] private Color unusableIconColor = new Color(0.35f, 0.35f, 0.4f, 0.55f);

        private Elevator.Player.PlayerDash _dash;
        private GameObject _player;
        private float _nextUsableCheck;
        private bool _dashWasCooling;
        private int _dashShownSeconds = int.MinValue;

        private readonly bool[] _wasCooling = new bool[SkillLoadoutStateSO.SlotCount];
        private readonly float[] _flashUntil = new float[SkillLoadoutStateSO.SlotCount];

        private void OnEnable()
        {
            if (loadout == null) return;
            loadout.SlotChanged += RefreshSlot;
            loadout.SkillCast += OnCast;
            Elevator.Core.Interaction.KeyHints.Changed += RefreshAll;
            RefreshAll();
        }

        private void RefreshAll()
        {
            for (int i = 0; i < slots.Length; i++) RefreshSlot(i);
            if (dashSlot != null)
            {
                dashSlot.KeyLabel.text = Elevator.Core.Interaction.KeyHints.Get("Dash", "SPACE");
                dashSlot.Icon.sprite = dashIcon;
                dashSlot.Icon.enabled = dashIcon != null;
                dashSlot.CooldownFill.fillAmount = 0f;
                if (dashSlot.SecondsLabel != null) dashSlot.SecondsLabel.text = string.Empty;
            }
        }

        // Dims slots whose skill would fail if cast now. Checked a few times a second (physics query).
        private void UpdateUsable()
        {
            if (Time.unscaledTime < _nextUsableCheck) return;
            _nextUsableCheck = Time.unscaledTime + 0.2f;
            if (_player == null) _player = GameObject.FindWithTag("Player");
            for (int i = 0; i < slots.Length; i++)
            {
                SkillSlotView view = slots[i];
                SkillData skill = loadout.GetSkill(i);
                if (view == null || skill == null) continue;
                view.Icon.color = skill.CanUse(_player) ? Color.white : unusableIconColor;
            }
        }

        private void UpdateDash()
        {
            if (dashSlot == null) return;
            if (_dash == null) _dash = FindFirstObjectByType<Elevator.Player.PlayerDash>();
            if (_dash == null) return;
            float fill = 1f - _dash.Readiness;
            bool cooling = fill > 0.001f;
            dashSlot.CooldownFill.fillAmount = cooling ? fill : 0f;
            if (dashSlot.SecondsLabel != null)
            {
                // Dash recharges in about a second: one decimal reads better than a whole number.
                int tenths = cooling ? Mathf.CeilToInt(_dash.Remaining * 10f) : -1;
                if (tenths != _dashShownSeconds)
                {
                    _dashShownSeconds = tenths;
                    dashSlot.SecondsLabel.text = tenths > 0 ? (tenths / 10f).ToString("0.0") : string.Empty;
                }
            }
            if (dashSlot.Frame != null) dashSlot.Frame.color = cooling ? coolingFrameColor : readyFrameColor;
            if (_dashWasCooling && !cooling) Punch(dashSlot.transform, 0.18f);
            _dashWasCooling = cooling;
        }

        private void OnDisable()
        {
            if (loadout == null) return;
            loadout.SlotChanged -= RefreshSlot;
            loadout.SkillCast -= OnCast;
            Elevator.Core.Interaction.KeyHints.Changed -= RefreshAll;
        }

        private void RefreshSlot(int i)
        {
            SkillSlotView view = slots[i];
            if (view == null) return;
            SkillData skill = loadout.GetSkill(i);
            // Empty slots hide (a used-up single-use item disappears with its slot).
            view.gameObject.SetActive(skill != null);

            view.KeyLabel.text = SkillData.KeyLabel((SkillSlot)i);
            view.Icon.sprite = skill != null ? skill.Icon : null;
            view.Icon.color = skill != null ? Color.white : emptyIconColor;
            view.Icon.enabled = view.Icon.sprite != null; // a sprite-less Image draws a plain square
            view.CooldownFill.fillAmount = 0f;
            if (view.SecondsLabel != null) view.SecondsLabel.text = string.Empty;
        }

        private int[] _shownSeconds = new int[0];
        private static readonly string[] Numbers = BuildNumbers();

        private static string[] BuildNumbers()
        {
            var n = new string[100];
            for (int i = 0; i < n.Length; i++) n[i] = i.ToString();
            return n;
        }

        private static string SecondsText(int s) => s < Numbers.Length ? Numbers[s] : s.ToString();

        private void Update()
        {
            UpdateDash();
            if (loadout == null) return;
            UpdateUsable();
            if (_shownSeconds.Length != slots.Length)
            {
                _shownSeconds = new int[slots.Length];
                for (int i = 0; i < _shownSeconds.Length; i++) _shownSeconds[i] = int.MinValue;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                SkillSlotView view = slots[i];
                if (view == null) continue;

                float fill = loadout.GetCooldown01(i);
                bool cooling = fill > 0f;
                view.CooldownFill.fillAmount = fill;
                if (view.SecondsLabel != null)
                {
                    // Text only changes when the whole second does.
                    int seconds = cooling ? Mathf.CeilToInt(loadout.GetRemaining(i)) : -1;
                    if (seconds != _shownSeconds[i])
                    {
                        _shownSeconds[i] = seconds;
                        view.SecondsLabel.text = seconds >= 0 ? SecondsText(seconds) : string.Empty;
                    }
                }
                bool flashing = _flashUntil[i] > Time.unscaledTime;
                if (view.Frame != null && !flashing) view.Frame.color = cooling || loadout.GetSkill(i) == null ? coolingFrameColor : readyFrameColor;

                if (_wasCooling[i] && !cooling && loadout.GetSkill(i) != null) Ready(i, view); // ready again
                _wasCooling[i] = cooling;
            }
        }

        // Ready: white flash on the frame fading to gold, a bigger pop and a click.
        private void Ready(int i, SkillSlotView view)
        {
            Punch(view.transform, 0.22f);
            readySound.Play();
            if (view.Frame == null) return;
            _flashUntil[i] = Time.unscaledTime + 0.35f;
            Image frame = view.Frame;
            frame.color = Color.white;
            DOTween.To(() => frame.color, c => frame.color = c, readyFrameColor, 0.35f).SetLink(frame.gameObject);
        }

        private void OnCast(int i)
        {
            if (slots[i] != null) Punch(slots[i].transform, -0.12f);
        }

        private static void Punch(Transform t, float amount)
        {
            t.DOComplete();
            t.DOPunchScale(Vector3.one * amount, 0.25f, 6, 0.6f).SetLink(t.gameObject);
        }
    }
}
