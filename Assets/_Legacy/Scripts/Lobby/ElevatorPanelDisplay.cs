using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ElevatorGame.Lobby
{
    /// <summary>
    /// Controls the physical elevator panel's vintage LED/glass digital floor display.
    /// Positioned in the upper window of the metal panel.
    /// </summary>
    public class ElevatorPanelDisplay : MonoBehaviour
    {
        [Header("Text & Styling")]
        [SerializeField] private TextMeshPro screenText;
        [SerializeField] private Color normalColor = new Color(1f, 0.72f, 0.15f, 1f); // Warm Amber LED
        [SerializeField] private Color alertColor = new Color(1f, 0.15f, 0.15f, 1f);   // Red Alarm
        [SerializeField] private Color lockedColor = new Color(0.85f, 0.35f, 0.35f, 1f);

        private Tween _flashTween;
        private int _cachedFloor = 1;
        private string _cachedTitle = "Kat 1";

        private void Awake()
        {
            if (screenText == null) screenText = GetComponentInChildren<TextMeshPro>();
        }

        public void DisplayFloor(int floorNum, string floorName)
        {
            _cachedFloor = floorNum;
            _cachedTitle = floorName;
            _flashTween?.Kill();

            if (screenText == null) screenText = GetComponentInChildren<TextMeshPro>();
            if (screenText == null) return;

            string display;
            switch (floorNum)
            {
                case -2:
                    display = "KAT A\n[EĞİTİM]";
                    break;
                case -1:
                    display = "KAT B\n[BODRUM]";
                    break;
                case 1:
                    display = "KAT 1\nPASLI MADEN";
                    break;
                case 2:
                    display = "KAT 2\nÇÜRÜK TÜNEL";
                    break;
                case 3:
                    display = "KAT 3\nKARANLIK";
                    break;
                case 4:
                    display = "KAT 4\nMEKANİK";
                    break;
                case 5:
                    display = "KAT 5\n[ÇEKİRDEK]";
                    break;
                default:
                    display = $"KAT {floorNum}";
                    break;
            }

            screenText.color = normalColor;
            screenText.text = display;

            // Digit pulse juice
            screenText.transform.DOKill();
            screenText.transform.localScale = Vector3.one;
            screenText.transform.DOPunchScale(Vector3.one * 0.12f, 0.18f);
        }

        public void TriggerAlarmAlert()
        {
            _flashTween?.Kill();
            if (screenText == null) screenText = GetComponentInChildren<TextMeshPro>();
            if (screenText == null) return;

            screenText.text = "ALARM!\nACİL DURUM";
            screenText.color = alertColor;
            screenText.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f);

            _flashTween = screenText.DOFade(0.2f, 0.12f)
                .SetLoops(6, LoopType.Yoyo)
                .OnComplete(() =>
                {
                    DisplayFloor(_cachedFloor, _cachedTitle);
                });
        }

        public void TriggerLockedAlert(int floorNum)
        {
            _flashTween?.Kill();
            if (screenText == null) screenText = GetComponentInChildren<TextMeshPro>();
            if (screenText == null) return;

            screenText.text = "KİLİTLİ!\nANAHTAR BUL";
            screenText.color = lockedColor;
            screenText.transform.DOShakePosition(0.25f, 0.08f, 15, 90f);

            DOVirtual.DelayedCall(1.0f, () =>
            {
                DisplayFloor(_cachedFloor, _cachedTitle);
            });
        }
    }
}
