using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>Removes an orphaned projectile container once its last projectile is gone.</summary>
    public sealed class DestroyWhenEmpty : MonoBehaviour
    {
        private void Update()
        {
            if (transform.childCount == 0) Destroy(gameObject);
        }
    }
}
