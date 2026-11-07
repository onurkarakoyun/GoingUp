using System.Collections.Generic;
using Elevator.Core.Timing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>A selectable that draws its own focus highlight (the keeper's frame skips it).</summary>
    public interface IFocusVisual { }

    /// <summary>
    /// Keeps menus usable on a gamepad / arrow keys without wiring every screen:
    /// on a navigation press, if nothing valid is selected (or a newer panel opened on top),
    /// the top-left control of the top-most open panel gets focus. A frame eases onto the
    /// focused control. Mouse movement hides the frame but never clears focus.
    /// On a floor it only acts while the game is paused or gameplay input is off, so the gamepad's
    /// gameplay buttons can never press a HUD button by accident.
    /// </summary>
    public sealed class UiFocusKeeper : MonoBehaviour
    {
        private const float RescanSeconds = 0.1f;
        private const float Thickness = 3f; // at 1080p
        private const float Pad = 6f;
        private static readonly Color FrameColor = new Color(1f, 0.72f, 0.3f, 0.95f);

        private readonly List<CanvasGroup> _groups = new List<CanvasGroup>();
        private readonly RectTransform[] _edges = new RectTransform[4];
        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform _frame;
        private Rect _shown;
        private GameObject _framed;
        private bool _navMode;
        private bool _allowed;
        private float _nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("[UiFocusKeeper]");
            DontDestroyOnLoad(go);
            go.AddComponent<UiFocusKeeper>();
        }

        private void Awake() => BuildFrame();

        private void Update()
        {
            ReadDevice();
            EventSystem es = EventSystem.current;
            if (es != null && _navMode && Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + RescanSeconds;
                _allowed = FocusAllowed();
                if (_allowed) Refocus(es);
            }

            UpdateFrame(es != null && _navMode && _allowed ? es.currentSelectedGameObject : null);
        }

        // Focus the best control when nothing usable is selected or a newer panel opened on top.
        private void Refocus(EventSystem es)
        {
            Selectable best = BestCandidate(out long bestLayer);
            GameObject current = es.currentSelectedGameObject;
            if (best != null && (!IsUsable(current, out long currentLayer) || bestLayer > currentLayer))
                es.SetSelectedGameObject(best.gameObject);
        }

        // ------------------------------------------------------------------ input mode

        private void ReadDevice()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                                pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                                pad.buttonSouth.wasPressedThisFrame || pad.leftStick.ReadValue().sqrMagnitude > 0.25f))
            {
                SetNav(true);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                               kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                               kb.tabKey.wasPressedThisFrame))
            {
                SetNav(true);
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame))
                SetNav(false);
        }

        private void SetNav(bool on)
        {
            if (on && !_navMode) _nextScan = 0f; // react on the very press that switched modes
            _navMode = on;
        }

        private static readonly List<InputAction> Enabled = new List<InputAction>();

        // Menu and hub (no tagged player) always; on a floor only while paused or gameplay input is off.
        private static bool FocusAllowed()
        {
            if (GameTime.IsPaused || GameObject.FindGameObjectWithTag("Player") == null) return true;
            Enabled.Clear();
            InputSystem.ListEnabledActions(Enabled);
            foreach (InputAction a in Enabled)
                if (a.actionMap != null && a.actionMap.name == "Gameplay") return false;
            return true;
        }

        // ------------------------------------------------------------------ candidates

        private Selectable BestCandidate(out long bestLayer)
        {
            Selectable best = null;
            bestLayer = long.MinValue;
            Vector2 bestPos = default;
            foreach (Selectable s in Selectable.allSelectablesArray)
            {
                if (!IsUsable(s, out long layer, out Vector2 pos)) continue;
                // Top-most panel first, then top row, then leftmost.
                bool better = best == null || layer > bestLayer ||
                              (layer == bestLayer && (pos.y > bestPos.y + 1f || (Mathf.Abs(pos.y - bestPos.y) <= 1f && pos.x < bestPos.x)));
                if (!better) continue;
                best = s;
                bestLayer = layer;
                bestPos = pos;
            }
            return best;
        }

        private bool IsUsable(GameObject go, out long layer)
        {
            layer = long.MinValue;
            return go != null && go.TryGetComponent(out Selectable s) && IsUsable(s, out layer, out _);
        }

        private bool IsUsable(Selectable s, out long layer, out Vector2 screenPos)
        {
            layer = long.MinValue;
            screenPos = default;
            if (s == null || !s.isActiveAndEnabled || !s.IsInteractable() || s.navigation.mode == Navigation.Mode.None) return false;

            _groups.Clear();
            s.GetComponentsInParent(false, _groups);
            foreach (CanvasGroup g in _groups)
            {
                if (g.alpha < 0.05f) return false;
                if (g.ignoreParentGroups) break;
            }

            Canvas canvas = s.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            Canvas root = canvas.rootCanvas;
            int order = canvas.overrideSorting ? canvas.sortingOrder : root.sortingOrder;
            // Panels drawn later (higher sibling under the root canvas) sit on top of earlier ones.
            Transform t = s.transform;
            while (t.parent != null && t.parent != root.transform) t = t.parent;
            int overlay = root.renderMode == RenderMode.ScreenSpaceOverlay ? 1 : 0;
            layer = ((long)overlay << 40) | ((long)(order + 32768) << 16) | (long)t.GetSiblingIndex();

            screenPos = ScreenRect(s.transform as RectTransform, root).center;
            return true;
        }

        private Rect ScreenRect(RectTransform rt, Canvas root)
        {
            if (rt == null) return default;
            rt.GetWorldCorners(_corners);
            Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, _corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, _corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        // ------------------------------------------------------------------ focus frame

        private void BuildFrame()
        {
            var canvasGo = new GameObject("FocusFrameCanvas", typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            _frame = new GameObject("Frame", typeof(RectTransform)).GetComponent<RectTransform>();
            _frame.SetParent(canvasGo.transform, false);
            _frame.anchorMin = _frame.anchorMax = _frame.pivot = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                edge.transform.SetParent(_frame, false);
                var img = edge.GetComponent<Image>();
                img.color = FrameColor;
                img.raycastTarget = false;
                _edges[i] = (RectTransform)edge.transform;
            }
            // bottom, top, left, right
            SetEdge(0, new Vector2(0f, 0f), new Vector2(1f, 0f));
            SetEdge(1, new Vector2(0f, 1f), new Vector2(1f, 1f));
            SetEdge(2, new Vector2(0f, 0f), new Vector2(0f, 1f));
            SetEdge(3, new Vector2(1f, 0f), new Vector2(1f, 1f));
            _frame.gameObject.SetActive(false);
        }

        private void SetEdge(int i, Vector2 min, Vector2 max)
        {
            RectTransform e = _edges[i];
            e.anchorMin = min;
            e.anchorMax = max;
            e.pivot = new Vector2(min.x == max.x ? (min.x == 0f ? 1f : 0f) : 0.5f, min.y == max.y ? (min.y == 0f ? 1f : 0f) : 0.5f);
            e.anchoredPosition = Vector2.zero;
        }

        private void UpdateFrame(GameObject selected)
        {
            bool show = selected != null && selected.activeInHierarchy && !selected.TryGetComponent(out IFocusVisual _)
                        && selected.transform is RectTransform;
            Canvas root = show ? selected.GetComponentInParent<Canvas>()?.rootCanvas : null;
            if (root == null)
            {
                if (_frame.gameObject.activeSelf) _frame.gameObject.SetActive(false);
                _framed = null;
                return;
            }

            float scale = Screen.height / 1080f;
            Rect target = ScreenRect((RectTransform)selected.transform, root);
            float pad = Pad * scale;
            target = Rect.MinMaxRect(target.xMin - pad, target.yMin - pad, target.xMax + pad, target.yMax + pad);

            if (selected != _framed)
            {
                // Pop: start a little wider on a fresh frame, or glide from the last control.
                if (!_frame.gameObject.activeSelf)
                {
                    float grow = 14f * scale;
                    _shown = Rect.MinMaxRect(target.xMin - grow, target.yMin - grow, target.xMax + grow, target.yMax + grow);
                    _frame.gameObject.SetActive(true);
                }
                _framed = selected;
            }

            // Exponential ease-out toward the target (frame-rate independent, works while paused).
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 22f);
            _shown = Rect.MinMaxRect(
                Mathf.Lerp(_shown.xMin, target.xMin, k), Mathf.Lerp(_shown.yMin, target.yMin, k),
                Mathf.Lerp(_shown.xMax, target.xMax, k), Mathf.Lerp(_shown.yMax, target.yMax, k));

            // Overlay canvas without a scaler: one unit = one pixel.
            _frame.anchoredPosition = _shown.position;
            _frame.sizeDelta = _shown.size;
            float th = Mathf.Max(2f, Thickness * scale);
            _edges[0].sizeDelta = _edges[1].sizeDelta = new Vector2(th * 2f, th);
            _edges[2].sizeDelta = _edges[3].sizeDelta = new Vector2(th, th * 2f);
        }
    }
}
