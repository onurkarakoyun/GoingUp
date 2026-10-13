using DG.Tweening;
using UnityEngine;

namespace ElevatorGame.Lobby
{
    /// <summary>
    /// Renders a dynamic portal doorway reflection in the mirror area,
    /// shifting color and ambiance to match the currently selected floor.
    /// </summary>
    public class MirrorAmbianceView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer portalRenderer;
        [SerializeField] private float pulseScale = 1.05f;
        [SerializeField] private float pulseDuration = 1.5f;

        private Tween _colorTween;
        private Tween _pulseTween;

        private void Awake()
        {
            if (portalRenderer == null) portalRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            StartPulse();
        }

        public void SetAmbianceColor(Color targetColor, float duration = 0.5f)
        {
            if (portalRenderer == null) return;

            _colorTween?.Kill();
            targetColor.a = 0.85f;
            _colorTween = portalRenderer.DOColor(targetColor, duration).SetEase(Ease.InOutSine);
        }

        private void StartPulse()
        {
            _pulseTween?.Kill();
            _pulseTween = transform.DOScale(Vector3.one * pulseScale, pulseDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }

        private void OnDestroy()
        {
            _colorTween?.Kill();
            _pulseTween?.Kill();
        }
    }
}
