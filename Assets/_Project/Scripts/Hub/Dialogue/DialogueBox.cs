using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Feel;
using Elevator.Core.Interaction;
using Elevator.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.Hub
{
    /// <summary>
    /// Bottom-of-screen dialogue box: speaker portrait + name, typewriter text, and a list of
    /// choices. Say() waits for a click (first click finishes the line, second continues);
    /// Ask() shows choice buttons. While open, in-world clicks are locked.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class DialogueBox : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text body;
        [SerializeField] private GameObject continueMark;
        [SerializeField] private RectTransform choicesRoot;
        [SerializeField] private Button choiceTemplate;

        [Header("Feel")]
        [SerializeField, Min(1f)] private float charsPerSecond = 45f;
        [SerializeField] private SoundCue blipSound;
        [SerializeField, Min(1)] private int blipEvery = 3;
        [SerializeField] private SoundCue choiceSound;

        private readonly List<Button> _choiceButtons = new List<Button>();
        private CanvasGroup _group;
        private Action _onContinue;
        private Action<int> _onChoice;
        private float _visible;
        private int _total;
        private int _lastBlip;
        private bool _typing;
        private bool _open;
        private float _openedAt;
        private Vector2 _panelRest;

        public bool IsOpen => _open;

        /// <summary>Fires each time a new line starts (speaker animation hook).</summary>
        public event Action LineStarted;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = _group.interactable = false;
            if (choiceTemplate != null) choiceTemplate.gameObject.SetActive(false);
            if (continueMark != null) continueMark.SetActive(false);
            if (panel != null) _panelRest = panel.anchoredPosition;
            Restyle();
        }

        // ------------------------------------------------------------------ look

        private RectTransform _portraitFrame;

        /// <summary>
        /// Dresses the box up in code (the hub scene is hand-made and not rebuilt): a plum portrait
        /// niche with a soft violet light behind the speaker, a gold rule under the name, and the
        /// answers in their own darker column with a gold divider, as numbered rows.
        /// </summary>
        private void Restyle()
        {
            if (portrait != null)
            {
                Transform mask = portrait.transform.parent;
                _portraitFrame = mask != null ? mask.parent as RectTransform : null;
                if (_portraitFrame != null)
                {
                    var frameImg = _portraitFrame.GetComponent<Image>();
                    if (frameImg != null) frameImg.color = new Color(0.17f, 0.1f, 0.17f, 1f);
                    // Violet light rising behind the speaker.
                    Image glow = NewImage(mask, "Portre_Işığı", FxKit.Glow, FxKit.Alpha(FxKit.Violet, 0.45f));
                    glow.transform.SetAsFirstSibling();
                    RectTransform grt = glow.rectTransform;
                    grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0f);
                    grt.sizeDelta = new Vector2(360f, 360f);
                    grt.anchoredPosition = new Vector2(0f, 60f);
                    // Ink rim.
                    var outline = _portraitFrame.gameObject.GetComponent<Outline>();
                    if (outline == null) outline = _portraitFrame.gameObject.AddComponent<Outline>();
                    outline.effectColor = FxKit.Alpha(FxKit.Gold, 0.45f);
                    outline.effectDistance = new Vector2(2f, -2f);
                }
            }

            if (speakerLabel != null)
            {
                Image rule = NewImage(speakerLabel.transform.parent, "İsim_Çizgisi", null, FxKit.Alpha(FxKit.Gold, 0.55f));
                RectTransform srt = speakerLabel.rectTransform, rrt = rule.rectTransform;
                rrt.anchorMin = rrt.anchorMax = srt.anchorMin;
                rrt.pivot = new Vector2(0f, 0.5f);
                rrt.sizeDelta = new Vector2(240f, 2f);
                rrt.anchoredPosition = new Vector2(srt.anchoredPosition.x - srt.sizeDelta.x * srt.pivot.x, srt.anchoredPosition.y - srt.sizeDelta.y * srt.pivot.y - 4f);
                speakerLabel.characterSpacing = 4f;
            }

            if (choicesRoot != null)
            {
                // Darker column behind the answers, a gold divider on its left edge.
                Image column = NewImage(choicesRoot.parent, "Seçenek_Sütunu", null, new Color(0f, 0f, 0f, 0.28f));
                column.transform.SetSiblingIndex(choicesRoot.GetSiblingIndex());
                RectTransform crt = column.rectTransform;
                crt.anchorMin = choicesRoot.anchorMin; crt.anchorMax = choicesRoot.anchorMax;
                crt.pivot = choicesRoot.pivot;
                crt.anchoredPosition = choicesRoot.anchoredPosition + new Vector2(10f, 0f);
                crt.sizeDelta = choicesRoot.sizeDelta + new Vector2(30f, 10f);
                Image divider = NewImage(column.transform, "Ayraç", FxKit.Glow, FxKit.Alpha(FxKit.Gold, 0.6f));
                RectTransform drt = divider.rectTransform;
                drt.anchorMin = new Vector2(0f, 0.1f); drt.anchorMax = new Vector2(0f, 0.9f);
                drt.sizeDelta = new Vector2(3f, 0f);
                drt.anchoredPosition = Vector2.zero;
                _column = column;
                column.gameObject.SetActive(false);

                var layout = choicesRoot.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    layout.childAlignment = TextAnchor.MiddleLeft;
                    layout.spacing = 4f;
                    layout.padding = new RectOffset(14, 6, 0, 0);
                    layout.childControlWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandWidth = true;
                    layout.childForceExpandHeight = false;
                }
            }
        }

        private Image _column;

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private void OnEnable()
        {
            if (input != null) input.PrimaryClicked += OnClick;
        }

        private void OnDisable()
        {
            if (input != null) input.PrimaryClicked -= OnClick;
            if (_open) WorldInteraction.Unlock(this);
        }

        // ------------------------------------------------------------------ API

        public void Say(string speaker, Sprite face, string text, Action onContinue)
        {
            Open(speaker, face);
            ClearChoices();
            _onChoice = null;
            _onContinue = onContinue;
            StartTyping(text);
        }

        public void Ask(string speaker, Sprite face, string text, IList<string> choices, Action<int> onChoice)
        {
            Open(speaker, face);
            ClearChoices();
            _onContinue = null;
            _onChoice = onChoice;
            StartTyping(text);
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                Button b = Instantiate(choiceTemplate, choicesRoot);
                b.gameObject.SetActive(true);
                TMP_Text label = b.GetComponentInChildren<TMP_Text>();
                label.text = choices[i];
                // Plain text button in the scene -> numbered row (its own hover replaces the text juice).
                foreach (var juice in b.GetComponents<MonoBehaviour>())
                    if (juice != null && juice.GetType().Name == "TextButtonJuice") Destroy(juice);
                b.gameObject.AddComponent<DialogueChoiceRow>().Setup(i, label);
                b.onClick.AddListener(() => Choose(index));
                // Rows slide in from the right one after another.
                var cg = b.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                DOTween.To(() => cg.alpha, a => cg.alpha = a, 1f, 0.18f).SetDelay(0.06f * i).SetLink(b.gameObject);
                _choiceButtons.Add(b);
            }
            if (_column != null) _column.gameObject.SetActive(choices.Count > 0);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            _onContinue = null;
            _onChoice = null;
            ClearChoices();
            WorldInteraction.Unlock(this);
            _group.blocksRaycasts = _group.interactable = false;
            _group.DOKill();
            DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, 0.15f).SetTarget(_group).SetLink(gameObject);
        }

        // ------------------------------------------------------------------ internals

        private Vector2 _portraitRest = new Vector2(float.NaN, 0f);

        /// <summary>
        /// Centres the speaker's head in the frame. The painted figure does not sit in the middle
        /// of its sprite, so the head is found from the sprite's tight outline (its top fifth;
        /// works on packed sprites, no pixel reads) and the image is slid to put it in the centre.
        /// </summary>
        private void FitPortrait(Sprite face)
        {
            RectTransform rt = portrait.rectTransform;
            if (float.IsNaN(_portraitRest.x)) _portraitRest = rt.anchoredPosition;
            Vector2[] v = face.vertices;
            if (v == null || v.Length == 0) { rt.anchoredPosition = _portraitRest; return; }
            Bounds b = face.bounds;
            float top = b.max.y - b.size.y * 0.2f, x0 = float.MaxValue, x1 = float.MinValue;
            foreach (Vector2 p in v)
            {
                if (p.y < top) continue;
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
            }
            if (x1 < x0) { rt.anchoredPosition = _portraitRest; return; }
            // Offset of the head from the sprite's middle, as a share of its width, in UI pixels.
            float off = ((x0 + x1) * 0.5f - b.center.x) / Mathf.Max(0.0001f, b.size.x);
            float shown = rt.rect.width;
            if (portrait.preserveAspect)
                shown = Mathf.Min(rt.rect.width, rt.rect.height * b.size.x / Mathf.Max(0.0001f, b.size.y));
            rt.anchoredPosition = _portraitRest + new Vector2(-off * shown, 0f);
        }

        private void Open(string speaker, Sprite face)
        {
            if (speakerLabel != null) speakerLabel.text = speaker;
            if (portrait != null && face != null) { portrait.sprite = face; FitPortrait(face); }
            if (_open) return;
            _open = true;
            _openedAt = Time.unscaledTime;
            WorldInteraction.Lock(this);
            _group.blocksRaycasts = _group.interactable = true;
            _group.DOKill();
            DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.2f).SetTarget(_group).SetLink(gameObject);
            if (panel != null)
            {
                panel.DOKill();
                panel.anchoredPosition = _panelRest + new Vector2(0f, -40f);
                DOTween.To(() => panel.anchoredPosition, p => panel.anchoredPosition = p, _panelRest, 0.25f)
                    .SetEase(Ease.OutBack).SetTarget(panel).SetLink(gameObject);
            }
        }

        private void StartTyping(string text)
        {
            body.text = text;
            body.ForceMeshUpdate();
            _total = body.textInfo.characterCount;
            _visible = 0f;
            _lastBlip = 0;
            _openedAt = Time.unscaledTime; // the click that led here must not skip the new line
            body.maxVisibleCharacters = 0;
            _typing = true;
            if (continueMark != null) continueMark.SetActive(false);
            LineStarted?.Invoke();
        }

        private void Update()
        {
            if (!_open || !_typing) return;
            _visible += charsPerSecond * Time.unscaledDeltaTime;
            int shown = Mathf.Min(_total, Mathf.FloorToInt(_visible));
            body.maxVisibleCharacters = shown;
            if (shown - _lastBlip >= blipEvery)
            {
                _lastBlip = shown;
                blipSound.Play();
            }
            if (shown >= _total) FinishTyping();
        }

        private void FinishTyping()
        {
            _typing = false;
            body.maxVisibleCharacters = _total;
            if (continueMark != null) continueMark.SetActive(_onContinue != null);
            foreach (Button b in _choiceButtons) b.interactable = true;
        }

        private void OnClick()
        {
            if (!_open || Time.unscaledTime - _openedAt < 0.15f) return; // ignore the click that opened us
            if (_typing)
            {
                FinishTyping();
                return;
            }
            if (_onContinue == null) return; // waiting on a choice button
            Action next = _onContinue;
            _onContinue = null;
            next();
        }

        private void Choose(int index)
        {
            if (_onChoice == null) return;
            if (_typing) FinishTyping();
            choiceSound.Play();
            Action<int> callback = _onChoice;
            _onChoice = null;
            callback(index);
        }

        private void ClearChoices()
        {
            foreach (Button b in _choiceButtons) if (b != null) Destroy(b.gameObject);
            _choiceButtons.Clear();
            if (_column != null) _column.gameObject.SetActive(false);
        }
    }
}
