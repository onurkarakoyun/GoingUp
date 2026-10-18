using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Map;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Breakable wall in front of a hidden room. Only the player's attacks crack it; after
    /// enough hits it crumbles, opens the passage and reveals the room on the minimap.
    /// </summary>
    public sealed class CrackedWall : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private int hitsToBreak = 3;
        [SerializeField] private Collider2D blocker;
        [SerializeField] private SpriteRenderer wallRenderer;
        [SerializeField] private SpriteRenderer[] crackStages = new SpriteRenderer[0];
        [SerializeField] private Vector2Int hiddenCell;
        [SerializeField] private MapEventChannelSO mapChannel;
        [SerializeField] private SoundCue hitSound;
        [SerializeField] private SoundCue breakSound;
        [SerializeField, Min(0f)] private float hitCooldown = 0.12f;

        private int _hits;
        private float _nextHit;

        public Faction Faction => Faction.Neutral;
        public bool IsAlive => _hits < hitsToBreak;

        private void Awake()
        {
            foreach (SpriteRenderer c in crackStages) if (c != null) c.enabled = false;
        }

        public bool TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || info.SourceFaction != Faction.Player || Time.time < _nextHit) return false;
            _nextHit = Time.time + hitCooldown;
            _hits++;

            for (int i = 0; i < crackStages.Length; i++)
            {
                if (crackStages[i] != null) crackStages[i].enabled = i < _hits;
            }
            transform.DOComplete();
            transform.DOShakePosition(0.18f, 0.08f, 25, 90f, false, true).SetLink(gameObject);

            if (IsAlive)
            {
                hitSound.Play();
                return true;
            }

            breakSound.Play();
            if (blocker != null) blocker.enabled = false;
            if (mapChannel != null) mapChannel.Raise(new MapEvent(hiddenCell, MapEventType.Revealed));
            var renderers = GetComponentsInChildren<SpriteRenderer>();
            foreach (SpriteRenderer r in renderers)
            {
                SpriteRenderer sr = r;
                sr.transform.DOScale(sr.transform.localScale * 0.2f, 0.35f).SetEase(Ease.InBack).SetLink(gameObject);
                DOTween.To(() => sr.color, c => sr.color = c, new Color(sr.color.r, sr.color.g, sr.color.b, 0f), 0.35f)
                    .SetTarget(sr).SetLink(gameObject);
            }
            DOVirtual.DelayedCall(0.4f, () => gameObject.SetActive(false)).SetLink(gameObject);
            return true;
        }
    }
}
