using UnityEngine;

namespace Elevator.Core
{
    /// <summary>
    /// Grows a background sprite so it always fills the camera's view, whatever the screen's
    /// aspect ratio (21:9, 16:10, 4:3...). It never shrinks below the size it was placed at.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CoverCameraView : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [Tooltip("Extra margin so camera shake never shows an edge.")]
        [SerializeField] private float margin = 1.04f;

        private SpriteRenderer _renderer;
        private Vector3 _baseScale;
        private float _lastAspect = -1f, _lastSize = -1f;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
        }

        private void LateUpdate()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || !cam.orthographic || _renderer.sprite == null) return;
            if (Mathf.Approximately(cam.aspect, _lastAspect) && Mathf.Approximately(cam.orthographicSize, _lastSize)) return;
            _lastAspect = cam.aspect;
            _lastSize = cam.orthographicSize;

            Vector2 sprite = _renderer.sprite.bounds.size;
            Vector3 parent = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            float viewH = cam.orthographicSize * 2f * margin;
            float viewW = viewH * cam.aspect;
            float need = Mathf.Max(viewW / (sprite.x * _baseScale.x * Mathf.Abs(parent.x)),
                                   viewH / (sprite.y * _baseScale.y * Mathf.Abs(parent.y)));
            float k = Mathf.Max(1f, need);
            transform.localScale = new Vector3(_baseScale.x * k, _baseScale.y * k, _baseScale.z);
        }
    }
}
