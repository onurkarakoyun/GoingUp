using DG.Tweening;
using Elevator.Core.Feel;
using Elevator.UI;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public sealed class MenuWanderer : MonoBehaviour, IPointerDownHandler, ICrosshairTarget
    {
        // ---------------------------------------------------------------- fighting the cursor
        // Now and then (or when the pointer comes close) one leaves its corner, stalks the
        // cursor, winds up and lunges at it. Clicking one hurts it; three clicks and it bursts,
        // then a new one pops in at a corner a few seconds later.
        [Header("Cursor fight")]
        [SerializeField, Min(1)] private int maxHealth = 3;
        [SerializeField, Min(0f)] private float aggroRadius = 320f;
        [SerializeField, Range(0f, 1f)] private float huntChance = 0.2f;
        [SerializeField] private float huntSpeed = 300f;
        [SerializeField] private float strikeRange = 110f;
        [SerializeField] private float windUpSeconds = 0.45f;
        [SerializeField] private float lungeSeconds = 0.16f;
        [SerializeField] private float hitRadius = 75f;
        [SerializeField] private Vector2 respawnRange = new Vector2(2.5f, 4.5f);

        private const int MaxHunters = 2;
        private static int _hunters;

        private enum Mode { Wander, Hunt, WindUp, Lunge, Recover, Dead }
        private Mode _mode = Mode.Wander;
        private float _modeEnds, _nextHunt;
        private Vector2 _lungeFrom, _lungeTo;
        private int _health;
        private Canvas _canvas;
        private Color _baseColor = Color.white;

        [Tooltip("Size of each corner zone in canvas units.")]
        [SerializeField] private Vector2 cornerZone = new Vector2(420f, 280f);
        [Tooltip("Area the toy never walks into (the menu buttons).")]
        [SerializeField] private RectTransform keepOut;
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
        private float _baseScaleX = 1f;

        private void Awake()
        {
            _img = GetComponent<Image>();
            _rt = (RectTransform)transform;
            _area = (RectTransform)_rt.parent;
            if (side == null) side = _img.sprite;
            _img.enabled = false; // shown once the canvas has its size (else the corners sit in the middle)
            _img.raycastTarget = true; // clickable: hitting it is the point now
            _canvas = GetComponentInParent<Canvas>();
            _baseColor = _img.color;
            _health = maxHealth;
            _nextHunt = Time.unscaledTime + Random.Range(3f, 8f);
        }

        private void OnDisable()
        {
            if (_mode == Mode.Hunt || _mode == Mode.WindUp || _mode == Mode.Lunge) _hunters = Mathf.Max(0, _hunters - 1);
            _mode = Mode.Wander;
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
            _baseScaleX = Mathf.Abs(_rt.localScale.x) > 0.01f ? Mathf.Abs(_rt.localScale.x) : 1f;
            _corner = startCorner;
            _pos = PointIn(_corner);
            _phase = Random.value * 10f;
            Pick(false);
            _waitUntil = Time.unscaledTime + Random.Range(0f, pauseRange.y);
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
            return Clamp(new Vector2(Random.Range(xMin, xMax), Random.Range(yMin, yMax)));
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
            if (Fight()) return;
            float dt = Time.unscaledDeltaTime;
            Vector2 to = _target - _pos;
            bool walking = Time.unscaledTime >= _waitUntil && to.magnitude > 2f;
            if (walking)
            {
                Vector2 before = _pos;
                _pos = Clamp(Vector2.MoveTowards(_pos, _target, _speed * dt));
                if ((_pos - before).sqrMagnitude < 0.01f) _target = _pos; // blocked by the buttons: pick another spot
                Vector2 dir = to.normalized;
                bool vertical = Mathf.Abs(dir.y) > Mathf.Abs(dir.x) * 1.2f;
                if (vertical && dir.y > 0f && up != null) Show(up, false);
                else if (vertical && dir.y < 0f && down != null) Show(down, false);
                else Show(side, Mathf.Abs(dir.x) > 0.1f ? dir.x > 0f : _rt.localScale.x < 0f);
                _phase += dt * hopRate;
            }
            else if (Time.unscaledTime >= _waitUntil)
            {
                _waitUntil = Time.unscaledTime + Random.Range(pauseRange.x, pauseRange.y);
                Pick(true);
            }

            float hop = walking && hops ? Mathf.Abs(Mathf.Sin(_phase)) * hopHeight : 0f;
            _rt.anchoredPosition = _pos + new Vector2(0f, hop);
        }

        // ---------------------------------------------------------------- fight

        private Elevator.Menu.Compendium.CompendiumPanel _compendium;
        private OptionsPanel _options;
        private bool _panelsFound;

        // An open panel (manual, settings) is in front: the toys leave the cursor alone.
        private bool PanelOpen()
        {
            if (!_panelsFound)
            {
                _panelsFound = true;
                _compendium = FindFirstObjectByType<Elevator.Menu.Compendium.CompendiumPanel>(FindObjectsInactive.Include);
                _options = FindFirstObjectByType<OptionsPanel>(FindObjectsInactive.Include);
            }
            return (_compendium != null && _compendium.IsOpen) || (_options != null && _options.IsOpen);
        }

        private bool CursorLocal(out Vector2 local)
        {
            local = default;
            if (!GameCursor.Available || PanelOpen()) return false;
            Camera cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            // Off the game view (pointer in another window) counts as no cursor: don't chase it off screen.
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, GameCursor.ScreenPosition, cam, out local)
                && _area.rect.Contains(local);
        }

        private Vector2 Clamp(Vector2 p)
        {
            Vector2 size = new Vector2(_rt.rect.width, _rt.rect.height);
            Vector2 half = _area.rect.size * 0.5f - size * 0.5f;
            p = new Vector2(Mathf.Clamp(p.x, -half.x, half.x), Mathf.Clamp(p.y, -half.y, half.y));
            if (keepOut == null) return p;
            // Push out of the button block through its nearest side.
            Rect r = KeepOutRect(size * 0.5f);
            if (!r.Contains(p)) return p;
            // Nearest side that still leaves the toy on screen.
            Vector2 best = p; float bestDist = float.MaxValue;
            Vector2[] sides = { new Vector2(r.xMin, p.y), new Vector2(r.xMax, p.y), new Vector2(p.x, r.yMin), new Vector2(p.x, r.yMax) };
            foreach (Vector2 c in sides)
            {
                if (Mathf.Abs(c.x) > half.x || Mathf.Abs(c.y) > half.y) continue;
                float dist = (c - p).sqrMagnitude;
                if (dist < bestDist) { bestDist = dist; best = c; }
            }
            return best;
        }

        private readonly Vector3[] _corners = new Vector3[4];

        private Rect KeepOutRect(Vector2 pad)
        {
            keepOut.GetWorldCorners(_corners);
            Vector2 a = _area.InverseTransformPoint(_corners[0]), b = _area.InverseTransformPoint(_corners[2]);
            return Rect.MinMaxRect(a.x - pad.x, a.y - pad.y, b.x + pad.x, b.y + pad.y);
        }

        private void SetMode(Mode mode, float seconds)
        {
            bool wasHunting = _mode == Mode.Hunt || _mode == Mode.WindUp || _mode == Mode.Lunge;
            bool hunting = mode == Mode.Hunt || mode == Mode.WindUp || mode == Mode.Lunge;
            if (hunting && !wasHunting) _hunters++;
            if (!hunting && wasHunting) _hunters = Mathf.Max(0, _hunters - 1);
            _mode = mode;
            _modeEnds = Time.unscaledTime + seconds;
        }

        private RectTransform FxParent => _area;

        /// <summary>Runs the cursor fight. True while it owns the movement this frame.</summary>
        private bool Fight()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool haveCursor = CursorLocal(out Vector2 cursor);
            switch (_mode)
            {
                case Mode.Dead:
                    if (now < _modeEnds) return true;
                    Respawn();
                    return true;

                case Mode.Wander:
                    if (!haveCursor || _hunters >= MaxHunters || now < _nextHunt) return false;
                    bool close = Vector2.Distance(cursor, _pos) < aggroRadius;
                    if (close || Random.value < huntChance * dt)
                    {
                        SetMode(Mode.Hunt, 6f);
                        UiFx.Sparkles(FxParent, _pos + Vector2.up * (_rt.rect.height * 0.6f), FxKit.Danger, 3, 30f, 22f);
                    }
                    return false;

                case Mode.Hunt:
                    if (!haveCursor || now >= _modeEnds) { GiveUp(); return true; }
                    Vector2 to = cursor - _pos;
                    _pos = Clamp(Vector2.MoveTowards(_pos, cursor, huntSpeed * dt));
                    Face(to);
                    _phase += dt * hopRate * 1.4f;
                    _rt.anchoredPosition = _pos + new Vector2(0f, hops ? Mathf.Abs(Mathf.Sin(_phase)) * hopHeight : 0f);
                    if (to.magnitude < strikeRange)
                    {
                        SetMode(Mode.WindUp, windUpSeconds);
                        _rt.DOKill(true);
                        _rt.DOShakePosition(windUpSeconds, 6f, 30, 90f, false, false).SetUpdate(true).SetLink(gameObject);
                        UiFx.Ring(FxParent, _pos, FxKit.Alpha(FxKit.Danger, 0.9f), 30f, 140f, windUpSeconds);
                    }
                    return true;

                case Mode.WindUp:
                    _img.color = Color.Lerp(_baseColor, new Color(1f, 0.55f, 0.45f, _baseColor.a), Mathf.PingPong(now * 10f, 1f));
                    if (now < _modeEnds) return true;
                    _img.color = _baseColor;
                    _lungeFrom = _pos;
                    _lungeTo = haveCursor ? cursor : _pos;
                    // Overshoot a little past where the cursor was.
                    _lungeTo += (_lungeTo - _lungeFrom).normalized * 30f;
                    SetMode(Mode.Lunge, lungeSeconds);
                    _rt.DOKill(true);
                    return true;

                case Mode.Lunge:
                    float k = 1f - Mathf.Clamp01((_modeEnds - now) / lungeSeconds);
                    _pos = Clamp(Vector2.Lerp(_lungeFrom, _lungeTo, 1f - (1f - k) * (1f - k)));
                    _rt.anchoredPosition = _pos;
                    Face(_lungeTo - _lungeFrom);
                    if (now < _modeEnds) return true;
                    if (haveCursor && Vector2.Distance(cursor, _pos) < hitRadius)
                        GameCursor.Hit(_lungeTo - _lungeFrom);
                    else UiFx.Sparkles(FxParent, _pos, FxKit.Cream, 3, 30f, 18f); // whiff
                    _rt.DOPunchScale(new Vector3(0.2f, -0.15f, 0f), 0.3f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
                    SetMode(Mode.Recover, 0.7f);
                    return true;

                case Mode.Recover:
                    if (now < _modeEnds) return true;
                    GiveUp();
                    return true;
            }
            return false;
        }

        private void GiveUp()
        {
            SetMode(Mode.Wander, 0f);
            _nextHunt = Time.unscaledTime + Random.Range(4f, 9f);
            // Head back to the nearest corner.
            _corner = (_pos.x > 0f ? 1 : 0) | (_pos.y > 0f ? 2 : 0);
            _target = PointIn(_corner);
            _speed = Random.Range(speedRange.x, speedRange.y);
            _waitUntil = Time.unscaledTime;
        }

        private void Face(Vector2 dir)
        {
            if (Mathf.Abs(dir.x) < 0.1f) return;
            Show(side, dir.x > 0f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_mode == Mode.Dead || !_img.enabled) return;
            _health--;
            Vector2 away = (_pos - (CursorLocal(out Vector2 c) ? c : _pos + Vector2.down)).normalized;
            if (away == Vector2.zero) away = Vector2.up;
            _rt.DOKill(true);
            _img.color = new Color(1f, 0.45f, 0.4f, _baseColor.a);
            DOTween.To(() => _img.color, x => _img.color = x, _baseColor, 0.2f).SetUpdate(true).SetLink(gameObject);
            _rt.DOPunchScale(new Vector3(0.25f, -0.2f, 0f), 0.25f, 8, 0.6f).SetUpdate(true).SetLink(gameObject);
            UiFx.Burst(FxParent, _pos, FxKit.Gold, 34f, 5);
            if (_health <= 0) { Die(); return; }
            // Knocked back and stunned for a beat (an interrupted lunge is cancelled).
            _pos = Clamp(_pos + away * 45f);
            _rt.anchoredPosition = _pos;
            SetMode(Mode.Recover, 0.5f);
        }

        private void Die()
        {
            SetMode(Mode.Dead, Random.Range(respawnRange.x, respawnRange.y));
            UiFx.Burst(FxParent, _pos, FxKit.Danger, 70f, 10);
            _rt.DOKill(true);
            DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Append(_rt.DOScale(new Vector3(_rt.localScale.x * 1.3f, 1.3f, 1f), 0.08f))
                .Append(_rt.DOScale(Vector3.zero, 0.22f).SetEase(Ease.InBack))
                .Join(_rt.DOLocalRotate(new Vector3(0f, 0f, 200f), 0.22f, RotateMode.FastBeyond360))
                .OnComplete(() => _img.enabled = false);
        }

        private void Respawn()
        {
            _health = maxHealth;
            _corner = Random.Range(0, 4);
            _pos = PointIn(_corner);
            _rt.anchoredPosition = _pos;
            _rt.localRotation = Quaternion.identity;
            float sx = Mathf.Abs(_baseScaleX);
            _rt.localScale = Vector3.zero;
            _img.color = _baseColor;
            _img.enabled = true;
            UiFx.Ring(FxParent, _pos, FxKit.Alpha(FxKit.Violet, 0.9f), 20f, 160f, 0.4f);
            UiFx.Sparkles(FxParent, _pos, FxKit.Violet, 6, 70f, 24f);
            _rt.DOScale(new Vector3(sx, 1f, 1f), 0.35f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            SetMode(Mode.Wander, 0f);
            _nextHunt = Time.unscaledTime + Random.Range(3f, 7f);
            Pick(false);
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
