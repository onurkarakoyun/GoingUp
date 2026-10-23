using Elevator.Input;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>Hold Tab (Map action): shows the item list and stats panels over a dark backdrop.</summary>
    public sealed class TabOverlayHUD : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private CanvasGroup[] groups;
        [SerializeField, Min(0.01f)] private float fadeSpeed = 12f;

        private float _alpha;

        private void Awake() => Apply(0f);

        private void Update()
        {
            bool held = input != null && input.MapHeld && !Elevator.Core.Timing.GameTime.IsPaused;
            float target = held ? 1f : 0f;
            if (Mathf.Approximately(_alpha, target)) return;
            Apply(Mathf.MoveTowards(_alpha, target, fadeSpeed * Time.unscaledDeltaTime));
        }

        private void Apply(float alpha)
        {
            _alpha = alpha;
            foreach (CanvasGroup g in groups)
            {
                if (g == null) continue;
                g.alpha = alpha;
                g.blocksRaycasts = false;
            }
        }
    }
}
