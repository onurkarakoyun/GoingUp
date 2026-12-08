using Elevator.Core.Audio;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// Hub flow: button press, cabin shake, mirror sequence, then a floor request.
    /// GameFlow (Bootstrap) answers the request; the hub never loads scenes itself.
    /// </summary>
    public sealed class ElevatorHubController : MonoBehaviour
    {
        [SerializeField] private ElevatorPanel panel;
        [SerializeField] private MirrorPortal mirror;
        [SerializeField] private CabinShaker shaker;
        [SerializeField] private Camera hubCamera;

        [Header("Channels")]
        [SerializeField] private IntEventChannelSO enterFloorRequested;

        [Tooltip("Without a mirror: how long the ride shakes before the floor loads.")]
        [SerializeField, Min(0.2f)] private float rideSeconds = 2.2f;

        [Header("Audio")]
        [SerializeField] private SoundCue dingSound;
        [SerializeField] private SoundCue rumbleSound;

        /// <summary>The cabin starts moving (ride length in seconds): the window shaft rushes by.</summary>
        public static event System.Action<float> RideStarted;

        private bool _busy;
        private Vector3 _cameraRest;
        private float _orthoRest;

        private void Awake()
        {
            if (hubCamera == null) hubCamera = Camera.main;
            _cameraRest = hubCamera.transform.position;
            _orthoRest = hubCamera.orthographicSize;
        }

        private void OnEnable() => panel.FloorSelected += OnFloorSelected;
        private void OnDisable() => panel.FloorSelected -= OnFloorSelected;

        private async void OnFloorSelected(ElevatorFloorSO floor)
        {
            if (_busy) return;
            _busy = true;

            try
            {
                dingSound.Play();
                rumbleSound.Play();
                panel.SetDisplay(floor.Label);
                if (mirror != null)
                {
                    // The ride: a long low rumble while the reflection climbs; ding on arrival.
                    if (shaker != null) shaker.Shake(mirror.RideDuration, 0.05f, 14);
                    RideStarted?.Invoke(mirror.RideDuration);
                    mirror.Arrived += OnArrived;
                    try { await mirror.PlayAsync(floor, hubCamera); }
                    finally { if (mirror != null) mirror.Arrived -= OnArrived; }
                }
                else
                {
                    // No mirror: the panel folds away, the cabin rumbles, then the ding.
                    panel.Close();
                    if (shaker != null) shaker.Shake(rideSeconds, 0.05f, 14);
                    RideStarted?.Invoke(rideSeconds);
                    await Awaitable.WaitForSecondsAsync(rideSeconds);
                    if (this == null) return;
                    OnArrived();
                    await Awaitable.WaitForSecondsAsync(0.35f);
                }
                if (this == null) return;

                if (enterFloorRequested != null && enterFloorRequested.HasListeners)
                {
                    enterFloorRequested.Raise(floor.FloorNumber);
                    return; // the hub scene is about to unload
                }

                Debug.LogWarning("[Hub] No GameFlow listening (hub opened without Bootstrap). Resetting.");
                await Awaitable.WaitForSecondsAsync(0.6f);
                if (this == null) return;
                ResetView();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                ResetView();
            }
        }

        private void OnArrived()
        {
            dingSound.Play();
            if (shaker != null) shaker.Shake(0.25f, 0.1f, 20); // the cabin settles
        }

        private void ResetView()
        {
            hubCamera.transform.position = _cameraRest;
            hubCamera.orthographicSize = _orthoRest;
            if (mirror != null) mirror.ResetReflection();
            panel.Refresh();
            _busy = false;
        }
    }
}
