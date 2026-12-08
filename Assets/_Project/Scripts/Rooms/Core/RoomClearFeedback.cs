using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Feel;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// "Room cleared" moment for rooms that locked the player in: an unlock chime and a ring of
    /// light that sweeps out from the room centre. Rooms that clear instantly stay silent.
    /// </summary>
    [RequireComponent(typeof(RoomController))]
    public sealed class RoomClearFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private SoundCue clearSound;
        [SerializeField] private Color ringColor = new Color(1f, 0.85f, 0.5f, 0.55f);
        [SerializeField, Min(0.1f)] private float maxScale = 26f;
        [SerializeField, Min(0.05f)] private float duration = 0.7f;
        [Tooltip("Health given back when a room that locked the player in is cleared.")]
        [SerializeField, Min(0f)] private float healOnClear = 8f;

        private RoomController _room;
        private bool _locked;

        private void Awake()
        {
            _room = GetComponent<RoomController>();
            if (ring != null) ring.enabled = false;
        }

        private void OnEnable()
        {
            _room.Activated += OnActivated;
            _room.Cleared += OnCleared;
        }

        private void OnDisable()
        {
            _room.Activated -= OnActivated;
            _room.Cleared -= OnCleared;
        }

        private void OnActivated(RoomController room)
        {
            _locked = room.State == RoomState.Active; // instant-clear rooms are already Cleared here
        }

        private void OnCleared(RoomController room)
        {
            if (!_locked) return;
            _locked = false;
            clearSound.Play();
            // The last enemy drops in slow motion, then the HUD stamps the room.
            Elevator.Core.Timing.GameTime.SlowMotion(0.3f, 0.45f);
            Elevator.Core.Events.FeelEvents.RaiseRoomCleared(room.Bounds.center);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (healOnClear > 0f && player != null && player.TryGetComponent(out Health health)) health.Heal(healOnClear);
            if (ring == null) return;

            // Shared FxKit look, no big circles: the room warms up with a soft swell of light and
            // gold motes rise off the whole floor (staggered, like dust catching the light).
            int layer = ring.sortingLayerID, order = ring.sortingOrder;
            Rect b = room.Bounds;
            Vector2 c0 = b.center;
            SpriteRenderer warm = FxKit.Spawn("Fx_ClearWarmth", FxKit.Glow, c0, FxKit.Alpha(FxKit.Gold, 0f), layer, order + 1);
            warm.transform.localScale = new Vector3(b.width * 1.1f, b.height * 1.1f, 1f);
            DOTween.Sequence().SetLink(warm.gameObject)
                .Append(FxKit.FadeTo(warm, 0.28f, 0.25f).SetEase(Ease.OutQuad))
                .Append(FxKit.FadeTo(warm, 0f, 0.9f).SetEase(Ease.InQuad))
                .OnComplete(() => Destroy(warm.gameObject));
            const int motes = 26;
            for (int i = 0; i < motes; i++)
            {
                Vector2 at = new Vector2(Random.Range(b.xMin + 1f, b.xMax - 1f), Random.Range(b.yMin + 1f, b.yMax - 1f));
                float delay = Random.Range(0f, 0.6f);
                DOVirtual.DelayedCall(delay, () => FxKit.Twinkle(at, FxKit.Gold, Random.Range(0.22f, 0.4f), layer, order + 3, Vector2.up * Random.Range(0.6f, 1.2f)))
                    .SetLink(gameObject);
            }
            if (player != null)
            {
                SpriteRenderer body = player.GetComponentInChildren<SpriteRenderer>();
                int pl = body != null ? body.sortingLayerID : layer, po = body != null ? body.sortingOrder + 2 : order + 3;
                FxKit.Burst(player.transform.position, healOnClear > 0f ? FxKit.Mint : FxKit.Gold, 0.7f, pl, po, 8);
            }
        }
    }
}
