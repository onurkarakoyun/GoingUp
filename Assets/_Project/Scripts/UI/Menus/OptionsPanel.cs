using System;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.Core.Settings;
using Elevator.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Hades-style OPTIONS plate: a short list (Settings, Controls, Languages) that swaps
    /// to a sub page on the same plate. Used by the main menu and the pause menu.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class OptionsPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform plate;
        [SerializeField] private TMP_Text header;

        [Header("Pages")]
        [SerializeField] private GameObject listPage;
        [SerializeField] private GameObject settingsPage;
        [SerializeField] private GameObject controlsPage;
        [SerializeField] private GameObject languagesPage;
        [SerializeField] private GameObject creditsPage;

        [Header("List")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button languagesButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button closeButton;

        [Header("Settings")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [Tooltip("Screen shake strength (accessibility). Built from the SFX row at runtime when left empty.")]
        [SerializeField] private Slider shakeSlider;

        [Header("Controls")]
        [SerializeField] private InputReaderSO input;
        [SerializeField] private RebindRow[] rebindRows = new RebindRow[0];
        [SerializeField] private Button resetBindingsButton;

        [Header("Languages")]
        [SerializeField] private Button turkishButton;
        [SerializeField] private Button englishButton;
        [SerializeField] private Color selectedColor = new Color(0.85f, 0.47f, 0.14f);
        [SerializeField] private Color idleColor = new Color(0.25f, 0.2f, 0.17f);

        [Header("Sub page back")]
        [SerializeField] private Button backButton;

        [SerializeField] private SoundCue clickSound;

        private CanvasGroup _group;
        private GameObject _page;
        private bool _open;
        private readonly System.Collections.Generic.Dictionary<RectTransform, Vector2> _pageRest =
            new System.Collections.Generic.Dictionary<RectTransform, Vector2>();

        /// <summary>The whole panel closed (owner re-enables its own buttons).</summary>
        public event Action Closed;

        public bool IsOpen => _open;

        /// <summary>Frame the panel last closed (owners ignore the same Esc press).</summary>
        public int ClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            Hide(instant: true);
            Bind(settingsButton, () => ShowPage(settingsPage, "ui.options.settings", "SETTINGS"));
            Bind(controlsButton, () => ShowPage(controlsPage, "ui.options.controls", "CONTROLS"));
            Bind(languagesButton, () => ShowPage(languagesPage, "ui.options.languages", "LANGUAGES"));
            // Credits tab removed: the button and its page stay in the scenes but are never shown.
            if (creditsButton != null) creditsButton.gameObject.SetActive(false);
            if (creditsPage != null) creditsPage.SetActive(false);
            Bind(closeButton, Close);
            Bind(backButton, Back);
            Bind(resetBindingsButton, () =>
            {
                if (input != null) input.ResetBindings();
                foreach (RebindRow r in rebindRows) if (r != null) r.Refresh();
            });
            Bind(turkishButton, () => { GameSettings.Language = GameLanguage.Turkish; SyncLanguage(); });
            Bind(englishButton, () => { GameSettings.Language = GameLanguage.English; SyncLanguage(); });
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);
            if (shakeSlider == null) shakeSlider = CloneSliderRow(sfxSlider, "Shake", "ui.settings.shake", "SCREEN SHAKE");
            if (shakeSlider != null) shakeSlider.onValueChanged.AddListener(v => GameSettings.ScreenShake = v);
            foreach (RebindRow r in rebindRows) if (r != null) r.Init(input, clickSound);
            if (input != null) input.BindingsChanged += RefreshRows; // a swap moves another row's key too
        }

        private void OnDestroy()
        {
            if (input != null) input.BindingsChanged -= RefreshRows;
        }

        // Scenes baked before the shake option existed: copy the SFX label + slider one row lower.
        private static Slider CloneSliderRow(Slider source, string name, string key, string fallback)
        {
            if (source == null) return null;
            Transform parent = source.transform.parent;
            Transform label = parent.Find(source.name + "_Label");
            const float rowStep = -80f;

            Slider slider = Instantiate(source, parent);
            slider.name = name;
            slider.onValueChanged.RemoveAllListeners();
            ((RectTransform)slider.transform).anchoredPosition += new Vector2(0f, rowStep);
            if (label == null) return slider;

            Transform copy = Instantiate(label, parent);
            copy.name = name + "_Label";
            ((RectTransform)copy).anchoredPosition += new Vector2(0f, rowStep);
            if (copy.TryGetComponent(out LocalizedText loc)) loc.Key = key;
            else if (copy.TryGetComponent(out TMP_Text text)) text.text = Loc.Get(key, fallback);
            return slider;
        }

        private void RefreshRows()
        {
            foreach (RebindRow r in rebindRows) if (r != null) r.Refresh();
        }

        private void Bind(Button b, Action action)
        {
            if (b == null) return;
            b.onClick.AddListener(() =>
            {
                clickSound.Play();
                action();
            });
        }

        private void Update()
        {
            if (!_open) return;
            // Esc / gamepad B: one level up (not while a key is being captured).
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (back && !RebindRow.Listening)
            {
                if (_page == listPage) Close();
                else Back();
            }
        }

        // ------------------------------------------------------------------ open / close

        public void Open()
        {
            gameObject.SetActive(true);
            _open = true;
            ShowPage(listPage, "ui.options.title", "OPTIONS");
            _group.DOKill();
            _group.alpha = 0f;
            _group.interactable = _group.blocksRaycasts = true;
            DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.2f).SetUpdate(true).SetTarget(_group).SetLink(gameObject);
            if (plate != null)
            {
                plate.DOKill();
                plate.localScale = Vector3.one * 0.9f;
                plate.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            }
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            _page = null; // the next Open animates the list in again
            ClosedFrame = Time.frameCount;
            _group.interactable = _group.blocksRaycasts = false;
            _group.DOKill();
            DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, 0.15f).SetUpdate(true).SetTarget(_group).SetLink(gameObject)
                .OnComplete(() =>
                {
                    gameObject.SetActive(false);
                    Closed?.Invoke();
                });
        }

        private void Hide(bool instant)
        {
            _open = false;
            _group.alpha = 0f;
            _group.interactable = _group.blocksRaycasts = false;
            if (instant) gameObject.SetActive(false);
        }

        private void Back() => ShowPage(listPage, "ui.options.title", "OPTIONS");

        private void ShowPage(GameObject page, string key, string fallback)
        {
            bool swap = _page != page;
            foreach (GameObject p in new[] { listPage, settingsPage, controlsPage, languagesPage, creditsPage })
                if (p != null) p.SetActive(p == page);
            _page = page;
            if (swap) AnimatePage(page);
            if (header != null) header.text = Loc.Get(key, fallback);
            if (backButton != null) backButton.gameObject.SetActive(page != listPage);
            if (page == settingsPage) SyncSliders();
            if (page == languagesPage) SyncLanguage();
            if (page == controlsPage) foreach (RebindRow r in rebindRows) if (r != null) r.Refresh();
        }

        // A new page rises into place and its rows follow one after another, like cards dealt
        // on the phone plate (unscaled: the pause menu opens this too).
        private void AnimatePage(GameObject page)
        {
            if (page == null) return;
            var group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.AddComponent<CanvasGroup>();
            var rt = (RectTransform)page.transform;
            if (!_pageRest.ContainsKey(rt)) _pageRest[rt] = rt.anchoredPosition;
            Vector2 rest = _pageRest[rt];

            DOTween.Kill(group);
            DOTween.Kill(rt);
            group.alpha = 0f;
            rt.anchoredPosition = rest + new Vector2(0f, -28f);
            DOTween.To(() => group.alpha, a => group.alpha = a, 1f, 0.18f).SetTarget(group).SetUpdate(true).SetLink(gameObject);
            DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, rest, 0.26f).SetEase(Ease.OutCubic)
                .SetTarget(rt).SetUpdate(true).SetLink(gameObject);

            int i = 0;
            foreach (Transform row in page.transform)
            {
                if (!row.gameObject.activeSelf || row.GetComponent<Selectable>() == null) continue;
                row.DOKill(complete: true);
                row.localScale = new Vector3(0.92f, 0.92f, 1f);
                row.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetDelay(0.03f * i++).SetUpdate(true).SetLink(row.gameObject);
            }
            if (header != null)
            {
                header.transform.DOKill(complete: true);
                header.transform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
            }
        }

        private void SyncSliders()
        {
            masterSlider?.SetValueWithoutNotify(GameSettings.MasterVolume);
            musicSlider?.SetValueWithoutNotify(GameSettings.MusicVolume);
            sfxSlider?.SetValueWithoutNotify(GameSettings.SfxVolume);
            shakeSlider?.SetValueWithoutNotify(GameSettings.ScreenShake);
        }

        private void SyncLanguage()
        {
            bool tr = GameSettings.Language == GameLanguage.Turkish;
            if (turkishButton != null) turkishButton.image.color = tr ? selectedColor : idleColor;
            if (englishButton != null) englishButton.image.color = tr ? idleColor : selectedColor;
            if (header != null && _page == languagesPage) header.text = Loc.Get("ui.options.languages", "LANGUAGES");
        }
    }
}
