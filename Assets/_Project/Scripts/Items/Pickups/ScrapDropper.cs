using Elevator.Combat;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>
    /// On death, scatters scrap pickups worth the owner's <see cref="IScrapSource.ScrapReward"/>
    /// (scaled by the permanent scrap upgrade).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class ScrapDropper : MonoBehaviour
    {
        [SerializeField] private ScrapPickup2D pickupPrefab;
        [SerializeField] private MetaUpgradeDatabaseSO upgrades;
        [Tooltip("Scrap only drops on real run floors (not the practice range or tutorial).")]
        [SerializeField] private RunStateSO runState;
        [Tooltip("Each pickup carries at most this much; bigger rewards split into more pieces.")]
        [SerializeField, Min(1)] private int maxPerPiece = 3;
        [SerializeField, Min(1)] private int maxPieces = 12;

        private Health _health;
        private IScrapSource _source;

        /// <summary>Run-wide multiplier from items (Golden Ticket); the player sets it, 1 otherwise.</summary>
        public static float RunMultiplier { get; set; } = 1f;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _source = GetComponent<IScrapSource>();
        }

        private void OnEnable() => _health.Died += Drop;
        private void OnDisable() => _health.Died -= Drop;

        private void Drop()
        {
            if (pickupPrefab == null || _source == null) return;
            if (runState != null && (!runState.HasActiveRun || runState.Data.CurrentFloor <= 0)) return;
            float mult = (upgrades != null ? upgrades.ScrapMultiplier : 1f) * RunMultiplier;
            int total = Mathf.RoundToInt(_source.ScrapReward * mult);
            if (total <= 0) return;

            int pieces = Mathf.Clamp(Mathf.CeilToInt(total / (float)maxPerPiece), 1, maxPieces);
            int left = total;
            for (int i = 0; i < pieces; i++)
            {
                int amount = i == pieces - 1 ? left : Mathf.Max(1, total / pieces);
                left -= amount;
                ScrapPickup2D p = Instantiate(pickupPrefab, transform.position, Quaternion.identity);
                p.Launch(amount, Random.insideUnitCircle.normalized * Random.Range(0.6f, 1.4f));
            }
        }
    }
}
