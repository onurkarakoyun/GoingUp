using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// The animated star that sits on the player's face. Follows the face of whatever body frame
    /// is showing (per-frame offsets) and hides on frames with no face (back turned).
    /// Runs after PlayerVisual so it sees this frame's body sprite.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class PlayerFaceStar : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer star;
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField, Min(1f)] private float fps = 10f;
        [Tooltip("Body frames that show the face, and the face centre on each (local units from the body pivot).")]
        [SerializeField] private Sprite[] faceSprites = new Sprite[0];
        [SerializeField] private Vector2[] faceOffsets = new Vector2[0];

        private System.Collections.Generic.Dictionary<Sprite, Vector2> _map;
        private float _t;

        private void Awake() => BuildMap();

        // Also rebuilt lazily: a script reload during play keeps the component but drops the map.
        private void BuildMap()
        {
            _map = new System.Collections.Generic.Dictionary<Sprite, Vector2>();
            for (int i = 0; i < faceSprites.Length && i < faceOffsets.Length; i++)
                if (faceSprites[i] != null) _map[faceSprites[i]] = faceOffsets[i];
        }

        private void LateUpdate()
        {
            if (body == null || star == null) return;
            if (_map == null) BuildMap();
            bool show = body.enabled && body.sprite != null && _map.TryGetValue(body.sprite, out Vector2 off);
            star.enabled = show;
            if (!show) return;
            off = _map[body.sprite];

            if (frames.Length > 0)
            {
                _t += Time.deltaTime;
                star.sprite = frames[(int)(_t * fps) % frames.Length];
            }
            Transform b = body.transform;
            if (body.flipX) off.x = -off.x;
            star.transform.localPosition = b.localPosition + new Vector3(off.x * b.localScale.x, off.y * b.localScale.y, -0.001f);
            Color c = star.color;
            c.a = body.color.a;
            star.color = c;
        }
    }
}
