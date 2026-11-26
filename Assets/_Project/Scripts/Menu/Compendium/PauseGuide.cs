using DG.Tweening;
using Elevator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.Menu.Compendium
{
    /// <summary>
    /// Field manual inside the pause menu: GUIDE swaps the pause card for the compendium; its
    /// BACK (or Esc) brings the card back. Closing the pause closes the manual with it.
    /// </summary>
    public sealed class PauseGuide : MonoBehaviour
    {
        [SerializeField] private PauseMenu pause;
        [SerializeField] private Button guideButton;
        [SerializeField] private CompendiumPanel compendium;

        private bool _busy;

        private void Awake()
        {
            if (guideButton != null) guideButton.onClick.AddListener(Show);
            if (compendium != null) compendium.BackRequested += Hide;
            if (pause != null) pause.EscOverride = () =>
            {
                if (compendium == null || !compendium.IsOpen) return false;
                Hide();
                return true;
            };
        }

        private void Update()
        {
            // Pause closed some other way: drop the manual at once.
            if (pause != null && !pause.IsOpen && compendium != null && compendium.IsOpen)
            {
                compendium.Close().Complete();
                if (pause.Plate != null) pause.Plate.gameObject.SetActive(true);
                _busy = false;
            }
        }

        private void Show()
        {
            if (_busy || compendium == null || compendium.IsOpen) return;
            _busy = true;
            if (pause.Plate != null) pause.Plate.gameObject.SetActive(false);
            compendium.Open(); // its own OnComplete re-enables the tabs; wait it out on unscaled time
            DOVirtual.DelayedCall(0.6f, () => _busy = false, ignoreTimeScale: true).SetLink(gameObject);
        }

        private void Hide()
        {
            if (_busy || compendium == null || !compendium.IsOpen) return;
            _busy = true;
            compendium.Close();
            DOVirtual.DelayedCall(0.42f, () =>
            {
                if (pause.Plate != null) pause.Plate.gameObject.SetActive(true);
                _busy = false;
            }, ignoreTimeScale: true).SetLink(gameObject);
        }
    }
}
