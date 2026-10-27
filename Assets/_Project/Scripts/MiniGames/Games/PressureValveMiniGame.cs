using DG.Tweening;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Timing bar: a needle sweeps a gauge; click the valve while the needle is inside the
    /// green zone. Three clean hits solve it; each hit shrinks and moves the zone.
    /// A miss costs one hit of progress. Part 0 = the valve wheel.
    /// </summary>
    public sealed class PressureValveMiniGame : WorldMiniGameBase
    {
        [Header("Gauge (local X along the bar)")]
        [SerializeField] private Transform needle;
        [SerializeField] private SpriteRenderer zone;
        [SerializeField] private SpriteRenderer[] progressPips = new SpriteRenderer[4];
        [SerializeField] private float barHalfWidth = 1f;

        [Header("Tuning")]
        [SerializeField] private float needleSpeed = 1.9f;
        [SerializeField] private float startZoneWidth = 0.5f;
        [SerializeField] private float zoneShrink = 0.1f;
        [SerializeField] private int requiredHits = 4;
        [Tooltip("Speed-up per banked hit; a miss gives the speed back with the progress.")]
        [SerializeField] private float speedUpPerHit = 1.12f;
        [SerializeField] private float maxSpeedScale = 1.4f;
        [SerializeField] private Color pipOff = new Color(0.25f, 0.25f, 0.25f);
        [SerializeField] private Color pipOn = new Color(0.3f, 1f, 0.4f);

        private float _t;
        private int _hits;
        private float _zoneCenter;
        private float _zoneWidth;
        private float _speed;

        protected override void OnActivated()
        {
            _hits = 0;
            _speed = needleSpeed;
            _zoneWidth = startZoneWidth;
            PlaceZone();
            RefreshPips();
        }

        private void Update()
        {
            if (!IsActive || needle == null) return;
            _t += Time.deltaTime * _speed;
            float x = Mathf.PingPong(_t, 2f) - 1f; // -1..1
            Vector3 p = needle.localPosition;
            p.x = x * barHalfWidth;
            needle.localPosition = p;
        }

        protected override void OnPartClicked(MiniGamePart part)
        {
            float needleX = needle.localPosition.x;
            bool inside = Mathf.Abs(needleX - _zoneCenter) <= _zoneWidth * 0.5f;

            part.transform.DOKill(complete: true);
            part.transform.DORotate(new Vector3(0f, 0f, inside ? -90f : 25f), 0.2f, RotateMode.LocalAxisAdd).SetLink(part.gameObject);

            if (inside)
            {
                _hits++;
                RefreshPips();
                if (_hits >= requiredHits)
                {
                    Complete();
                    return;
                }
                _zoneWidth = Mathf.Max(0.2f, _zoneWidth - zoneShrink);
                UpdateSpeed();
                PlaceZone();
            }
            else
            {
                _hits = Mathf.Max(0, _hits - 1); // a miss costs one hit of progress...
                _zoneWidth = Mathf.Min(startZoneWidth, _zoneWidth + zoneShrink);
                UpdateSpeed(); // ...and the needle slows back down with it, so it never runs away
                PlaceZone();
                RefreshPips();
                Mistake();
            }
        }

        // Speed follows the banked hits (capped), not the number of tries.
        private void UpdateSpeed() => _speed = needleSpeed * Mathf.Min(maxSpeedScale, Mathf.Pow(speedUpPerHit, _hits));

        private void PlaceZone()
        {
            float limit = barHalfWidth - _zoneWidth * 0.5f;
            _zoneCenter = Random.Range(-limit, limit);
            if (zone == null) return;
            zone.transform.localPosition = new Vector3(_zoneCenter, zone.transform.localPosition.y, 0f);
            Vector3 s = zone.transform.localScale;
            s.x = _zoneWidth;
            zone.transform.localScale = s;
        }

        private void RefreshPips()
        {
            for (int i = 0; i < progressPips.Length; i++)
            {
                if (progressPips[i] != null) progressPips[i].color = i < _hits ? pipOn : pipOff;
            }
        }
    }
}
