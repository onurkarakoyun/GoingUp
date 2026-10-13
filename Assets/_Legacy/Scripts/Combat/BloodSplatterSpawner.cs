using DG.Tweening;
using UnityEngine;

namespace ElevatorGame.Combat
{
    /// <summary>
    /// Spawns floor blood splatters and decals that remain permanently on the dungeon ground.
    /// </summary>
    public class BloodSplatterSpawner : MonoBehaviour
    {
        public static BloodSplatterSpawner Instance { get; private set; }

        [SerializeField] private Sprite bloodSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (bloodSprite == null)
            {
                bloodSprite = Resources.Load<Sprite>("Sprites/blood_splat");
            }
        }

        public static void SpawnBlood(Vector3 position, float scaleMultiplier = 1.0f)
        {
            var go = new GameObject("Blood_Decal");
            go.transform.position = new Vector3(
                position.x + Random.Range(-0.25f, 0.25f),
                position.y + Random.Range(-0.25f, 0.25f),
                0f
            );
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            var sr = go.AddComponent<SpriteRenderer>();
            Sprite spr = null;
            if (Instance != null && Instance.bloodSprite != null)
            {
                spr = Instance.bloodSprite;
            }
#if UNITY_EDITOR
            else
            {
                spr = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/blood_splat.png");
            }
#endif

            sr.sprite = spr;
            sr.sortingOrder = -5; // Above floor (-10), below entities (0..5)

            // Random tint variation
            float r = Random.Range(0.7f, 0.95f);
            sr.color = new Color(r, 0.05f, 0.08f, Random.Range(0.75f, 0.95f));

            // Squash pop
            float finalScale = Random.Range(0.6f, 1.1f) * scaleMultiplier;
            go.transform.localScale = Vector3.zero;
            go.transform.DOScale(Vector3.one * finalScale, 0.15f).SetEase(Ease.OutQuad);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
