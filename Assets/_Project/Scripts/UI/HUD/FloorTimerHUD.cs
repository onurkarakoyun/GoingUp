using Elevator.Core.Events;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>
    /// Top-right floor clock: counts game time spent on this floor (pauses with the game, slows
    /// with hit-stop). Stops when the player dies or reaches the elevator.
    /// </summary>
    public sealed class FloorTimerHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private VoidEventChannelSO playerDied;
        [SerializeField] private VoidEventChannelSO reachedElevator;
        [SerializeField] private Color runningColor = new Color(0.95f, 0.9f, 0.82f);
        [SerializeField] private Color stoppedColor = new Color(1f, 0.8f, 0.45f);

        private float _seconds;
        private bool _running = true;
        private int _shownSecond = -1;

        public float Seconds => _seconds;

        private void OnEnable()
        {
            if (playerDied != null) playerDied.Raised += Stop;
            if (reachedElevator != null) reachedElevator.Raised += Stop;
        }

        private void OnDisable()
        {
            if (playerDied != null) playerDied.Raised -= Stop;
            if (reachedElevator != null) reachedElevator.Raised -= Stop;
        }

        private void Start()
        {
            if (timeText != null) timeText.color = runningColor;
            Refresh(force: true);
        }

        private void Update()
        {
            if (!_running) return;
            _seconds += Time.deltaTime;
            Refresh(force: false);
        }

        private void Stop()
        {
            _running = false;
            if (timeText != null) timeText.color = stoppedColor;
            Refresh(force: true);
        }

        private void Refresh(bool force)
        {
            int whole = Mathf.FloorToInt(_seconds);
            if (!force && whole == _shownSecond) return;
            _shownSecond = whole;
            if (timeText == null) return;
            int h = whole / 3600, m = whole / 60 % 60, s = whole % 60;
            timeText.text = h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
        }
    }
}
