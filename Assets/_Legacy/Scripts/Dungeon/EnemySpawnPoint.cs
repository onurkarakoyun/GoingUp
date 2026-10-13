using DG.Tweening;
using ElevatorGame.Combat;
using UnityEngine;

namespace ElevatorGame.Dungeon
{
    /// <summary>
    /// Defines an enemy spawn position inside the room with telegraph spawn animation.
    /// </summary>
    public class EnemySpawnPoint : MonoBehaviour
    {
        [SerializeField] private GameObject enemyPrefab;

        public EnemyController2D SpawnEnemy(GameObject overridePrefab = null)
        {
            var prefabToUse = overridePrefab != null ? overridePrefab : enemyPrefab;
            if (prefabToUse == null) return null;

            var enemyObj = Instantiate(prefabToUse, transform.position, Quaternion.identity);
            enemyObj.transform.localScale = Vector3.zero;

            // Spawn juice (pop up)
            enemyObj.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);

            return enemyObj.GetComponent<EnemyController2D>();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
