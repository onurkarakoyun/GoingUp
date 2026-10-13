using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElevatorGame.Player
{
    /// <summary>
    /// Isaac-style 2D Top-Down Player Controller with 8-directional movement,
    /// dynamic damping, and walk squash/stretch wobble via DOTween.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private Transform visualTransform;

        [Header("Walk Juice / Wobble")]
        [SerializeField] private float wobbleScaleY = 0.88f;
        [SerializeField] private float wobbleDuration = 0.16f;

        private Rigidbody2D _rb;
        private Vector2 _inputVector;
        private bool _isMoving;
        private Tween _wobbleTween;
        private bool _canMove = true;

        public bool CanMove
        {
            get => _canMove;
            set
            {
                _canMove = value;
                if (!_canMove && _rb != null)
                {
                    _rb.linearVelocity = Vector2.zero;
                    StopWalkWobble();
                }
            }
        }

        public Vector2 MovementInput => _inputVector;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (visualTransform == null)
            {
                visualTransform = transform;
            }

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.linearDamping = 8f;
        }

        private void Update()
        {
            if (!_canMove)
            {
                _inputVector = Vector2.zero;
                return;
            }

            ReadMovementInput();
            HandleWobbleAnimation();
        }

        private void FixedUpdate()
        {
            if (!_canMove)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_inputVector.sqrMagnitude > 0.001f)
            {
                _rb.linearVelocity = _inputVector.normalized * moveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        private void ReadMovementInput()
        {
            Vector2 input = Vector2.zero;

            // Keyboard input (WASD)
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed) input.y -= 1f;
                if (keyboard.aKey.isPressed) input.x -= 1f;
                if (keyboard.dKey.isPressed) input.x += 1f;
            }

            // Gamepad support
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.1f)
                {
                    input = stick;
                }
            }

            _inputVector = input;
        }

        private void HandleWobbleAnimation()
        {
            bool movingNow = _inputVector.sqrMagnitude > 0.01f;

            if (movingNow && !_isMoving)
            {
                _isMoving = true;
                StartWalkWobble();
            }
            else if (!movingNow && _isMoving)
            {
                _isMoving = false;
                StopWalkWobble();
            }
        }

        private void StartWalkWobble()
        {
            if (visualTransform == null) return;
            _wobbleTween?.Kill();

            visualTransform.localScale = Vector3.one;
            _wobbleTween = visualTransform.DOScaleY(wobbleScaleY, wobbleDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }

        private void StopWalkWobble()
        {
            if (visualTransform == null) return;
            _wobbleTween?.Kill();
            visualTransform.DOScale(Vector3.one, 0.1f).SetEase(Ease.OutQuad);
        }

        private void OnDestroy()
        {
            _wobbleTween?.Kill();
        }
    }
}
