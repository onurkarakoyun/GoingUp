using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Picks the 4-direction body sprite (down / up / side, side flipped for left) from the
    /// sword's facing, and adds a small walk bob.
    /// </summary>
    public sealed class PlayerVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite down;
        [SerializeField] private Sprite up;
        [SerializeField] private Sprite side;
        [SerializeField] private PlayerWeapon sword;
        [SerializeField] private PlayerMotor2D motor;

        [Header("Walk Cycle (optional frames; idle uses the single sprites above)")]
        [SerializeField] private Sprite[] walkDown = new Sprite[0];
        [SerializeField] private Sprite[] walkUp = new Sprite[0];
        [SerializeField] private Sprite[] walkSide = new Sprite[0];
        [SerializeField, Min(1f)] private float walkFps = 9f;

        [Header("Idle (breathing frames; empty = the single sprites above)")]
        [SerializeField] private Sprite[] idleDown = new Sprite[0];
        [SerializeField] private Sprite[] idleUp = new Sprite[0];
        [SerializeField] private Sprite[] idleSide = new Sprite[0];
        [SerializeField, Min(0.5f)] private float idleFps = 3.5f;

        [Header("Attack (body frames; side/up alternate A and B through the combo)")]
        [SerializeField] private Sprite[] attackDown = new Sprite[0];
        [SerializeField] private Sprite[] attackSideA = new Sprite[0];
        [SerializeField] private Sprite[] attackSideB = new Sprite[0];
        [SerializeField] private Sprite[] attackUpA = new Sprite[0];
        [SerializeField] private Sprite[] attackUpB = new Sprite[0];
        [SerializeField, Min(0.05f)] private float attackMinSeconds = 0.3f;

        [Header("Hand sockets (weapon grip sits in the hand)")]
        [Tooltip("Rotating weapon pivot and its holder (the holder's rest offset is the reach from the pivot).")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform weaponHolder;
        [Tooltip("Hand positions relative to the body sprite's pivot, per facing. Left/right = screen side.")]
        [SerializeField] private Vector2 handDownLeft = new Vector2(-0.211f, 0.16f);
        [SerializeField] private Vector2 handDownRight = new Vector2(0.21f, 0.16f);
        [SerializeField] private Vector2 handUpLeft = new Vector2(-0.2f, 0.17f);
        [SerializeField] private Vector2 handUpRight = new Vector2(0.2f, 0.17f);
        [Tooltip("Front hand when facing right (mirrored for left).")]
        [SerializeField] private Vector2 handSide = new Vector2(0.127f, 0.238f);
        [SerializeField, Range(0f, 1f)] private float socketBlend = 0.85f;

        [Header("Walk Bob")]
        [SerializeField, Min(0f)] private float bobHeight = 0.04f;
        [SerializeField, Min(0f)] private float bobSpeed = 14f;

        private Vector3 _rest;
        private float _phase;
        private float _walkTime;
        private float _idleTime;
        private Vector3 _holderRest;
        private Vector3 _pivotRest;
        private Sprite[] _atk;
        private float _atkStart, _atkLength;
        private bool _atkFlip;

        private void Awake()
        {
            if (body != null) _rest = body.transform.localPosition;
            if (weaponHolder != null) _holderRest = weaponHolder.localPosition;
            if (weaponPivot != null) _pivotRest = weaponPivot.localPosition;
        }

        private void OnEnable()
        {
            if (sword != null) sword.StrikeStarted += OnStrike;
        }

        private void OnDisable()
        {
            if (sword != null) sword.StrikeStarted -= OnStrike;
        }

        private void OnStrike(int step, int total)
        {
            Vector2 f = sword.Facing;
            bool b = step % 2 == 0;
            Sprite[] clip;
            _atkFlip = false;
            bool sideways = Mathf.Abs(f.x) > Mathf.Abs(f.y) * 1.1f;
            var w = sword.Weapon;
            // A weapon drawn with its own attack (Guardian's Blade) plays that; the rest use the shared body frames.
            Sprite[] own = w == null ? null : sideways ? w.AttackSide : f.y > 0f ? w.AttackUp : w.AttackDown;
            if (own != null && own.Length > 0)
            {
                clip = own;
                if (sideways) _atkFlip = w.AttackSideFacesLeft ? f.x > 0f : f.x < 0f;
            }
            else if (sideways) { clip = b && attackSideB.Length > 0 ? attackSideB : attackSideA; _atkFlip = f.x < 0f; }
            else if (f.y > 0f) clip = b && attackUpB.Length > 0 ? attackUpB : attackUpA;
            else clip = attackDown;
            if (clip == null || clip.Length == 0) return;
            _atk = clip;
            _atkStart = Time.time;
            _atkLength = Mathf.Max(attackMinSeconds, sword.LastStrikeSeconds);
        }

        // Plays the current attack clip once over the strike's length; false when none is playing.
        private bool PlayAttack()
        {
            if (_atk == null || _atk.Length == 0) return false;
            float t = (Time.time - _atkStart) / _atkLength;
            if (t >= 1f) { _atk = null; return false; }
            body.sprite = _atk[Mathf.Clamp((int)(t * _atk.Length), 0, _atk.Length - 1)];
            body.flipX = _atkFlip;
            body.transform.localPosition = _rest;
            return true;
        }

        private void LateUpdate()
        {
            if (body == null) return;
            Vector2 f = sword != null ? sword.Facing : Vector2.down;
            float speed = motor != null ? motor.Velocity.magnitude : 0f;
            bool walking = speed > 0.3f;
            _walkTime = walking ? _walkTime + Time.deltaTime : 0f;
            _idleTime = walking ? 0f : _idleTime + Time.deltaTime;

            if (PlayAttack()) return;

            Vector2 hand;
            if (Mathf.Abs(f.x) > Mathf.Abs(f.y) * 1.1f)
            {
                body.sprite = Pick(side, walkSide, idleSide, walking);
                body.flipX = f.x < 0f;
                hand = new Vector2(f.x < 0f ? -handSide.x : handSide.x, handSide.y);
            }
            else if (f.y > 0f)
            {
                body.sprite = Pick(up, walkUp, idleUp, walking);
                body.flipX = false;
                hand = f.x < 0f ? handUpLeft : handUpRight;
            }
            else
            {
                body.sprite = Pick(down, walkDown, idleDown, walking);
                body.flipX = false;
                hand = f.x < 0f ? handDownLeft : handDownRight;
            }

            if (speed > 0.3f) _phase += Time.deltaTime * bobSpeed;
            else _phase = Mathf.MoveTowards(_phase, Mathf.Round(_phase / Mathf.PI) * Mathf.PI, Time.deltaTime * bobSpeed);
            body.transform.localPosition = _rest + Vector3.up * Mathf.Abs(Mathf.Sin(_phase)) * bobHeight;
            PlaceGrip(hand);
        }

        /// <summary>
        /// Moves the rotating pivot so the weapon's grip (the holder at rest) lands on the hand of the
        /// current pose, instead of orbiting the body centre. Thrusts still push the holder outward.
        /// </summary>
        private void PlaceGrip(Vector2 hand)
        {
            if (weaponPivot == null || weaponHolder == null) return;
            Vector3 bodyLocal = body.transform.localPosition;
            Vector3 scale = body.transform.localScale;
            var handLocal = new Vector3(bodyLocal.x + hand.x * scale.x, bodyLocal.y + hand.y * scale.y, _pivotRest.z);
            Vector3 reach = weaponPivot.localRotation * Vector3.Scale(_holderRest, weaponPivot.localScale);
            Vector3 target = handLocal - reach;
            weaponPivot.localPosition = Vector3.Lerp(_pivotRest, target, socketBlend);
        }

        private Sprite Pick(Sprite still, Sprite[] walkFrames, Sprite[] idleFrames, bool walking)
        {
            if (walking && walkFrames != null && walkFrames.Length > 0)
                return walkFrames[(int)(_walkTime * walkFps) % walkFrames.Length];
            if (!walking && idleFrames != null && idleFrames.Length > 0)
                return idleFrames[(int)(_idleTime * idleFps) % idleFrames.Length];
            return still;
        }
    }
}
