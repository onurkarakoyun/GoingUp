using DG.Tweening;
using Elevator.Core.Settings;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Tactile cabin shake on button press / departure.</summary>
    public sealed class CabinShaker : MonoBehaviour
    {
        [SerializeField] private Transform cabin;

        private Vector3 _rest;
        private Tween _tween;

        private void Awake()
        {
            if (cabin == null) cabin = transform;
            _rest = cabin.localPosition;
        }

        public Tween Shake(float duration = 0.35f, float strength = 0.12f, int vibrato = 25)
        {
            _tween?.Kill();
            cabin.localPosition = _rest;
            strength *= GameSettings.ScreenShake; // the cabin fills the screen: this is screen shake
            _tween = cabin.DOShakePosition(duration, new Vector3(strength, strength * 0.6f, 0f), vibrato, 90f, false, true)
                .SetLink(gameObject)
                .OnKill(() => cabin.localPosition = _rest);
            return _tween;
        }
    }
}
