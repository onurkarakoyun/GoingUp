using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Feel;
using Elevator.Core.Interaction;
using Elevator.Core.Timing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// The game's own mouse pointer, on every scene, drawn on a top overlay canvas instead of the
    /// system cursor. Two looks:
    ///  - a gold arrow with a warm ink outline for menus, the pause menu, settings, consoles and
    ///    whenever it is over a button;
    ///  - a crosshair in the enemies' attack red while playing (a player in the scene, nothing
    ///    paused or open) and over anything marked <see cref="ICrosshairTarget"/> (menu enemies).
    /// It squashes and throws a few sparks on click, and can be hit (menu enemies go for it): it
    /// jolts, flashes red and sheds red sparks. Hides itself while the mouse is locked or absent.
    /// </summary>
    public sealed class GameCursor : MonoBehaviour
    {
        private const int Px = 64;
        private static readonly Vector2 Tip = new Vector2(5f, 5f); // hotspot, pixels from the top-left

        private static GameCursor _instance;
        private static Sprite _arrow, _cross;
        private static Texture2D _blank;
        private bool _systemHidden;

        private Canvas _canvas;
        private RectTransform _root, _pointer, _crossRt;
        private Image _image, _shadow, _crossImg, _crossShadow;
        private CanvasGroup _arrowGroup, _crossGroup;
        private Vector2 _offset;
        private float _hurt, _crossBlend, _lockOn;
        private GameObject _player;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        /// <summary>True while the crosshair look is showing.</summary>
        public static bool IsCrosshair => _instance != null && _instance._crossBlend > 0.5f;

        /// <summary>Pointer position in screen pixels (where the tip is).</summary>
        public static Vector2 ScreenPosition { get; private set; }
        public static bool Available => _instance != null && Mouse.current != null && Cursor.lockState != CursorLockMode.Locked;

        /// <summary>Raised when the cursor is hit (menu enemies), with the hit's screen-space direction.</summary>
        public static event System.Action<Vector2> WasHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null || !Application.isPlaying) return;
            var go = new GameObject("[GameCursor]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GameCursor>();
        }

        private void Awake()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 32760;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _root = (RectTransform)transform;

            _pointer = NewImage("Pointer", out _image);
            _image.sprite = Arrow;
            _pointer.sizeDelta = new Vector2(46f, 46f);
            _pointer.pivot = new Vector2(Tip.x / Px, 1f - Tip.y / Px);

            RectTransform shadowRt = NewImage("Shadow", out _shadow);
            shadowRt.SetParent(_pointer, false);
            shadowRt.SetAsFirstSibling();
            _shadow.sprite = Arrow;
            _shadow.color = FxKit.Alpha(FxKit.Ink, 0.35f);
            shadowRt.anchorMin = Vector2.zero; shadowRt.anchorMax = Vector2.one;
            shadowRt.offsetMin = new Vector2(3f, -4f); shadowRt.offsetMax = new Vector2(3f, -4f);
            _image.transform.SetAsLastSibling();
            _arrowGroup = _pointer.gameObject.AddComponent<CanvasGroup>();
            _arrowGroup.blocksRaycasts = false;

            _crossRt = NewImage("Crosshair", out _crossImg);
            _crossImg.sprite = Crosshair;
            _crossRt.sizeDelta = new Vector2(52f, 52f);
            _crossRt.pivot = new Vector2(0.5f, 0.5f);
            RectTransform cs = NewImage("Shadow", out _crossShadow);
            cs.SetParent(_crossRt, false);
            cs.SetAsFirstSibling();
            _crossShadow.sprite = Crosshair;
            _crossShadow.color = FxKit.Alpha(FxKit.Ink, 0.3f);
            cs.anchorMin = Vector2.zero; cs.anchorMax = Vector2.one;
            cs.offsetMin = new Vector2(2f, -3f); cs.offsetMax = new Vector2(2f, -3f);
            _crossGroup = _crossRt.gameObject.AddComponent<CanvasGroup>();
            _crossGroup.blocksRaycasts = false;
            _crossGroup.alpha = 0f;

            SceneManager.sceneLoaded += OnSceneLoaded;
            Cursor.visible = true; // never hidden through Cursor.visible (see HideSystemCursor)
        }

        /// <summary>
        /// Swaps the OS pointer for a fully transparent one instead of setting Cursor.visible = false:
        /// in the editor a hidden cursor makes Esc go to the editor (to show the cursor again) and
        /// never reach the game, so the pause menu could not open.
        /// </summary>
        private void HideSystemCursor(bool hide)
        {
            if (hide == _systemHidden) return;
            _systemHidden = hide;
            if (hide)
            {
                if (_blank == null)
                {
                    _blank = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                    var clear = new Color32[16 * 16];
                    _blank.SetPixels32(clear);
                    _blank.Apply();
                }
                Cursor.SetCursor(_blank, Vector2.zero, CursorMode.Auto);
            }
            else Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _player = null;

        /// <summary>Crosshair while playing, or over an enemy; the arrow over buttons and in menus.</summary>
        private bool WantsCrosshair()
        {
            _lockOn = 0f;
            bool overButton = false;
            EventSystem es = EventSystem.current;
            if (es != null)
            {
                var pe = new PointerEventData(es) { position = ScreenPosition };
                _hits.Clear();
                es.RaycastAll(pe, _hits);
                for (int i = 0; i < _hits.Count; i++)
                {
                    GameObject go = _hits[i].gameObject;
                    if (go == null) continue;
                    if (go.GetComponentInParent<ICrosshairTarget>() != null) { _lockOn = 1f; return true; }
                    if (go.GetComponentInParent<Selectable>() != null) { overButton = true; break; }
                }
            }
            if (overButton || GameTime.IsPaused || WorldInteraction.IsLocked || WorldInteraction.ModalRoot != null) return false;
            if (_player == null) _player = GameObject.FindWithTag("Player");
            return _player != null && _player.activeInHierarchy;
        }

        private RectTransform NewImage(string name, out Image img)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            img = go.AddComponent<Image>();
            img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            return rt;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_systemHidden) Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            bool show = mouse != null && Cursor.lockState != CursorLockMode.Locked && Application.isFocused;
            _canvas.enabled = show;
            HideSystemCursor(show);
            if (!show) return;

            ScreenPosition = mouse.position.ReadValue();
            float k = _root.rect.width / Mathf.Max(1f, Screen.width);
            _offset = Vector2.Lerp(_offset, Vector2.zero, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
            _pointer.anchoredPosition = ScreenPosition * k + _offset;
            _crossRt.anchoredPosition = _pointer.anchoredPosition;

            float udt = Time.unscaledDeltaTime;
            _crossBlend = Mathf.MoveTowards(_crossBlend, WantsCrosshair() ? 1f : 0f, udt * 9f);
            _arrowGroup.alpha = 1f - _crossBlend;
            _crossGroup.alpha = _crossBlend;
            // Over an enemy the crosshair closes in a little and turns slowly: locked on.
            float lockScale = 1f - 0.14f * _lockOn;
            _crossImg.transform.localRotation = Quaternion.Euler(0f, 0f, _lockOn > 0f ? -Time.unscaledTime * 90f : 0f);
            if (!DOTween.IsTweening(_crossRt)) _crossRt.localScale = Vector3.Lerp(_crossRt.localScale, Vector3.one * lockScale, 1f - Mathf.Exp(-udt * 14f));

            _hurt = Mathf.MoveTowards(_hurt, 0f, udt * 3f);
            _image.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), _hurt);
            _crossImg.color = Color.Lerp(Color.white, FxKit.Cream, _hurt);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (IsCrosshair)
                {
                    // Recoil: snaps tight then opens back out, with a couple of red sparks.
                    _crossRt.DOKill(true);
                    _crossRt.localScale = Vector3.one * (lockScale * 0.7f);
                    _crossRt.DOScale(lockScale, 0.16f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                    UiFx.Sparkles(_root, LocalTip(), FxKit.Danger, 3, 24f, 16f);
                }
                else
                {
                    _pointer.DOKill(true);
                    _pointer.localScale = new Vector3(0.82f, 0.82f, 1f);
                    _pointer.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                    UiFx.Sparkles(_root, LocalTip(), FxKit.Gold, 3, 26f, 18f);
                }
            }
        }

        private Vector2 LocalTip() => _pointer.anchoredPosition - _root.rect.size * 0.5f;

        /// <summary>Something struck the cursor: jolt along <paramref name="direction"/> (screen space), flash red, sparks.</summary>
        public static void Hit(Vector2 direction)
        {
            if (_instance == null) return;
            GameCursor c = _instance;
            Vector2 d = direction.sqrMagnitude > 0.0001f ? direction.normalized : Random.insideUnitCircle.normalized;
            c._offset += d * 38f;
            c._hurt = 1f;
            c._pointer.DOKill(true);
            c._pointer.DOPunchRotation(new Vector3(0f, 0f, 30f), 0.35f, 8, 0.6f).SetUpdate(true).SetLink(c.gameObject);
            c._crossRt.DOKill(true);
            c._crossRt.DOPunchScale(Vector3.one * 0.45f, 0.35f, 8, 0.6f).SetUpdate(true).SetLink(c.gameObject);
            UiFx.Burst(c._root, c.LocalTip(), FxKit.Danger, 30f, 6);
            WasHit?.Invoke(d);
        }

        // ------------------------------------------------------------------ art

        /// <summary>Classic arrow, gold with a lighter top, warm ink outline, drawn at runtime.</summary>
        private static Sprite Arrow
        {
            get
            {
                if (_arrow != null) return _arrow;
                // Outline polygon in pixels (y down), tip at Tip.
                Vector2[] poly =
                {
                    new Vector2(5, 5), new Vector2(5, 47), new Vector2(16, 37), new Vector2(25, 57),
                    new Vector2(33, 53), new Vector2(24, 34), new Vector2(39, 34)
                };
                var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[Px * Px];
                Color ink = FxKit.Ink;
                const int ss = 3;
                for (int y = 0; y < Px; y++)
                for (int x = 0; x < Px; x++)
                {
                    float fill = 0f, edge = 0f;
                    for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        Vector2 p = new Vector2(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss);
                        bool inside = Inside(poly, p);
                        float dist = EdgeDistance(poly, p);
                        if (inside && dist > 2.6f) fill++;
                        else if (inside || dist < 1.4f) edge++;
                    }
                    fill /= ss * ss;
                    edge /= ss * ss;
                    float t = Mathf.Clamp01((y - 5f) / 50f);
                    Color body = Color.Lerp(FxKit.Lighten(FxKit.Gold, 0.7f), new Color(0.92f, 0.6f, 0.2f), t);
                    Color c = body * fill + ink * edge;
                    c.a = Mathf.Clamp01(fill + edge);
                    if (c.a > 0f) { c.r /= c.a; c.g /= c.a; c.b /= c.a; }
                    px[(Px - 1 - y) * Px + x] = c;
                }
                tex.SetPixels(px);
                tex.Apply();
                _arrow = Sprite.Create(tex, new Rect(0, 0, Px, Px), new Vector2(0.5f, 0.5f), Px);
                return _arrow;
            }
        }

        /// <summary>
        /// Crosshair in the enemies' attack red (FxKit.Danger): a ring broken into four arcs, four
        /// ticks pointing in, a cream centre dot, all with the warm ink outline.
        /// </summary>
        private static Sprite Crosshair
        {
            get
            {
                if (_cross != null) return _cross;
                var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[Px * Px];
                Color ink = FxKit.Ink;
                Color red = FxKit.Danger;
                Color hot = FxKit.Lighten(FxKit.Danger, 0.35f);
                const int ss = 3;
                const float c = Px * 0.5f, ringR = 19f, ringW = 2.4f, outline = 1.7f;
                for (int y = 0; y < Px; y++)
                for (int x = 0; x < Px; x++)
                {
                    float fillRed = 0f, fillDot = 0f, edge = 0f;
                    for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        Vector2 p = new Vector2(x + (sx + 0.5f) / ss - c, y + (sy + 0.5f) / ss - c);
                        float r = p.magnitude;
                        // Ring with four gaps on the diagonals.
                        float ang = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 90f) - 45f); // 0 at diagonals
                        float ring = Mathf.Abs(r - ringR) - ringW;
                        ring = Mathf.Max(ring, (12f - ang) * 0.6f); // cut 24° gaps
                        // Ticks on the axes, from just outside the ring inwards.
                        float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
                        float tickH = Mathf.Max(ay - 1.6f, Mathf.Max(8f - ax, ax - 27f)); // horizontal ticks
                        float tickV = Mathf.Max(ax - 1.6f, Mathf.Max(8f - ay, ay - 27f));
                        float red_ = Mathf.Min(ring, Mathf.Min(tickH, tickV));
                        float dot = r - 2.6f;
                        float shape = Mathf.Min(red_, dot);
                        if (dot < 0f) fillDot++;
                        else if (red_ < 0f) fillRed++;
                        else if (shape < outline) edge++;
                    }
                    float n = ss * ss;
                    fillRed /= n; fillDot /= n; edge /= n;
                    float inner = Mathf.Clamp01(1f - (Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - 8f) / 20f);
                    Color body = Color.Lerp(red, hot, inner * 0.6f);
                    Color col = body * fillRed + FxKit.Cream * fillDot + ink * edge;
                    col.a = Mathf.Clamp01(fillRed + fillDot + edge);
                    if (col.a > 0f) { col.r /= col.a; col.g /= col.a; col.b /= col.a; }
                    px[y * Px + x] = col;
                }
                tex.SetPixels(px);
                tex.Apply();
                _cross = Sprite.Create(tex, new Rect(0, 0, Px, Px), new Vector2(0.5f, 0.5f), Px);
                return _cross;
            }
        }

        private static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        private static float EdgeDistance(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }
}
