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

        [Header("Walk Bob")]
        [SerializeField, Min(0f)] private float bobHeight = 0.04f;
        [SerializeField, Min(0f)] private float bobSpeed = 14f;

        private Vector3 _rest;
        private float _phase;

        private void Awake()
        {
            if (body != null) _rest = body.transform.localPosition;
        }

        private void LateUpdate()
        {
            if (body == null) return;
            Vector2 f = sword != null ? sword.Facing : Vector2.down;

            if (Mathf.Abs(f.x) > Mathf.Abs(f.y) * 1.1f)
            {
                body.sprite = side;
                body.flipX = f.x < 0f;
            }
            else
            {
                body.sprite = f.y > 0f ? up : down;
                body.flipX = false;
            }

            float speed = motor != null ? motor.Velocity.magnitude : 0f;
            if (speed > 0.3f) _phase += Time.deltaTime * bobSpeed;
            else _phase = Mathf.MoveTowards(_phase, Mathf.Round(_phase / Mathf.PI) * Mathf.PI, Time.deltaTime * bobSpeed);
            body.transform.localPosition = _rest + Vector3.up * Mathf.Abs(Mathf.Sin(_phase)) * bobHeight;
        }
    }
}
