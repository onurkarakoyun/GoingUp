using DG.Tweening;
using Elevator.Combat;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Isaac-style shooting.
    /// Arrow keys: snapped to 4 directions. Mouse: free aim toward the cursor.
    /// Mouse fire is suppressed while the cursor is over an interactable (mini-game consoles),
    /// detected by layer only, so this script never references the mini-game system.
    /// </summary>
    [RequireComponent(typeof(ProjectileLauncher))]
    public sealed class PlayerShooter : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private PlayerStatsSO stats;
        [SerializeField] private Camera aimCamera;

        [Tooltip("Mouse fire is ignored while the cursor is over colliders on these layers.")]
        [SerializeField] private LayerMask pointerBlockMask;

        [Header("Recoil Juice")]
        [SerializeField] private Transform recoilTarget;
        [SerializeField] private Vector3 recoilPunch = new Vector3(-0.12f, 0.12f, 0f);
        [SerializeField, Min(0f)] private float recoilDuration = 0.1f;

        [Header("Audio")]
        [SerializeField] private Elevator.Core.Audio.SoundCue shootSound;

        private ProjectileLauncher _launcher;
        private PlayerStatManager _statManager;
        private float _nextShotTime;

        private float FireRate => _statManager != null ? _statManager.FireRate : stats.FireRate;
        private float DamageMultiplier => _statManager != null ? _statManager.DamageMultiplier : stats.DamageMultiplier;

        public Vector2 LastShotDirection { get; private set; } = Vector2.down;

        private void Awake()
        {
            _launcher = GetComponent<ProjectileLauncher>();
            _statManager = GetComponent<PlayerStatManager>();
            if (aimCamera == null) aimCamera = Camera.main;
        }

        private void OnEnable() => input.EnableGameplay();

        private void Update()
        {
            if (Time.time < _nextShotTime) return;
            if (!TryGetShotDirection(out Vector2 direction)) return;

            _launcher.Fire(direction, DamageMultiplier);
            shootSound.Play();
            LastShotDirection = direction;
            _nextShotTime = Time.time + 1f / FireRate;
            PlayRecoil();
        }

        private bool TryGetShotDirection(out Vector2 direction)
        {
            // Keyboard / stick takes priority: 4-directional.
            Vector2 keys = input.ShootDirection;
            if (keys.sqrMagnitude > 0.25f)
            {
                direction = SnapToCardinal(keys);
                return true;
            }

            direction = Vector2.zero;
            if (!input.FireHeld) return false;
            if (aimCamera == null) aimCamera = Camera.main; // scenes load additively; resolve lazily
            if (aimCamera == null) return false;

            Vector2 pointerWorld = aimCamera.ScreenToWorldPoint(input.PointerScreenPosition);
            if (IsPointerBlocked(pointerWorld)) return false;

            Vector2 toPointer = pointerWorld - _launcher.MuzzlePosition;
            if (toPointer.sqrMagnitude < 0.0001f) return false;

            direction = toPointer.normalized; // mouse: free aim toward the cursor
            return true;
        }

        private bool IsPointerBlocked(Vector2 pointerWorld)
        {
            return pointerBlockMask.value != 0 && Physics2D.OverlapPoint(pointerWorld, pointerBlockMask) != null;
        }

        private static Vector2 SnapToCardinal(Vector2 v)
        {
            return Mathf.Abs(v.x) >= Mathf.Abs(v.y)
                ? new Vector2(Mathf.Sign(v.x), 0f)
                : new Vector2(0f, Mathf.Sign(v.y));
        }

        private void PlayRecoil()
        {
            if (recoilTarget == null) return;
            recoilTarget.DOComplete();
            recoilTarget.DOPunchScale(recoilPunch, recoilDuration, 6, 0.5f).SetLink(gameObject);
        }
    }
}
