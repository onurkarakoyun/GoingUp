using System;
using UnityEngine;

namespace Elevator.Core.Events
{
    [Serializable]
    public struct CameraShakeRequest
    {
        public float Duration;
        public float Strength;
        public int Vibrato;
        [Tooltip("Optional directional kick (world units). When set, the camera punches this way instead of shaking.")]
        public Vector2 Kick;

        public CameraShakeRequest(float duration, float strength, int vibrato = 20)
        {
            Duration = duration;
            Strength = strength;
            Vibrato = vibrato;
            Kick = Vector2.zero;
        }

        public CameraShakeRequest WithKick(Vector2 kick)
        {
            CameraShakeRequest r = this;
            r.Kick = kick;
            return r;
        }
    }

    [CreateAssetMenu(menuName = "Elevator/Events/Camera Shake Channel", fileName = "CameraShakeChannel")]
    public sealed class CameraShakeChannelSO : EventChannelSO<CameraShakeRequest> { }
}
