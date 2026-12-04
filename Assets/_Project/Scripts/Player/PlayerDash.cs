using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Timing;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Dash (Space / Shift / pad A): a short burst the way you are moving (or facing when standing
    /// still), untouchable while it lasts, then a short cooldown. The motor does the movement and
    /// PlayerFeel draws the afterimages.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor2D))]
    public sealed class PlayerDash : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField, Min(1f)] private float speed = 19f;
        [SerializeField, Min(0.02f)] private float duration = 0.16f;
        [SerializeField, Min(0f)] private float cooldown = 0.55f;
        [Tooltip("Untouchable a little past the burst so a dash through a hit is safe.")]
        [SerializeField, Min(0f)] private float invulnerableExtra = 0.06f;
        [SerializeField] private SoundCue dashSound;

        private PlayerMotor2D _motor;
        private PlayerWeapon _weapon;
        private InvulnerabilityWindow _iFrames;
        private Health _health;
        private float _readyAt;

        /// <summary>0..1, 1 when the dash is ready again (for a HUD pip).</summary>
        public float Readiness => cooldown <= 0f ? 1f : Mathf.Clamp01(1f - (_readyAt - Time.time) / (cooldown + duration));

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor2D>();
            _weapon = GetComponent<PlayerWeapon>();
            _iFrames = GetComponent<InvulnerabilityWindow>();
            _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (input == null) return;
            input.EnableGameplay();
            input.DashPressed += TryDash;
        }

        private void OnDisable()
        {
            if (input != null) input.DashPressed -= TryDash;
        }

        private void TryDash()
        {
            if (!isActiveAndEnabled || GameTime.IsPaused || Time.timeScale <= 0f) return;
            if (Time.time < _readyAt || _motor.IsDashing || !_motor.CanMove || _motor.IsStunned) return;
            if (_health != null && !_health.IsAlive) return;

            Vector2 dir = input.Move;
            if (dir.sqrMagnitude < 0.04f) dir = _weapon != null ? _weapon.Facing : _motor.LastMoveDirection;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();

            _motor.Dash(dir * speed, duration);
            if (_iFrames != null) _iFrames.Grant(duration + invulnerableExtra);
            _readyAt = Time.time + duration + cooldown;
            dashSound.Play();
        }
    }
}
