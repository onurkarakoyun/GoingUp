using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Elevator.Combat
{
    /// <summary>
    /// Owns a projectile pool and fires on request. Used by the player shooter and ranged enemies.
    /// Can be configured at runtime (enemy definitions). Projectiles in flight survive the
    /// owner's death and clean themselves up.
    /// </summary>
    public sealed class ProjectileLauncher : MonoBehaviour
    {
        [SerializeField] private Projectile prefab;
        [SerializeField] private ProjectileDataSO data;
        [SerializeField] private Faction faction = Faction.Player;
        [SerializeField] private Transform muzzle;
        [SerializeField, Min(0)] private int prewarm = 16;

        private ObjectPool<Projectile> _pool;
        private Transform _container;
        private bool _disposed;

        public ProjectileDataSO Data => data;
        public bool IsConfigured => prefab != null && data != null;
        public Vector2 MuzzlePosition => muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position;

        public void Configure(Projectile newPrefab, ProjectileDataSO newData, Faction newFaction)
        {
            if (_pool != null && newPrefab != prefab)
            {
                _pool.Clear();
                _pool = null;
            }
            prefab = newPrefab;
            data = newData;
            faction = newFaction;
        }

        private void Start()
        {
            if (!IsConfigured || prewarm <= 0) return;
            EnsurePool();
            var warm = new Projectile[prewarm];
            for (int i = 0; i < prewarm; i++) warm[i] = _pool.Get();
            for (int i = 0; i < prewarm; i++) _pool.Release(warm[i]);
        }

        private void OnDestroy()
        {
            _disposed = true;
            _pool?.Clear(); // destroys inactive pooled projectiles
            if (_container != null) _container.gameObject.AddComponent<DestroyWhenEmpty>();
        }

        public void Fire(Vector2 direction, float damageMultiplier = 1f)
        {
            if (direction.sqrMagnitude < 0.0001f || !IsConfigured) return;
            EnsurePool();
            Projectile projectile = _pool.Get();
            projectile.Launch(data, MuzzlePosition, direction, faction, gameObject, damageMultiplier, Release);
        }

        private void EnsurePool()
        {
            if (_pool != null) return;

            if (_container == null)
            {
                _container = new GameObject($"{name}_Projectiles").transform;
                // New objects go to the active scene; keep them in the owner's scene so they unload with it.
                if (gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(_container.gameObject, gameObject.scene);
            }

            _pool = new ObjectPool<Projectile>(Create, OnGet, OnRelease, OnDestroyItem,
                                               collectionCheck: false, defaultCapacity: Mathf.Max(1, prewarm), maxSize: 128);
        }

        private void Release(Projectile projectile)
        {
            if (_disposed || _pool == null) Destroy(projectile.gameObject);
            else _pool.Release(projectile);
        }

        private Projectile Create()
        {
            Projectile instance = Instantiate(prefab, _container);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private static void OnGet(Projectile p) => p.gameObject.SetActive(true);
        private static void OnRelease(Projectile p) => p.gameObject.SetActive(false);
        private static void OnDestroyItem(Projectile p) { if (p != null) Destroy(p.gameObject); }
    }
}
