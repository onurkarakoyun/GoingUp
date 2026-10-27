using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Every normal room on a floor has a (hidden) vending machine baked in; each run this keeps
    /// a random few of them and removes the rest, so the shops move around between runs.
    /// </summary>
    public sealed class VendingDirector : MonoBehaviour
    {
        [SerializeField] private VendingMachine[] machines = new VendingMachine[0];
        [SerializeField] private Vector2Int countRange = new Vector2Int(2, 3);

        private void Awake()
        {
            int count = Mathf.Clamp(Random.Range(countRange.x, countRange.y + 1), 0, machines.Length);
            var order = (VendingMachine[])machines.Clone();
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] != null) order[i].gameObject.SetActive(i < count);
            }
        }
    }
}
