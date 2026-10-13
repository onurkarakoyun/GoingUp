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

        public CameraShakeRequest(float duration, float strength, int vibrato = 20)
        {
            Duration = duration;
            Strength = strength;
            Vibrato = vibrato;
        }
    }

    [CreateAssetMenu(menuName = "Elevator/Events/Camera Shake Channel", fileName = "CameraShakeChannel")]
    public sealed class CameraShakeChannelSO : EventChannelSO<CameraShakeRequest> { }
}
