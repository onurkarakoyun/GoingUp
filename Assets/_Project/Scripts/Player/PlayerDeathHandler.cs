using Elevator.Combat;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Locks control and hides the player on death. GameFlow reacts via the PlayerDied channel.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class PlayerDeathHandler : MonoBehaviour
    {
        [SerializeField] private PlayerMotor2D motor;
        [SerializeField] private PlayerShooter shooter;
        [SerializeField] private GameObject visual;

        private Health _health;

        private void Awake() => _health = GetComponent<Health>();
        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void OnDied()
        {
            if (motor != null) motor.CanMove = false;
            if (shooter != null) shooter.enabled = false;
            if (visual != null) visual.SetActive(false);
        }
    }
}
