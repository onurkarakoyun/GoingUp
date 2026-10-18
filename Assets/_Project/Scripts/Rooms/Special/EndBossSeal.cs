using System;
using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// The end boss room's seal: one lamp per mini-boss on the floor. Each mini-boss kill lights
    /// a lamp; when all are lit the seal opens and the room becomes a boss fight on entry.
    /// </summary>
    public sealed class EndBossSeal : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO miniBossDefeated;
        [SerializeField] private SpriteRenderer[] lamps = new SpriteRenderer[0];
        [SerializeField] private Color lampOff = new Color(0.25f, 0.08f, 0.08f);
        [SerializeField] private Color lampOn = new Color(1f, 0.35f, 0.2f);
        [SerializeField] private Transform sealVisual;
        [SerializeField] private SpriteRenderer[] sealRenderers = new SpriteRenderer[0];
        [SerializeField] private Elevator.Core.Audio.SoundCue lampSound;
        [SerializeField] private Elevator.Core.Audio.SoundCue openSound;

        private int _lit;

        public bool IsOpen => _lit >= lamps.Length;
        public int Lit => _lit;
        public event Action Opened;

        private void Awake()
        {
            foreach (SpriteRenderer l in lamps) if (l != null) l.color = lampOff;
        }

        private void OnEnable()
        {
            if (miniBossDefeated != null) miniBossDefeated.Raised += OnMiniBossDefeated;
        }

        private void OnDisable()
        {
            if (miniBossDefeated != null) miniBossDefeated.Raised -= OnMiniBossDefeated;
        }

        private void OnMiniBossDefeated()
        {
            if (IsOpen) return;
            SpriteRenderer lamp = _lit < lamps.Length ? lamps[_lit] : null;
            _lit++;
            lampSound.Play();
            if (lamp != null)
            {
                lamp.color = lampOn;
                lamp.transform.DOPunchScale(Vector3.one * 0.5f, 0.4f, 6, 0.5f).SetLink(lamp.gameObject);
            }
            if (!IsOpen) return;

            openSound.Play();
            if (sealVisual != null)
            {
                sealVisual.DOShakePosition(0.6f, 0.15f, 25, 90f, false, true).SetLink(gameObject);
            }
            Opened?.Invoke();
        }

        /// <summary>Boss fight starts: the seal shatters and fades.</summary>
        public void Release()
        {
            if (sealVisual != null) sealVisual.DOScale(sealVisual.localScale * 1.4f, 0.5f).SetEase(Ease.OutQuad).SetLink(gameObject);
            foreach (SpriteRenderer r in sealRenderers)
            {
                if (r == null) continue;
                SpriteRenderer sr = r;
                DOTween.To(() => sr.color, c => sr.color = c, new Color(sr.color.r, sr.color.g, sr.color.b, 0f), 0.5f)
                    .SetTarget(sr).SetLink(gameObject)
                    .OnComplete(() => sr.gameObject.SetActive(false));
            }
        }
    }
}
