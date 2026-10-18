using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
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
                b.GetComponentInChildren<TMP_Text>().text = choices[i];
                b.onClick.AddListener(() => Choose(index));
                b.transform.localScale = Vector3.one * 0.9f;
                b.transform.DOScale(1f, 0.15f).SetDelay(0.05f * i).SetEase(Ease.OutBack).SetLink(b.gameObject);
                _choiceButtons.Add(b);
            }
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

        private void Open(string speaker, Sprite face)
        {
            if (speakerLabel != null) speakerLabel.text = speaker;
            if (portrait != null && face != null) portrait.sprite = face;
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
        }
    }
}
