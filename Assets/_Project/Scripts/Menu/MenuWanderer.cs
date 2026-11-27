using UnityEngine;
using UnityEngine.UI;

namespace Elevator.Menu
{
    /// <summary>
    /// A floor enemy idling on the main menu, drawn over the board but kept to the screen corners:
    /// it strolls about its own corner, now and then walks along the edge to the next corner, never
    /// through the middle. Hops as it walks and faces the way it goes (art faces left); optional
    /// up/down views for enemies drawn from three sides (Blingo's car).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class MenuWanderer : MonoBehaviour
    {
        [Tooltip("Size of each corner zone in canvas units.")]
        [SerializeField] private Vector2 cornerZone = new Vector2(420f, 280f);
        [SerializeField, Range(0, 3)] private int startCorner;
        [SerializeField] private Vector2 speedRange = new Vector2(80f, 160f);
        [SerializeField] private Vector2 pauseRange = new Vector2(0.4f, 2.2f);
        [SerializeField, Range(0f, 1f)] private float roamChance = 0.25f;
        [SerializeField, Min(0f)] private float hopHeight = 8f;
        [SerializeField, Min(0f)] private float hopRate = 9f;
        [SerializeField] private bool hops = true;
        [SerializeField] private Sprite side;
        [SerializeField] private Sprite up;
        [SerializeField] private Sprite down;

        private Image _img;
        private RectTransform _rt, _area;
        private Vector2 _target, _pos;
        private float _speed, _waitUntil, _phase;
        private int _corner;

        private bool _ready;

        private void Awake()
        {
            _img = GetComponent<Image>();
            _rt = (RectTransform)transform;
            _area = (RectTransform)_rt.parent;
            if (side == null) side = _img.sprite;
            _img.enabled = false; // shown once the canvas has its size (else the corners sit in the middle)
        }

        // Called from Update once the canvas layout exists.
        private void Init()
        {
            _ready = true;
            // Keep the drawing's proportions (a sprite swapped after build used to come out squashed).
            if (side != null)
            {
                float h = _rt.sizeDelta.y;
                _rt.sizeDelta = new Vector2(h * side.rect.width / side.rect.height, h);
            }
            _corner = startCorner;
            _pos = PointIn(_corner);
            _phase = Random.value * 10f;
            Pick(false);
            _waitUntil = Time.time + Random.Range(0f, pauseRange.y);
            _img.enabled = true;
        }

        // Corners: 0 bottom-left, 1 bottom-right, 2 top-left, 3 top-right (bit 0 = right, bit 1 = top).
        private Vector2 PointIn(int corner)
        {
            Vector2 half = _area.rect.size * 0.5f;
            Vector2 margin = new Vector2(_rt.rect.width * 0.5f + 10f, _rt.rect.height * 0.5f + 10f);
            float xMin = (corner & 1) == 0 ? -half.x + margin.x : half.x - cornerZone.x;
            float xMax = (corner & 1) == 0 ? -half.x + cornerZone.x : half.x - margin.x;
            float yMin = (corner & 2) == 0 ? -half.y + margin.y : half.y - cornerZone.y;
            float yMax = (corner & 2) == 0 ? -half.y + cornerZone.y : half.y - margin.y;
            return new Vector2(Random.Range(xMin, xMax), Random.Range(yMin, yMax));
        }

        private void Pick(bool mayRoam)
        {
            if (mayRoam && Random.value < roamChance)
            {
                // Up or down the same side edge only: crossing along the top or bottom would pass the middle.
                int next = _corner ^ 2;
                Vector2 p = PointIn(next);
                // Keep the shared coordinate inside the current band so the walk hugs the edge.
                if ((next ^ _corner) == 1) p.y = Mathf.Clamp(p.y, _pos.y - 40f, _pos.y + 40f);
                else p.x = Mathf.Clamp(p.x, _pos.x - 40f, _pos.x + 40f);
                _corner = next;
                _target = p;
            }
            else _target = PointIn(_corner);
            _speed = Random.Range(speedRange.x, speedRange.y);
        }

        private void Update()
        {
            if (_area == null) return;
            if (!_ready)
            {
                if (_area.rect.width < 100f) return;
                Init();
            }
            float dt = Time.deltaTime;
            Vector2 to = _target - _pos;
            bool walking = Time.time >= _waitUntil && to.magnitude > 2f;
            if (walking)
            {
                _pos = Vector2.MoveTowards(_pos, _target, _speed * dt);
                Vector2 dir = to.normalized;
                bool vertical = Mathf.Abs(dir.y) > Mathf.Abs(dir.x) * 1.2f;
                if (vertical && dir.y > 0f && up != null) Show(up, false);
                else if (vertical && dir.y < 0f && down != null) Show(down, false);
                else Show(side, Mathf.Abs(dir.x) > 0.1f ? dir.x > 0f : _rt.localScale.x < 0f);
                _phase += dt * hopRate;
            }
            else if (Time.time >= _waitUntil)
            {
                _waitUntil = Time.time + Random.Range(pauseRange.x, pauseRange.y);
                Pick(true);
            }

            float hop = walking && hops ? Mathf.Abs(Mathf.Sin(_phase)) * hopHeight : 0f;
            _rt.anchoredPosition = _pos + new Vector2(0f, hop);
        }

        private void Show(Sprite s, bool faceRight)
        {
            if (_img.sprite != s)
            {
                _img.sprite = s;
                float h = _rt.sizeDelta.y;
                _rt.sizeDelta = new Vector2(h * s.rect.width / s.rect.height, h);
            }
            Vector3 sc = _rt.localScale;
            _rt.localScale = new Vector3(faceRight ? -Mathf.Abs(sc.x) : Mathf.Abs(sc.x), sc.y, sc.z);
        }
    }
}
