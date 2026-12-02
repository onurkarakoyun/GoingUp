using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Input;
using Elevator.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>Bottom bar with the Space / Q / E slots. Reads the shared loadout state each frame.</summary>
    public sealed class SkillBarHUD : MonoBehaviour
    {
        [SerializeField] private SkillLoadoutStateSO loadout;
        [Tooltip("Index 0 = Space (Mobility), 1 = Q (Control), 2 = E (Utility).")]
        [SerializeField] private SkillSlotView[] slots = new SkillSlotView[SkillLoadoutStateSO.SlotCount];
        [SerializeField] private Color emptyIconColor = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color readyFrameColor = new Color(1f, 0.82f, 0.45f);
        [SerializeField] private Color coolingFrameColor = new Color(0.35f, 0.32f, 0.3f);
        [SerializeField] private SoundCue readySound;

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
            if (loadout == null) return;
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

                if (_wasCooling[i] && !cooling) Ready(i, view); // ready again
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
