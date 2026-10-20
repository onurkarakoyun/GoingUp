using Elevator.Combat;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Locks control and hides the player on death. GameFlow reacts via the PlayerDied channel.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class PlayerDeathHandler : MonoBehaviour
    {
        [SerializeField] private PlayerMotor2D motor;
        [SerializeField] private PlayerWeapon sword;
        [SerializeField] private GameObject visual;

        private Health _health;

        private void Awake() => _health = GetComponent<Health>();
        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void OnDied()
        {
            if (motor != null) motor.CanMove = false;
            if (sword != null) sword.enabled = false;
            if (visual != null) visual.SetActive(false);
        }

        /// <summary>Undo the death lock (tutorial respawn). Health is restored by the caller.</summary>
        public void Revive()
        {
            if (motor != null) motor.CanMove = true;
            if (sword != null) sword.enabled = true;
            if (visual != null) visual.SetActive(true);
        }
    }
}
