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

        [Header("Hand sockets (weapon grip sits in the hand)")]
        [Tooltip("Rotating weapon pivot and its holder (the holder's rest offset is the reach from the pivot).")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform weaponHolder;
        [Tooltip("Hand positions relative to the body sprite's pivot, per facing. Left/right = screen side.")]
        [SerializeField] private Vector2 handDownLeft = new Vector2(-0.195f, 0.266f);
        [SerializeField] private Vector2 handDownRight = new Vector2(0.209f, 0.266f);
        [SerializeField] private Vector2 handUpLeft = new Vector2(-0.201f, 0.295f);
        [SerializeField] private Vector2 handUpRight = new Vector2(0.181f, 0.295f);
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

        private void Awake()
        {
            if (body != null) _rest = body.transform.localPosition;
            if (weaponHolder != null) _holderRest = weaponHolder.localPosition;
            if (weaponPivot != null) _pivotRest = weaponPivot.localPosition;
        }

        private void LateUpdate()
        {
            if (body == null) return;
            Vector2 f = sword != null ? sword.Facing : Vector2.down;
            float speed = motor != null ? motor.Velocity.magnitude : 0f;
            bool walking = speed > 0.3f;
            _walkTime = walking ? _walkTime + Time.deltaTime : 0f;
            _idleTime = walking ? 0f : _idleTime + Time.deltaTime;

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
