using UnityEngine;

namespace Elevator.Core.Puppets
{
    /// <summary>
    /// Cut-out rig of the elevator operator. Body motion lives in Animator clips (Idle, Talk,
    /// Wave, Pull); the face (blinks, mouth flaps) is swapped here so it works in every state.
    /// </summary>
    public sealed class OperatorPuppet : MonoBehaviour
    {
        private static readonly int WaveHash = Animator.StringToHash("Wave");
        private static readonly int PullHash = Animator.StringToHash("Pull");
        private static readonly int TalkingHash = Animator.StringToHash("Talking");

        [SerializeField] private Animator animator;
        [Tooltip("Sprite-sheet version: clips Idle / Wave / Pull / Talk. When set it drives the operator instead of the rig.")]
        [SerializeField] private Elevator.Core.Animation.SpriteSheetAnimator sheet;
        [SerializeField] private SpriteRenderer head;
        [SerializeField] private Sprite headOpen;
        [SerializeField] private Sprite headBlink;
        [SerializeField] private Sprite headTalk;

        [Header("Face")]
        [SerializeField] private Vector2 blinkInterval = new Vector2(2.2f, 5f);
        [SerializeField, Min(0.02f)] private float blinkSeconds = 0.12f;
        [SerializeField, Min(0.02f)] private float mouthFlapSeconds = 0.11f;

        private float _nextBlink;
        private float _blinkEnds;
        private float _talkUntil;
        private float _nextFlap;
        private bool _mouthOpen;

        public bool IsTalking => Time.time < _talkUntil;

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            _nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
        }

        public void Wave()
        {
            if (sheet != null) { sheet.Play("Wave"); return; }
            if (animator != null) animator.SetTrigger(WaveHash);
        }

        public void PullLever()
        {
            if (sheet != null) { sheet.Play("Pull"); return; }
            if (animator != null) animator.SetTrigger(PullHash);
        }

        /// <summary>Seconds of the lever pull (the menu waits for the hand to reach the lever).</summary>
        public float PullSeconds => sheet != null ? sheet.Duration("Pull") : 0.6f;

        /// <summary>Talk (gestures + mouth) for the given time; call again to extend.</summary>
        public void TalkFor(float seconds) => _talkUntil = Mathf.Max(_talkUntil, Time.time + seconds);

        public void StopTalking() => _talkUntil = 0f;

        private void Update()
        {
            bool talking = IsTalking;
            if (sheet != null)
            {
                if (talking && sheet.Current == "Idle") sheet.Play("Talk");
                else if (!talking && sheet.Current == "Talk") sheet.Play("Idle");
            }
            if (animator != null) animator.SetBool(TalkingHash, talking);
            if (head == null) return;

            if (Time.time >= _nextBlink)
            {
                _blinkEnds = Time.time + blinkSeconds;
                _nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
            }
            if (talking && Time.time >= _nextFlap)
            {
                _mouthOpen = !_mouthOpen && Random.value < 0.8f;
                _nextFlap = Time.time + mouthFlapSeconds * Random.Range(0.7f, 1.4f);
            }
            if (!talking) _mouthOpen = false;

            Sprite face = Time.time < _blinkEnds && headBlink != null ? headBlink
                        : _mouthOpen && headTalk != null ? headTalk
                        : headOpen;
            if (face != null && head.sprite != face) head.sprite = face;
        }
    }
}
