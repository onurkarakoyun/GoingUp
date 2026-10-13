using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Slow breathing distortion on the reflection so it never reads as a flat picture.</summary>
    public sealed class MirrorWobble : MonoBehaviour
    {
        [SerializeField] private float scaleAmount = 0.03f;
        [SerializeField] private float speed = 0.8f;
        [SerializeField] private float skewDegrees = 1.5f;

        private Vector3 _baseScale;

        private void Awake() => _baseScale = transform.localScale;

        private void Update()
        {
            float t = Time.time * speed;
            transform.localScale = new Vector3(
                _baseScale.x * (1f + Mathf.Sin(t) * scaleAmount),
                _baseScale.y * (1f + Mathf.Cos(t * 1.3f) * scaleAmount),
                _baseScale.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * skewDegrees);
        }
    }
}
