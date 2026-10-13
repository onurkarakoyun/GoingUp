using UnityEngine;

namespace Elevator.Core.Scenes
{
    /// <summary>Full-screen fade used by GameFlow around scene changes. Implemented in the UI assembly.</summary>
    public abstract class ScreenFaderBase : MonoBehaviour
    {
        public abstract Awaitable FadeOutAsync(Color color, float duration);
        public abstract Awaitable FadeInAsync(float duration);
        public abstract void SetOpaque(Color color);
    }
}
