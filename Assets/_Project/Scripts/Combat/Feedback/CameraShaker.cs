using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Put on the camera (child of a follow rig). Shakes local position only,
    /// so it never fights the follow script.
    /// </summary>
    public sealed class CameraShaker : MonoBehaviour
    {
        [SerializeField] private CameraShakeChannelSO channel;

        private Vector3 _restLocalPosition;
        private Tween _shakeTween;

        private void Awake() => _restLocalPosition = transform.localPosition;

        private void OnEnable()
        {
            if (channel != null) channel.Raised += Shake;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= Shake;
            _shakeTween?.Kill();
            transform.localPosition = _restLocalPosition;
        }

        public void Shake(CameraShakeRequest request)
        {
            _shakeTween?.Kill();
            transform.localPosition = _restLocalPosition;
            _shakeTween = (request.Kick.sqrMagnitude > 0.0001f
                    ? transform.DOPunchPosition(request.Kick, Mathf.Max(0.08f, request.Duration), 6, 0.6f)
                    : transform.DOShakePosition(request.Duration, request.Strength, Mathf.Max(1, request.Vibrato), 90f, false, true))
                .SetLink(gameObject)
                .OnKill(() => transform.localPosition = _restLocalPosition);
        }
    }
}
