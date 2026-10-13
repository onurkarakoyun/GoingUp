using UnityEngine;

namespace ElevatorGame.Combat
{
    /// <summary>
    /// Singleton manager to spawn floating damage numbers anywhere in the world.
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        public static FloatingTextManager Instance { get; private set; }

        [SerializeField] private GameObject damageTextPrefab;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static void SpawnDamage(Vector3 worldPos, int damage, bool isCrit = false)
        {
            if (Instance != null && Instance.damageTextPrefab != null)
            {
                var textObj = Instantiate(Instance.damageTextPrefab, worldPos + Vector3.up * 0.4f, Quaternion.identity);
                var fdt = textObj.GetComponent<FloatingDamageText>();
                if (fdt != null)
                {
                    fdt.Initialize(damage, isCrit);
                }
            }
            else
            {
                // Fallback procedural creation
                var go = new GameObject("DamageText");
                go.transform.position = worldPos + Vector3.up * 0.4f;
                var tm = go.AddComponent<TMPro.TextMeshPro>();
                var fdt = go.AddComponent<FloatingDamageText>();
                fdt.Initialize(damage, isCrit);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
