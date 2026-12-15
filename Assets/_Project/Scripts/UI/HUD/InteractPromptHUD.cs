using DG.Tweening;
using Elevator.Core.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Hades-style info card for the focused interactable (shop offers): name, description and
    /// "[E] Buy  45 scrap", floating above the object. Grows with its text.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class InteractPromptHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform card;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text action;
        [SerializeField] private Vector2 screenOffset = new Vector2(0f, 24f);
        [SerializeField, Min(100f)] private float width = 460f;

        private CanvasGroup _group;
        private IInteractable _target;
        private Canvas _canvas;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _canvas = GetComponentInParent<Canvas>();
        }

        private void OnEnable()
        {
            InteractFocus.Changed += OnChanged;
            OnChanged(InteractFocus.Current);
        }

        private void OnDisable() => InteractFocus.Changed -= OnChanged;

        private void OnChanged(IInteractable target)
        {
            _target = target;
            _group.DOKill();
            DOTween.To(() => _group.alpha, a => _group.alpha = a, target != null ? 1f : 0f, 0.12f).SetTarget(_group).SetUpdate(true).SetLink(gameObject);
            if (target == null) return;
            Fill();
            if (card != null)
            {
                card.DOKill();
                card.localScale = Vector3.one * 0.9f;
                card.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            }
        }

        private void Fill()
        {
            if (_target == null) return;
            if (title != null) title.text = _target.PromptTitle;
            if (body != null)
            {
                body.text = _target.PromptBody;
                body.gameObject.SetActive(!string.IsNullOrEmpty(_target.PromptBody));
            }
            string key = KeyHints.Get("Interact", "E");
            if (action != null) action.text = $"<color=#D9B36A>{key}</color>  ·  {_target.PromptAction}";
            Layout();
        }

        /// <summary>Stack title / body / action and size the card to them.</summary>
        private void Layout()
        {
            if (card == null) return;
            const float pad = 18f, gap = 6f;
            float inner = width - pad * 2f;
            float y = -pad;
            foreach (TMP_Text t in new[] { title, body, action })
            {
                if (t == null || !t.gameObject.activeSelf) continue;
                RectTransform rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                float h = Mathf.Ceil(t.GetPreferredValues(t.text, inner, 0f).y);
                rt.sizeDelta = new Vector2(inner, h);
                rt.anchoredPosition = new Vector2(0f, y);
                y -= h + gap;
            }
            card.sizeDelta = new Vector2(width, -y - gap + pad);
        }

        private string _lastKey, _lastVerb;

        private void LateUpdate()
        {
            if (_target == null || card == null) return;
            if (_target is Object o && o == null)
            {
                OnChanged(null);
                return;
            }
            // Targets with no title want no card (puzzles that read on their own).
            bool show = !string.IsNullOrEmpty(_target.PromptTitle);
            if (card.gameObject.activeSelf != show)
            {
                card.gameObject.SetActive(show);
                if (show) Fill();
            }
            if (!show) return;
            if (action != null)
            {
                // Rebuilt only when the key or the action changes (no new string every frame).
                string key = KeyHints.Get("Interact", "E");
                string verb = _target.PromptAction;
                if (!ReferenceEquals(key, _lastKey) || verb != _lastVerb)
                {
                    _lastKey = key;
                    _lastVerb = verb;
                    action.text = $"<color=#D9B36A>{key}</color>  ·  {verb}";
                }
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector2 screen = (Vector2)cam.WorldToScreenPoint(_target.PromptAnchor) + screenOffset * (_canvas != null ? _canvas.scaleFactor : 1f);
            var parent = (RectTransform)card.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 local))
            {
                Rect r = parent.rect;
                float halfW = card.sizeDelta.x * 0.5f;
                local.x = Mathf.Clamp(local.x, r.xMin + halfW + 10f, r.xMax - halfW - 10f);
                local.y = Mathf.Clamp(local.y, r.yMin + 10f, r.yMax - card.sizeDelta.y - 10f);
                card.anchoredPosition = local;
            }
        }
    }
}
