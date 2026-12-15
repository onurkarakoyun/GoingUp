using DG.Tweening;
using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Bedroom: get every lamp burning at the same time while the pillows hop after you.
    /// Each lamp only stays on for a few seconds. A pillow catching you hurts, puts every lamp
    /// out and sends the pillows back to bed for a moment. On entry the lamps flash in turn so
    /// the goal reads without text.
    /// </summary>
    public sealed class BedroomPuzzle : RoomPuzzle
    {
        [SerializeField] private BedroomLamp[] lamps = new BedroomLamp[0];
        [SerializeField] private PillowChaser[] pillows = new PillowChaser[0];
        [Tooltip("Walkable floor (world). Pillows stay inside it.")]
        [SerializeField] private Rect floor;
        [SerializeField, Min(1f)] private float litSeconds = 4.5f;
        [Tooltip("Pillows get this much faster for every lamp that is burning.")]
        [SerializeField, Min(0f)] private float ragePerLamp = 0.2f;
        [SerializeField] private float pillowSpacing = 1.4f;

        [Header("Audio")]
        [SerializeField] private SoundCue lampOnSound;
        [SerializeField] private SoundCue lampOutSound;
        [SerializeField] private SoundCue failSound;
        [SerializeField] private SoundCue solvedSound;

        private bool _resetting;

        public float LitSeconds => litSeconds;

        /// <summary>Speed multiplier for the pillows: the more lamps burn, the angrier they get.</summary>
        public float Rage
        {
            get
            {
                int lit = 0;
                foreach (BedroomLamp l in lamps) if (l != null && l.IsLit) lit++;
                return 1f + ragePerLamp * lit;
            }
        }
        public Rect Floor => floor;
        public Transform PlayerTransform => Player;

        private void Awake()
        {
            foreach (BedroomLamp l in lamps) if (l != null) l.Init(this);
            foreach (PillowChaser p in pillows) if (p != null) p.Init(this);
        }

        // No rules card: the lamps make the goal readable on their own.
        protected override string GuideId => null;

        protected override void OnBegin()
        {
            // Hint: each lamp flashes in turn, twice, then the pillows get up.
            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.AppendInterval(0.35f);
            for (int round = 0; round < 2; round++)
            {
                foreach (BedroomLamp l in lamps)
                {
                    if (l == null) continue;
                    BedroomLamp lamp = l;
                    s.AppendCallback(() => { lamp.Blink(0.22f); lampOnSound.Play(); });
                    s.AppendInterval(0.3f);
                }
            }
            s.AppendCallback(() =>
            {
                for (int i = 0; i < pillows.Length; i++) if (pillows[i] != null) pillows[i].Wake(i * 0.25f);
            });
        }

        protected override void OnAbort()
        {
            foreach (PillowChaser p in pillows) if (p != null) p.Freeze();
        }

        public void OnLampLit(BedroomLamp lamp)
        {
            lampOnSound.Play();
            foreach (BedroomLamp l in lamps) if (l != null && !l.IsLit) return;

            solvedSound.Play();
            foreach (BedroomLamp l in lamps) if (l != null) l.StayOn();
            foreach (PillowChaser p in pillows) if (p != null) p.Sleep();
            MarkSolved();
        }

        public void OnLampOut(BedroomLamp lamp) => lampOutSound.Play();

        public void OnPillowTouched(PillowChaser pillow)
        {
            if (_resetting || !IsRunning) return;
            if (!HurtPlayer(pillow.transform.position, pillow.gameObject)) return; // i-frames: no reset either

            _resetting = true;
            failSound.Play();
            FreezePlayer(0.35f);
            foreach (BedroomLamp l in lamps) if (l != null) l.SwitchOff();
            foreach (PillowChaser p in pillows) if (p != null) p.Retreat(0.9f);
            DOVirtual.DelayedCall(1f, () => _resetting = false).SetLink(gameObject);
        }

        /// <summary>Push-apart so the three don't stack into one blob.</summary>
        public Vector2 Separation(PillowChaser self)
        {
            Vector2 push = Vector2.zero;
            foreach (PillowChaser p in pillows)
            {
                if (p == null || p == self) continue;
                Vector2 d = self.transform.position - p.transform.position;
                float dist = d.magnitude;
                if (dist > 0.001f && dist < pillowSpacing) push += d / dist * (1f - dist / pillowSpacing);
            }
            return push;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(floor.center, floor.size);
        }
    }
}
