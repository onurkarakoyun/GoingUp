using DG.Tweening;
using ElevatorGame.Core;
using ElevatorGame.Player;
using UnityEngine;

namespace ElevatorGame.MiniGame
{
    public enum DropType
    {
        ElevatorKey,
        HeartPickup,
        SpeedBoots,
        EnergyBattery
    }

    /// <summary>
    /// In-world dropped item popped out of the mini-game fuse box.
    /// Has bounce spawn juice, hover float, and triggers unlock/buff on pickup.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ItemDropPickup : MonoBehaviour
    {
        [Header("Drop Settings")]
        [SerializeField] private DropType dropType = DropType.ElevatorKey;
        [SerializeField] private string itemName = "Kat Tuşu (Asansör Anahtarı)";
        [SerializeField] private SpriteRenderer spriteRenderer;

        private bool _isCollected;

        public DropType Type => dropType;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Initialize(DropType type, string name, Sprite icon)
        {
            dropType = type;
            itemName = name;
            if (spriteRenderer != null && icon != null)
            {
                spriteRenderer.sprite = icon;
            }
        }

        /// <summary>
        /// Plays bouncy launch arc from the fuse box onto the floor.
        /// </summary>
        public void PopLaunch(Vector3 targetFloorPos)
        {
            transform.localScale = Vector3.zero;
            transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);

            // Pop jump arc
            transform.DOJump(targetFloorPos, 1.2f, 1, 0.45f)
                .SetEase(Ease.OutQuad)
                .OnComplete(StartBobbing);
        }

        private void StartBobbing()
        {
            // Subtle hover float
            transform.DOMoveY(transform.position.y + 0.12f, 0.6f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isCollected) return;

            var player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                Collect(player);
            }
        }

        private void Collect(PlayerController2D player)
        {
            _isCollected = true;
            DOTween.Kill(transform);

            Debug.Log($"[ItemDrop] Toplandı: {itemName} ({dropType})");

            switch (dropType)
            {
                case DropType.ElevatorKey:
                    SaveSystem.AddFloorKey(FloorManager.SelectedFloor);
                    SaveSystem.CurrentRun.keys++;
                    FloatingCombatPopup.Show(transform.position, "KAT TUŞU ALINDI! 🗝️", Color.yellow);
                    break;

                case DropType.HeartPickup:
                    var ph = player.GetComponent<PlayerHealth>();
                    if (ph != null) ph.ResetHealth();
                    FloatingCombatPopup.Show(transform.position, "+CAN FULLENDİ! ❤️", Color.red);
                    break;

                case DropType.SpeedBoots:
                    FloatingCombatPopup.Show(transform.position, "+HIZ ARTTI! ⚡", Color.cyan);
                    break;

                case DropType.EnergyBattery:
                    FloatingCombatPopup.Show(transform.position, "+GÜÇ YÜKLENDİ! 🔋", Color.green);
                    break;
            }

            CombatJuice.ScreenShake(0.1f, 0.12f);

            // Pickup scale pop and destroy
            transform.DOScale(Vector3.zero, 0.15f)
                .SetEase(Ease.InBack)
                .OnComplete(() => Destroy(gameObject));
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }
    }

    /// <summary>
    /// Helper for quick floating notification text.
    /// </summary>
    public static class FloatingCombatPopup
    {
        public static void Show(Vector3 worldPos, string message, Color color)
        {
            var go = new GameObject("PickupNotification");
            go.transform.position = worldPos + Vector3.up * 0.6f;
            var tm = go.AddComponent<TMPro.TextMeshPro>();
            tm.text = message;
            tm.color = color;
            tm.fontSize = 5.0f;
            tm.alignment = TMPro.TextAlignmentOptions.Center;
            tm.fontStyle = TMPro.FontStyles.Bold;
            tm.sortingOrder = 60;

            go.transform.DOMoveY(worldPos.y + 1.4f, 0.8f).SetEase(Ease.OutCubic);
            tm.DOFade(0f, 0.8f).SetDelay(0.3f).OnComplete(() => Object.Destroy(go));
        }
    }
}
