using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Room props the player walks around (lamps, chess pieces, cups, pillows): drawn in front of
    /// the player when their base is lower on screen, behind otherwise.
    /// </summary>
    public sealed class DepthSort : MonoBehaviour
    {
        private const int PlayerOrder = 10;

        [SerializeField] private SpriteRenderer[] renderers = new SpriteRenderer[0];
        [Tooltip("Base of the prop relative to its pivot (where it touches the floor).")]
        [SerializeField] private float baseOffset;

        private static Transform _player;

        private void LateUpdate()
        {
            if (_player == null)
            {
                GameObject go = GameObject.FindGameObjectWithTag("Player");
                if (go == null) return;
                _player = go.transform;
            }
            bool inFront = transform.position.y + baseOffset < _player.position.y;
            int order = PlayerOrder + (inFront ? 3 : -3);
            foreach (SpriteRenderer r in renderers) if (r != null) r.sortingOrder = order;
        }
    }
}
