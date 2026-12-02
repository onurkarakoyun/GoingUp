using UnityEngine;

namespace Elevator.Core
{
    /// <summary>
    /// On screens narrower than the design aspect (4:3, 16:10, 5:4) the orthographic camera pulls
    /// back so the full 16:9 picture stays visible; nothing at the sides gets cut off.
    /// Wider screens (21:9) keep the designed framing.
    /// Runs before other scripts so anything that remembers the camera size sees the fitted value.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(Camera))]
    public sealed class KeepDesignWidth : MonoBehaviour
    {
        [SerializeField] private float designAspect = 16f / 9f;

        private Camera _camera;
        private float _factor = 1f;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            Apply();
        }

        private void LateUpdate() => Apply();

        private void Apply()
        {
            if (_camera == null || !_camera.orthographic) return;
            float factor = Mathf.Max(1f, designAspect / Mathf.Max(0.1f, _camera.aspect));
            if (Mathf.Approximately(factor, _factor)) return;
            // Relative change: zoom animations that set the size keep working.
            _camera.orthographicSize *= factor / _factor;
            _factor = factor;
        }
    }
}
