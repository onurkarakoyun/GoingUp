using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Dep. Bigshot, a marionette sheriff. Keeps its distance and fires its popgun at the sky: the
    /// cork arcs over walls and lands where the target stood, a shadow on the floor shows the spot.
    /// With the phase sprites set it cycles three phases: hangs on its strings (stand), aims the
    /// popgun for a volley (shoot), and is yanked up out of sight to come down on its horse where
    /// the target stands (horse; the shadow grows first).
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Lobber", fileName = "Behaviour_Lobber")]
    public sealed class LobberBehaviourSO : EnemyBehaviourSO
    {
        [Header("Distance")]
        [Min(0f)] public float MinRange = 4f;
        [Min(0f)] public float MaxRange = 7.5f;
        [Range(0f, 1f)] public float StrafeSpeedScale = 0.45f;
        [Min(0.2f)] public float StrafeSwitchSeconds = 1.8f;

        [Header("Shot")]
        [Min(0.2f)] public float FireInterval = 2.4f;
        [Tooltip("Aims at the sky before firing.")]
        [Min(0f)] public float WindUp = 0.45f;
        [Min(0.1f)] public float FlightSeconds = 1.05f;
        [Min(0f)] public float ArcHeight = 3.5f;
        [Min(0.05f)] public float ImpactRadius = 0.85f;
        [Min(0f)] public float ImpactDamage = 15f;
        [Min(0f)] public float ImpactKnockback = 6f;
        [Tooltip("Lead the target a little along its velocity (0 = where it stands).")]
        [Min(0f)] public float LeadSeconds = 0.25f;

        [Header("Phases (marionette)")]
        [Tooltip("Hanging on its strings; empty = the plain lobber (no phases).")]
        public Sprite StandSprite;
        public Sprite ShootSprite;
        public Sprite HorseSprite;
        [Min(0.2f)] public float StandSeconds = 1.6f;
        [Min(1)] public int ShotsPerVolley = 3;
        [Min(0.1f)] public float VolleyGap = 0.55f;
        public bool HorseAttack = true;
        [Min(0.1f)] public float RiseSeconds = 0.45f;
        [Min(1f)] public float RiseHeight = 9f;
        [Min(0.1f)] public float HorseWarnSeconds = 0.9f;
        [Min(0.05f)] public float DropSeconds = 0.22f;
        [Min(0.1f)] public float HorseRadius = 1.4f;
        [Min(0f)] public float HorseDamage = 18f;
        [Min(0f)] public float HorseKnockback = 9f;
        [Min(0f)] public float HorseRecoverSeconds = 0.8f;

        [Header("Visuals")]
        public Sprite CorkSprite;
        public Color CorkColor = new Color(0.78f, 0.52f, 0.3f);
        [Min(0.05f)] public float CorkSize = 0.3f;
        [Tooltip("Floor marker; falls back to the enemy's shadow sprite.")]
        public Sprite MarkerSprite;
        public Color MarkerColor = new Color(1f, 0.2f, 0.1f, 0.6f);
        [Tooltip("Unlit, so the marker reads in dark rooms.")]
        public Material MarkerMaterial;
        public CameraShakeChannelSO ImpactShake;
        public CameraShakeRequest ImpactShakeRequest = new CameraShakeRequest(0.08f, 0.12f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly LobberBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private float _nextShot;
            private float _fireAt = -1f;
            private float _strafeSign = 1f;
            private float _nextStrafeSwitch;

            private enum Phase { Stand, Shoot, Up, Warn, Drop, Recover }
            private Phase _phase = Phase.Stand;
            private float _phaseEnds;
            private int _shotsLeft;
            private bool _horseNext;
            private Vector2 _landing;
            private SpriteRenderer _horseMarker;
            private readonly Rigidbody2D _rb;
            private bool Phased => _cfg.StandSprite != null;

            public Runtime(LobberBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _nextShot = Time.time + cfg.FireInterval * Random.Range(0.4f, 0.9f);
                _rb = owner.GetComponent<Rigidbody2D>();
                _phaseEnds = Time.time + cfg.StandSeconds * Random.Range(0.5f, 1f);
                ShowSprite(cfg.StandSprite);
            }

            private void ShowSprite(Sprite sprite)
            {
                if (sprite != null && _owner.Body != null) _owner.Body.sprite = sprite;
            }

            public void Tick(float dt)
            {
                if (Phased) { TickPhases(dt); return; }
                Transform target = _owner.Target;
                if (target == null) { _owner.Motor.Stop(); return; }

                Vector2 self = _owner.Motor.Position;
                Vector2 toTarget = (Vector2)target.position - self;
                float distance = toTarget.magnitude;

                // Lobs fly over walls, so it only needs range, not line of sight.
                if (distance > _cfg.MaxRange) _owner.Motor.MoveToward(target.position);
                else if (distance < _cfg.MinRange) _owner.Motor.MoveInDirection(-toTarget);
                else Strafe(toTarget);

                if (_fireAt > 0f)
                {
                    if (Time.time >= _fireAt) { _fireAt = -1f; Fire(target); }
                    return;
                }
                if (Time.time < _nextShot || distance > _cfg.MaxRange * 1.3f) return;

                _fireAt = Time.time + _cfg.WindUp;
                _nextShot = Time.time + _cfg.FireInterval;
                if (_owner.Body != null)
                {
                    _owner.Body.transform.DOComplete();
                    _owner.Body.transform.DOPunchScale(new Vector3(-0.08f, 0.22f, 0f), _cfg.WindUp, 3, 0.4f).SetLink(_owner.gameObject);
                }
            }

            // ------------------------------------------------------------ marionette phases

            private void TickPhases(float dt)
            {
                Transform target = _owner.Target;
                switch (_phase)
                {
                    case Phase.Stand:
                        if (target == null) { _owner.Motor.Stop(); return; }
                        KeepDistance(target);
                        if (Time.time < _phaseEnds) return;
                        if (_horseNext && _cfg.HorseAttack && _cfg.HorseSprite != null) BeginRise();
                        else
                        {
                            _phase = Phase.Shoot;
                            _shotsLeft = _cfg.ShotsPerVolley;
                            _phaseEnds = Time.time + _cfg.WindUp;
                            ShowSprite(_cfg.ShootSprite != null ? _cfg.ShootSprite : _cfg.StandSprite);
                            Punch();
                        }
                        _horseNext = !_horseNext;
                        break;

                    case Phase.Shoot:
                        _owner.Motor.Stop();
                        if (Time.time < _phaseEnds) return;
                        if (target != null) Fire(target);
                        Punch();
                        if (--_shotsLeft > 0) { _phaseEnds = Time.time + _cfg.VolleyGap; return; }
                        ToStand();
                        break;

                    case Phase.Up:
                        _owner.Motor.Stop();
                        if (Time.time < _phaseEnds) return;
                        // Out of sight now: the shadow grows under the target and follows it a little.
                        _phase = Phase.Warn;
                        _phaseEnds = Time.time + _cfg.HorseWarnSeconds;
                        _landing = target != null ? (Vector2)target.position : _owner.Motor.Position;
                        _horseMarker = MakeMarker(_landing, _cfg.HorseRadius, _cfg.HorseWarnSeconds);
                        break;

                    case Phase.Warn:
                        if (target != null && Time.time < _phaseEnds - 0.3f)
                        {
                            _landing = Vector2.MoveTowards(_landing, target.position, 3.5f * dt);
                            if (_horseMarker != null) _horseMarker.transform.position = _landing;
                        }
                        if (Time.time < _phaseEnds) return;
                        BeginDrop();
                        break;

                    case Phase.Drop:
                        if (Time.time < _phaseEnds) return;
                        HorseImpact();
                        break;

                    case Phase.Recover:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) ToStand();
                        break;
                }
            }

            private void KeepDistance(Transform target)
            {
                Vector2 toTarget = (Vector2)target.position - _owner.Motor.Position;
                float distance = toTarget.magnitude;
                if (distance > _cfg.MaxRange) _owner.Motor.MoveToward(target.position);
                else if (distance < _cfg.MinRange) _owner.Motor.MoveInDirection(-toTarget);
                else Strafe(toTarget);
            }

            private void ToStand()
            {
                _phase = Phase.Stand;
                _phaseEnds = Time.time + _cfg.StandSeconds;
                ShowSprite(_cfg.StandSprite);
            }

            private void Punch()
            {
                if (_owner.Body == null) return;
                _owner.Body.transform.DOComplete();
                _owner.Body.transform.DOPunchScale(new Vector3(-0.08f, 0.18f, 0f), 0.3f, 3, 0.4f).SetLink(_owner.gameObject);
            }

            // Yanked up by its strings, on horseback, out of the top of the screen.
            private void BeginRise()
            {
                _phase = Phase.Up;
                _phaseEnds = Time.time + _cfg.RiseSeconds;
                _owner.Motor.Stop();
                ShowSprite(_cfg.HorseSprite);
                SetSolid(false);
                if (_owner.Shadow != null) _owner.Shadow.enabled = false;
                if (_owner.Body == null) return;
                Transform b = _owner.Body.transform;
                b.DOKill();
                b.DOLocalMoveY(_cfg.RiseHeight / Mathf.Max(0.01f, _owner.transform.lossyScale.y), _cfg.RiseSeconds)
                    .SetEase(Ease.InBack).SetLink(_owner.gameObject);
            }

            private void BeginDrop()
            {
                _phase = Phase.Drop;
                _phaseEnds = Time.time + _cfg.DropSeconds;
                // Move above the landing spot, then fall onto it.
                if (_rb != null) _rb.position = _landing;
                _owner.transform.position = _landing;
                if (_owner.Body == null) return;
                Transform b = _owner.Body.transform;
                b.DOKill();
                b.DOLocalMoveY(0f, _cfg.DropSeconds).SetEase(Ease.InQuad).SetLink(_owner.gameObject);
            }

            private void HorseImpact()
            {
                _phase = Phase.Recover;
                _phaseEnds = Time.time + _cfg.HorseRecoverSeconds;
                SetSolid(true);
                if (_owner.Shadow != null) _owner.Shadow.enabled = true;
                if (_horseMarker != null) Object.Destroy(_horseMarker.gameObject);
                if (_owner.Body != null)
                {
                    _owner.Body.transform.DOKill();
                    _owner.Body.transform.localPosition = Vector3.zero;
                    _owner.Body.transform.DOPunchScale(new Vector3(0.25f, -0.2f, 0f), 0.3f, 5, 0.5f).SetLink(_owner.gameObject);
                }
                if (_cfg.ImpactShake != null) _cfg.ImpactShake.Raise(new CameraShakeRequest(0.2f, 0.25f));
                Transform target = _owner.Target;
                if (target == null || Vector2.Distance(target.position, _landing) > _cfg.HorseRadius) return;
                if (!target.TryGetComponent(out IDamageable damageable)) return;
                Vector2 dir = ((Vector2)target.position - _landing).normalized;
                if (dir == Vector2.zero) dir = Vector2.down;
                damageable.TakeDamage(new DamageInfo(_cfg.HorseDamage, dir, _cfg.HorseKnockback, _landing, Faction.Enemy, _owner.gameObject));
            }

            // While it is up in the rafters nothing can touch it (and it touches nothing).
            private void SetSolid(bool on)
            {
                foreach (Collider2D c in _owner.GetComponentsInChildren<Collider2D>()) c.enabled = on;
            }

            private SpriteRenderer MakeMarker(Vector2 at, float radius, float grow)
            {
                int order = _owner.Body != null ? _owner.Body.sortingOrder : 0;
                int layer = _owner.Body != null ? _owner.Body.sortingLayerID : 0;
                SpriteRenderer m = Spawn("HorseMarker", _cfg.MarkerSprite != null ? _cfg.MarkerSprite : _owner.Shadow != null ? _owner.Shadow.sprite : null,
                                         _cfg.MarkerColor, layer, order - 2);
                if (_cfg.MarkerMaterial != null) m.sharedMaterial = _cfg.MarkerMaterial;
                m.transform.position = at;
                Vector3 full = new Vector3(radius * 2f, radius * 1.1f, 1f);
                if (m.sprite != null) full = new Vector3(full.x / m.sprite.bounds.size.x, full.y / m.sprite.bounds.size.y, 1f);
                m.transform.localScale = full * 0.2f;
                m.transform.DOScale(full, grow).SetEase(Ease.OutQuad).SetLink(m.gameObject);
                return m;
            }

            private void Strafe(Vector2 toTarget)
            {
                if (Time.time >= _nextStrafeSwitch)
                {
                    _strafeSign = Random.value < 0.5f ? -1f : 1f;
                    _nextStrafeSwitch = Time.time + _cfg.StrafeSwitchSeconds;
                }
                _owner.Motor.MoveInDirection(new Vector2(-toTarget.y, toTarget.x) * _strafeSign, _cfg.StrafeSpeedScale);
            }

            private void Fire(Transform target)
            {
                if (target == null) return;
                Vector2 landing = target.position;
                if (target.TryGetComponent(out Rigidbody2D rb)) landing += rb.linearVelocity * _cfg.LeadSeconds;
                Vector2 start = _owner.Motor.Position + new Vector2(0f, 0.4f);

                int order = _owner.Body != null ? _owner.Body.sortingOrder : 0;
                int layer = _owner.Body != null ? _owner.Body.sortingLayerID : 0;
                SpriteRenderer marker = Spawn("CorkMarker", _cfg.MarkerSprite != null ? _cfg.MarkerSprite : _owner.Shadow != null ? _owner.Shadow.sprite : null,
                                              _cfg.MarkerColor, layer, order - 2);
                if (_cfg.MarkerMaterial != null) marker.sharedMaterial = _cfg.MarkerMaterial;
                marker.transform.position = landing;
                Vector3 full = new Vector3(_cfg.ImpactRadius * 2f, _cfg.ImpactRadius * 1.1f, 1f);
                if (marker.sprite != null) full = new Vector3(full.x / marker.sprite.bounds.size.x, full.y / marker.sprite.bounds.size.y, 1f);
                marker.transform.localScale = full * 0.25f;
                marker.transform.DOScale(full, _cfg.FlightSeconds).SetEase(Ease.InQuad).SetLink(marker.gameObject);

                SpriteRenderer cork = Spawn("Cork", _cfg.CorkSprite, _cfg.CorkColor, layer, order + 5);
                float size = _cfg.CorkSprite != null ? _cfg.CorkSize / Mathf.Max(0.01f, _cfg.CorkSprite.bounds.size.y) : _cfg.CorkSize;
                cork.transform.localScale = Vector3.one * size;
                cork.transform.position = start;

                GameObject source = _owner.gameObject;
                float t = 0f;
                DOTween.To(() => t, v =>
                    {
                        t = v;
                        Vector2 p = Vector2.Lerp(start, landing, v) + Vector2.up * (_cfg.ArcHeight * 4f * v * (1f - v));
                        cork.transform.position = p;
                        cork.transform.rotation = Quaternion.Euler(0f, 0f, v * 540f);
                    }, 1f, _cfg.FlightSeconds)
                    .SetEase(Ease.Linear).SetLink(cork.gameObject)
                    .OnComplete(() =>
                    {
                        Impact(landing, target, source);
                        Object.Destroy(cork.gameObject);
                        Object.Destroy(marker.gameObject);
                    });
            }

            private void Impact(Vector2 point, Transform target, GameObject source)
            {
                if (_cfg.ImpactShake != null) _cfg.ImpactShake.Raise(_cfg.ImpactShakeRequest);
                if (target == null || Vector2.Distance(target.position, point) > _cfg.ImpactRadius) return;
                if (!target.TryGetComponent(out IDamageable damageable)) return;
                Vector2 dir = ((Vector2)target.position - point).normalized;
                if (dir == Vector2.zero) dir = Vector2.down;
                damageable.TakeDamage(new DamageInfo(_cfg.ImpactDamage, dir, _cfg.ImpactKnockback, point, Faction.Enemy, source));
            }

            private static SpriteRenderer Spawn(string name, Sprite sprite, Color color, int layer, int order)
            {
                var sr = new GameObject(name).AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = color;
                sr.sortingLayerID = layer;
                sr.sortingOrder = order;
                return sr;
            }

            public void OnStunned()
            {
                _fireAt = -1f;
                if (!Phased) return;
                // A stun while airborne still brings it down where it was heading.
                if (_phase == Phase.Up || _phase == Phase.Warn) { BeginDrop(); HorseImpact(); }
                else if (_phase == Phase.Drop) HorseImpact();
                ToStand();
            }
            public void OnCollision(Collision2D collision) { }
        }
    }
}
