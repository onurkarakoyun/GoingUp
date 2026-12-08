using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Localization;
using Elevator.Core.Settings;
using Elevator.Core.Timing;
using Elevator.Input;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Esc / Start pause menu: resume, settings (volumes + language) and back to the main menu.
    /// Freezes the game through GameTime. Without GameFlow (scene played directly) the menu
    /// button loads the main menu scene itself.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private GameObject settingsPage;
        [Tooltip("Optional: the plate drops in from the top like a hanging brass sign.")]
        [SerializeField] private RectTransform plate;

        [Header("Main Page")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button menuButton;
        [Tooltip("Floors only: abandon the floor and ride back to the hub.")]
        [SerializeField] private Button elevatorButton;

        [Header("Settings Page")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button languageButton;
        [SerializeField] private TMP_Text languageLabel;
        [SerializeField] private Button backButton;
        [Tooltip("Hades-style options (settings / controls / languages / credits). Replaces the small settings page when set.")]
        [SerializeField] private OptionsPanel options;

        [Header("Flow")]
        [Tooltip("Raised to go back to the main menu (GameFlow listens).")]
        [SerializeField] private VoidEventChannelSO homeRequested;
        [SerializeField] private VoidEventChannelSO elevatorRequested;
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private SoundCue openSound;
        [SerializeField] private SoundCue clickSound;

        private CanvasGroup _group;
        private bool _open;
        private Vector2 _plateRest;

        public bool IsOpen => _open;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (plate != null)
            {
                _plateRest = plate.anchoredPosition;
                UiShapes.InnerPlate(plate, new Vector4(52f, 18f, 44f, 70f)); // calm middle, painted rim kept
            }
            SetVisible(false, instant: true);
            if (resumeButton != null) resumeButton.onClick.AddListener(() => { clickSound.Play(); Close(); });
            if (settingsButton != null) settingsButton.onClick.AddListener(() => { clickSound.Play(); OpenSettings(); });
            if (options != null) options.Closed += () => { if (_open && plate != null) plate.gameObject.SetActive(true); };
            if (backButton != null) backButton.onClick.AddListener(() => { clickSound.Play(); ShowSettings(false); });
            if (menuButton != null) menuButton.onClick.AddListener(GoToMenu);
            if (elevatorButton != null) elevatorButton.onClick.AddListener(GoToElevator);
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            Bind(masterSlider, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            Bind(musicSlider, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            Bind(sfxSlider, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
            RefreshLanguage();
        }

        private static void Bind(Slider slider, float value, UnityEngine.Events.UnityAction<float> set)
        {
            if (slider == null) return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(set);
        }

        private void OnEnable()
        {
            if (input != null) input.PausePressed += Toggle;
            Loc.LanguageChanged += RefreshLanguage;
        }

        private void OnDisable()
        {
            if (input != null) input.PausePressed -= Toggle;
            Loc.LanguageChanged -= RefreshLanguage;
            if (_open)
            {
                _open = false;
                GameTime.Resume(this);
            }
        }

        private void OpenSettings()
        {
            if (options == null)
            {
                ShowSettings(true);
                return;
            }
            if (plate != null) plate.gameObject.SetActive(false);
            options.Open();
        }

        /// <summary>A sub-panel (the field manual) that takes Esc first; true = it handled the press.</summary>
        public System.Func<bool> EscOverride;

        /// <summary>The pause card (hidden while a sub-panel such as the field manual is up).</summary>
        public RectTransform Plate => plate;

        private void Toggle()
        {
            if (options != null && (options.IsOpen || options.ClosedFrame == Time.frameCount)) return; // options handle their own Esc
            if (_open && EscOverride != null && EscOverride()) return;
            if (_open)
            {
                if (settingsPage != null && settingsPage.activeSelf) ShowSettings(false);
                else Close();
                return;
            }
            if (GameTime.IsPaused) return; // another modal owns the pause
            Open();
        }

        public void Open()
        {
            if (_open) return;
            _open = true;
            GameTime.Pause(this);
            openSound.Play();
            ShowSettings(false);
            SetVisible(true, instant: false);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            GameTime.Resume(this);
            if (options != null && options.IsOpen) options.Close();
            if (plate != null) plate.gameObject.SetActive(true);
            SetVisible(false, instant: false);
        }

        private void ShowSettings(bool on)
        {
            if (mainPage != null) mainPage.SetActive(!on);
            if (settingsPage != null) settingsPage.SetActive(on);
        }

        private void ToggleLanguage()
        {
            clickSound.Play();
            GameSettings.Language = GameSettings.Language == GameLanguage.Turkish ? GameLanguage.English : GameLanguage.Turkish;
            RefreshLanguage();
        }

        private void RefreshLanguage()
        {
            if (languageLabel != null) languageLabel.text = GameSettings.Language == GameLanguage.Turkish ? "TÜRKÇE" : "ENGLISH";
        }

        private void GoToMenu()
        {
            clickSound.Play();
            Close();
            GameTime.ResetAll();
            if (homeRequested != null && homeRequested.HasListeners) homeRequested.Raise();
            else SceneManager.LoadScene(mainMenuScene);
        }

        private void GoToElevator()
        {
            clickSound.Play();
            Close();
            GameTime.ResetAll();
            if (elevatorRequested != null && elevatorRequested.HasListeners) elevatorRequested.Raise();
            else SceneManager.LoadScene(mainMenuScene);
        }

        private void SetVisible(bool visible, bool instant)
        {
            _group.interactable = visible;
            _group.blocksRaycasts = visible;
            _group.DOKill();
            if (instant) _group.alpha = visible ? 1f : 0f;
            else _group.DOFadeCompat(visible ? 1f : 0f, 0.15f);
            if (plate == null || instant) return;
            plate.DOKill();
            Vector2 up = _plateRest + new Vector2(0f, 700f);
            if (visible) plate.anchoredPosition = up;
            DOTween.To(() => plate.anchoredPosition, p => plate.anchoredPosition = p, visible ? _plateRest : up, visible ? 0.45f : 0.2f)
                .SetEase(visible ? Ease.OutBack : Ease.InQuad).SetUpdate(true).SetTarget(plate).SetLink(gameObject);
        }
    }
}
