using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Core.Save;
using Elevator.Core.Settings;
using Elevator.Menu.Compendium;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Elevator.Menu
{
    /// <summary>
    /// Interactive main menu. Every button locks all buttons, then plays a DOTween sequence
    /// on the world layers (doors, cabin, operator lever, lights, camera) before handing off
    /// to GameFlow through channels. Layers are plain sprites so real art can be dropped in.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Buttons (top to bottom)")]
        [SerializeField] private MenuButtonView playButton;
        [SerializeField] private MenuButtonView continueButton;
        [SerializeField] private MenuButtonView archiveButton;
        [SerializeField] private MenuButtonView settingsButton;
        [SerializeField] private MenuButtonView quitButton;

        [Header("UI")]
        [SerializeField] private RectTransform controlPanel;
        [SerializeField] private CanvasGroup controlPanelGroup;
        [SerializeField] private Image blackout;

        [Header("Settings Plate")]
        [SerializeField] private RectTransform settingsPlate;
        [SerializeField] private Vector2 settingsHiddenPos = new Vector2(0f, 900f);
        [SerializeField] private Vector2 settingsShownPos = new Vector2(0f, -150f);
        [SerializeField] private float panelHiddenOffsetX = -760f;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button languageTr;
        [SerializeField] private Button languageEn;
        [SerializeField] private Button backButton;
        [SerializeField] private Color languageSelected = new Color(0.85f, 0.47f, 0.14f);
        [SerializeField] private Color languageIdle = new Color(0.25f, 0.2f, 0.17f);

        [Header("Archive")]
        [SerializeField] private CompendiumPanel compendium;

        [Header("World Layers")]
        [SerializeField] private Camera menuCamera;
        [SerializeField] private Transform leftGrateDoor;
        [SerializeField] private Transform rightGrateDoor;
        [Tooltip("Door X offset from its closed position when fully open (positive = outward).")]
        [SerializeField] private float doorOpenOffset = 2.3f;
        [Tooltip("Door X offset at menu start (the half-open look of the key art).")]
        [SerializeField] private float doorIdleOffset = 1.6f;
        [SerializeField] private Transform elevatorCabinRoot;
        [SerializeField] private Transform operatorLever;
        [Tooltip("Optional rigged operator: waves on open, pulls the lever with the buttons.")]
        [SerializeField] private Elevator.Core.Puppets.OperatorPuppet operatorPuppet;
        [SerializeField] private MenuLight cageLight;
        [SerializeField] private MenuLight mirrorGlow;
        [SerializeField] private Transform zoomTarget;

        [Header("Flow")]
        [SerializeField] private SaveServiceSO saveService;
        [SerializeField] private VoidEventChannelSO playRequested;
        [SerializeField] private VoidEventChannelSO continueRequested;
        [Header("Audio")]
        [SerializeField] private SoundCue uiClickSound;
        [SerializeField] private SoundCue dingSound;
        [SerializeField] private SoundCue grateDoorSound;
        [SerializeField] private SoundCue rumbleSound;
        [SerializeField] private SoundCue powerDownSound;

        [Tooltip("Loaded when the menu was played without GameFlow (scene opened directly in the editor).")]
        [SerializeField] private string bootstrapScene = "Bootstrap";

        private readonly List<MenuButtonView> _buttons = new List<MenuButtonView>();
        private Vector3 _leftClosed, _rightClosed, _cabinRest, _cameraRest;
        private float _orthoRest, _leverRest;
        private Vector2 _panelRest;
        private bool _busy;

        private void Awake()
        {
            if (menuCamera == null) menuCamera = Camera.main;
            _buttons.AddRange(new[] { playButton, continueButton, archiveButton, settingsButton, quitButton });

            _leftClosed = leftGrateDoor.position;
            _rightClosed = rightGrateDoor.position;
            leftGrateDoor.position = _leftClosed + Vector3.left * doorIdleOffset;
            rightGrateDoor.position = _rightClosed + Vector3.right * doorIdleOffset;

            _cabinRest = elevatorCabinRoot.position;
            _cameraRest = menuCamera.transform.position;
            _orthoRest = menuCamera.orthographicSize;
            _leverRest = operatorLever.localEulerAngles.z;
            _panelRest = controlPanel.anchoredPosition;
            settingsPlate.anchoredPosition = settingsHiddenPos;
            settingsPlate.gameObject.SetActive(false);
            if (blackout != null) blackout.color = new Color(0f, 0f, 0f, 0f);

            playButton.Button.onClick.AddListener(OnPlay);
            continueButton.Button.onClick.AddListener(OnContinue);
            archiveButton.Button.onClick.AddListener(OnArchive);
            settingsButton.Button.onClick.AddListener(OnSettings);
            quitButton.Button.onClick.AddListener(OnQuit);
            backButton.onClick.AddListener(OnSettingsBack);
            if (compendium != null) compendium.BackRequested += OnArchiveBack;

            InitSettingsControls();
        }

        private void Start()
        {
            Elevator.Core.Timing.GameTime.ResetAll();
            RefreshAvailability();
            if (operatorPuppet != null) DOVirtual.DelayedCall(1.2f, operatorPuppet.Wave).SetLink(gameObject);
        }

        private void RefreshAvailability()
        {
            playButton.SetAvailable(true);
            archiveButton.SetAvailable(compendium != null);
            settingsButton.SetAvailable(true);
            quitButton.SetAvailable(true);
            continueButton.SetAvailable(saveService != null && saveService.HasSave);
            settingsButton.SetAvailable(true);
            quitButton.SetAvailable(true);
        }

        private void LockButtons()
        {
            _busy = true;
            foreach (MenuButtonView b in _buttons) b.Button.interactable = false;
        }

        // ================================================================ PLAY

        private void OnPlay()
        {
            if (_busy) return;
            LockButtons();

            Vector3 focus = zoomTarget != null ? zoomTarget.position : elevatorCabinRoot.position;
            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(playButton.PlayPress());
            s.AppendCallback(PullLever);
            s.AppendInterval(LeverReach);
            s.Append(RotateLever(-25f, 0.3f));
            s.AppendCallback(dingSound.Play);
            s.AppendCallback(grateDoorSound.Play);
            s.Append(leftGrateDoor.DOMoveX(_leftClosed.x - doorOpenOffset, 0.55f).SetEase(Ease.OutQuad));
            s.Join(rightGrateDoor.DOMoveX(_rightClosed.x + doorOpenOffset, 0.55f).SetEase(Ease.OutQuad));
            s.Append(leftGrateDoor.DOShakePosition(0.2f, new Vector3(0.06f, 0.02f, 0f), 25, 90f, false, true));
            s.Join(rightGrateDoor.DOShakePosition(0.2f, new Vector3(0.06f, 0.02f, 0f), 25, 90f, false, true));
            s.Append(FadeGroup(controlPanelGroup, 0f, 0.3f));
            s.Join(menuCamera.transform.DOMove(new Vector3(focus.x, focus.y, _cameraRest.z), 1.2f).SetEase(Ease.InCubic));
            s.Join(menuCamera.DOOrthoSize(1.2f, 1.2f).SetEase(Ease.InCubic));
            s.OnComplete(() => HandOff(playRequested, BootEntry.Hub));
        }

        // ================================================================ CONTINUE

        private void OnContinue()
        {
            if (_busy || saveService == null || !saveService.HasSave) return;
            LockButtons();

            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(continueButton.PlayPress());
            s.AppendCallback(PullLever);
            s.AppendInterval(LeverReach);
            s.Append(RotateLever(25f, 0.3f));
            s.AppendCallback(grateDoorSound.Play);
            s.Append(leftGrateDoor.DOMoveX(_leftClosed.x, 0.35f).SetEase(Ease.InQuad));
            s.Join(rightGrateDoor.DOMoveX(_rightClosed.x, 0.35f).SetEase(Ease.InQuad));
            s.AppendCallback(rumbleSound.Play);
            s.Append(elevatorCabinRoot.DOShakePosition(0.6f, new Vector3(0.08f, 0.05f, 0f), 30, 90f, false, false));
            // Rise: the outer wall stays put; only the cabin group leaves through the top.
            // (No shake joined here: a position shake would override the vertical move.)
            s.Append(elevatorCabinRoot.DOMoveY(_cabinRest.y + 12f, 1.4f).SetEase(Ease.InBack));
            s.Append(FadeImage(blackout, 1f, 0.35f));
            s.OnComplete(() => HandOff(continueRequested, BootEntry.ContinueRun));
        }

        // ================================================================ SETTINGS

        private void OnSettings()
        {
            if (_busy) return;
            LockButtons();

            settingsPlate.gameObject.SetActive(true);
            settingsPlate.anchoredPosition = settingsHiddenPos;
            SyncSettingsControls();

            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(settingsButton.PlayPress());
            s.Append(ShakeAnchor(controlPanel, 0.25f, 10f));
            s.Join(SparkLamps(0.25f));
            s.Append(TweenAnchor(controlPanel, _panelRest + new Vector2(panelHiddenOffsetX, 0f), 0.4f, Ease.InBack));
            s.Append(TweenAnchor(settingsPlate, settingsShownPos, 0.7f, Ease.OutBounce));
            s.InsertCallback(s.Duration() - 0.45f, grateDoorSound.Play);
        }

        private void OnSettingsBack()
        {
            uiClickSound.Play();
            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(TweenAnchor(settingsPlate, settingsHiddenPos, 0.45f, Ease.InBack));
            s.Append(TweenAnchor(controlPanel, _panelRest, 0.4f, Ease.OutBack));
            s.OnComplete(() =>
            {
                settingsPlate.gameObject.SetActive(false);
                _busy = false;
                RefreshAvailability();
            });
        }

        private void InitSettingsControls()
        {
            masterSlider.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
            musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
            sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);
            languageTr.onClick.AddListener(() => { uiClickSound.Play(); GameSettings.Language = GameLanguage.Turkish; SyncSettingsControls(); });
            languageEn.onClick.AddListener(() => { uiClickSound.Play(); GameSettings.Language = GameLanguage.English; SyncSettingsControls(); });
            SyncSettingsControls();
        }

        private void SyncSettingsControls()
        {
            masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            bool tr = GameSettings.Language == GameLanguage.Turkish;
            languageTr.image.color = tr ? languageSelected : languageIdle;
            languageEn.image.color = tr ? languageIdle : languageSelected;
        }

        // ================================================================ ARCHIVE

        private void OnArchive()
        {
            if (_busy || compendium == null) return;
            LockButtons();

            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(archiveButton.PlayPress());
            s.Append(ShakeAnchor(controlPanel, 0.2f, 8f));
            s.Append(TweenAnchor(controlPanel, _panelRest + new Vector2(panelHiddenOffsetX, 0f), 0.35f, Ease.InBack));
            s.AppendCallback(() => compendium.Open());
        }

        private void OnArchiveBack()
        {
            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(compendium.Close());
            s.Append(TweenAnchor(controlPanel, _panelRest, 0.4f, Ease.OutBack));
            s.OnComplete(() =>
            {
                _busy = false;
                RefreshAvailability();
            });
        }

        // ================================================================ QUIT

        private void OnQuit()
        {
            if (_busy) return;
            LockButtons();

            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(quitButton.PlayPress());
            s.AppendCallback(PullLever);
            s.AppendInterval(LeverReach);
            s.Append(RotateLever(-60f, 0.35f));
            s.AppendCallback(grateDoorSound.Play);
            s.Append(leftGrateDoor.DOMoveX(_leftClosed.x, 0.18f).SetEase(Ease.InQuart));
            s.Join(rightGrateDoor.DOMoveX(_rightClosed.x, 0.18f).SetEase(Ease.InQuart));
            s.Append(menuCamera.transform.DOShakePosition(0.35f, 0.25f, 30, 90f, false, true));
            s.AppendCallback(powerDownSound.Play);
            for (int i = 0; i < _buttons.Count; i++)
            {
                MenuButtonView b = _buttons[i];
                s.AppendCallback(b.LampOff);
                s.AppendInterval(0.12f);
            }
            if (cageLight != null) s.Append(cageLight.FlickerOut(3, 0.7f));
            if (mirrorGlow != null) s.Join(mirrorGlow.FlickerOut(2, 0.7f));
            s.Append(FadeImage(blackout, 1f, 0.5f));
            s.OnComplete(QuitApplication);
        }

        private static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        // ================================================================ helpers

        private void HandOff(VoidEventChannelSO channel, BootEntry fallbackEntry)
        {
            if (channel != null && channel.HasListeners)
            {
                channel.Raise();
                return;
            }

            // Menu was played directly (no Bootstrap/GameFlow loaded): boot the game
            // and let GameFlow continue with the same request.
            if (!string.IsNullOrEmpty(bootstrapScene) && Application.CanStreamedLevelBeLoaded(bootstrapScene))
            {
                GameFlowBoot.Request(fallbackEntry);
                if (blackout != null) blackout.color = Color.black;
                SceneManager.LoadScene(bootstrapScene, LoadSceneMode.Single);
                return;
            }

            Debug.LogWarning($"[MainMenu] No GameFlow listening and '{bootstrapScene}' is not in Build Settings. Resetting the menu.");
            DOVirtual.DelayedCall(0.8f, ResetWorld).SetLink(gameObject);
        }

        private void ResetWorld()
        {
            menuCamera.transform.position = _cameraRest;
            menuCamera.orthographicSize = _orthoRest;
            elevatorCabinRoot.position = _cabinRest;
            leftGrateDoor.position = _leftClosed + Vector3.left * doorIdleOffset;
            rightGrateDoor.position = _rightClosed + Vector3.right * doorIdleOffset;
            operatorLever.localRotation = Quaternion.Euler(0f, 0f, _leverRest);
            controlPanelGroup.alpha = 1f;
            controlPanel.anchoredPosition = _panelRest;
            if (blackout != null) blackout.color = new Color(0f, 0f, 0f, 0f);
            _busy = false;
            RefreshAvailability();
        }

        // The operator's hand reaches the lever this long after the pull starts.
        private float LeverReach => operatorPuppet != null ? 0.28f : 0f;

        private void PullLever()
        {
            if (operatorPuppet != null) operatorPuppet.PullLever();
        }

        private Tween RotateLever(float degrees, float duration)
        {
            return operatorLever.DOLocalRotate(new Vector3(0f, 0f, _leverRest + degrees), duration).SetEase(Ease.OutBack);
        }

        private Tween SparkLamps(float duration)
        {
            Sequence s = DOTween.Sequence();
            foreach (MenuButtonView b in _buttons)
            {
                if (b.Lamp == null) continue;
                Image lamp = b.Lamp;
                s.Join(DOTween.To(() => lamp.color, c => lamp.color = c, Color.white, duration / 4f).SetLoops(4, LoopType.Yoyo));
            }
            return s;
        }

        private static Tween TweenAnchor(RectTransform rt, Vector2 target, float duration, Ease ease)
        {
            return DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, target, duration).SetEase(ease);
        }

        private static Tween ShakeAnchor(RectTransform rt, float duration, float strength)
        {
            Vector2 rest = rt.anchoredPosition;
            return DOTween.Shake(() => (Vector3)rt.anchoredPosition, v => rt.anchoredPosition = v, duration, strength, 30, 90f, true, true)
                .OnComplete(() => rt.anchoredPosition = rest);
        }

        private static Tween FadeGroup(CanvasGroup group, float alpha, float duration)
        {
            return DOTween.To(() => group.alpha, a => group.alpha = a, alpha, duration);
        }

        private static Tween FadeImage(Image image, float alpha, float duration)
        {
            if (image == null) return DOVirtual.DelayedCall(duration, () => { });
            return DOTween.To(() => image.color.a, a => { Color c = image.color; c.a = a; image.color = c; }, alpha, duration);
        }
    }
}
