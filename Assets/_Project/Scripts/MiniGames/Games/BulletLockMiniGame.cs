using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Targeting;
using Elevator.Enemies;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Bullet lock: a lock plate slides along a rail and only opens to ENEMY bullets. When the
    /// console starts, ranged enemies appear; the player has to stand so their shots hit the
    /// lock instead (sword hits and the player's own bolts don't count). Killed shooters come
    /// back after a moment so the puzzle can't soft-lock; they all die when the lock opens.
    /// </summary>
    public sealed class BulletLockMiniGame : WorldMiniGameBase
    {
        [Header("Lock")]
        [SerializeField] private Transform lockPlate;
        [SerializeField] private SpriteRenderer[] lamps = new SpriteRenderer[0];
        [SerializeField, Min(0f)] private float railHalfWidth = 1.2f;
        [SerializeField, Min(0f)] private float slideSpeed = 0.9f;
        [SerializeField] private Color lampOff = new Color(0.25f, 0.22f, 0.2f);
        [SerializeField] private Color lampOn = new Color(1f, 0.6f, 0.15f);

        [Header("Shooters")]
        [SerializeField] private EnemyBase enemyPrefab;
        [SerializeField] private EnemyDefinitionSO shooter;
        [SerializeField] private TargetRegistrySO targets;
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [SerializeField, Min(0f)] private float respawnDelay = 2.5f;

        private readonly List<EnemyBase> _shooters = new List<EnemyBase>();
        private int _hits;
        private float _t;

        private int Required => Mathf.Max(1, lamps.Length);

        protected override void OnActivated()
        {
            _hits = 0;
            RefreshLamps();
            for (int i = 0; i < spawnPoints.Length; i++) SpawnShooter(i);
        }

        protected override void OnPartClicked(MiniGamePart part) { }

        private void Update()
        {
            if (!IsActive || lockPlate == null) return;
            _t += Time.deltaTime * slideSpeed;
            Vector3 p = lockPlate.localPosition;
            p.x = Mathf.Sin(_t) * railHalfWidth;
            lockPlate.localPosition = p;
        }

        /// <summary>Called by the lock's collider (BulletLockTarget).</summary>
        public bool OnLockHit(in DamageInfo info)
        {
            if (!IsActive || IsSolved) return false;
            if (info.SourceFaction != Faction.Enemy)
            {
                Mistake(); // the player's own attacks just rattle it
                return false;
            }
            _hits++;
            RefreshLamps();
            if (lockPlate != null)
            {
                lockPlate.DOComplete();
                lockPlate.DOPunchScale(new Vector3(0.25f, 0.25f, 0f), 0.25f, 8, 0.5f).SetLink(gameObject);
            }
            if (_hits >= Required)
            {
                Complete();
                foreach (EnemyBase e in _shooters) if (e != null && e.Health != null && e.Health.IsAlive) e.Health.Kill();
                _shooters.Clear();
            }
            return true;
        }

        private void RefreshLamps()
        {
            for (int i = 0; i < lamps.Length; i++) if (lamps[i] != null) lamps[i].color = i < _hits ? lampOn : lampOff;
        }

        private void SpawnShooter(int index)
        {
            if (enemyPrefab == null || shooter == null || spawnPoints[index] == null) return;
            EnemyBase e = Instantiate(enemyPrefab, spawnPoints[index].position, Quaternion.identity, transform.parent);
            e.Initialize(shooter, targets);
            Transform t = e.transform;
            Vector3 scale = t.localScale;
            t.localScale = Vector3.zero;
            t.DOScale(scale, 0.3f).SetEase(Ease.OutBack).SetLink(e.gameObject);
            _shooters.Add(e);
            e.Died += dead =>
            {
                _shooters.Remove(dead);
                if (IsActive && !IsSolved) DOVirtual.DelayedCall(respawnDelay, () => { if (this != null && IsActive && !IsSolved) SpawnShooter(index); })
                    .SetLink(gameObject);
            };
        }
    }
}
