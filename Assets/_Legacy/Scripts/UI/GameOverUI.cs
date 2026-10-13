using DG.Tweening;
using ElevatorGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ElevatorGame.UI
{
    /// <summary>
    /// Handles Game Over screen appearance with DOTween punch/fade and restart button.
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Button btnRestart;
        [SerializeField] private Transform panelContent;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (btnRestart != null)
            {
                btnRestart.onClick.AddListener(OnRestartClicked);
            }

            HideInstant();
        }

        public void ShowGameOver()
        {
            gameObject.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.DOFade(1f, 0.4f).SetDelay(0.3f);
            }

            if (panelContent != null)
            {
                panelContent.localScale = Vector3.one * 0.7f;
                panelContent.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack).SetDelay(0.3f);
            }
        }

        public void HideInstant()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        private void OnRestartClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartGame();
            }
        }

        private void OnDestroy()
        {
            if (canvasGroup != null) DOTween.Kill(canvasGroup);
            if (panelContent != null) DOTween.Kill(panelContent);
        }
    }
}
