using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Core.Timing;
using Elevator.Core.Feel;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Madam Velour, the feathered end boss of the fur room. She never moves: she sits in the gap
    /// between the fur clumps and fights with her arms and her goo. Her hand slams down at the far
    /// end of the room, then drags back toward her along a marked lane: whoever it catches is pushed
    /// ahead of it, hurt on the way and stunned against her wall (a dash breaks free). Between drags
    /// she lobs sticky orange goo that leaves a slowing puddle. Below the enrage threshold both eyes
    /// burn red (the left eye layer swaps), she drags twice in a row and throws goo in volleys.
    /// Her room (<see cref="VelourArena"/>) gives the floor and plays her defeat.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Velour", fileName = "Behaviour_Velour")]
    public sealed class VelourBehaviourSO : EnemyBehaviourSO
    {
        [Header("Flow")]
        [Min(0f)] public float IntroDelay = 1.6f;
        [Min(0f)] public float RecoverSeconds = 1.1f;
        [Min(0f)] public float EnragedRecoverSeconds = 0.6f;
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;

        [Header("Eyes (separate layers on the body canvas)")]
        public Sprite EyeLeftNormal;
        public Sprite EyeLeftRed;
        public Sprite EyeRightRed;
        public Color EnrageFlashColor = new Color(1f, 0.35f, 0.3f);

        [Header("Hand drag")]
        public Sprite LeftArmSprite;
        public Sprite RightArmSprite;
        [Tooltip("Palm to shoulder in the arm sprite (world units at scale 1); the sprite pivot is the palm.")]
        public Vector2 LeftArmReach;
        public Vector2 RightArmReach;
        [Tooltip("Where each arm leaves her body, from the boss root (LeftArm.PNG comes from her left = screen right).")]
        public Vector2 LeftArmShoulder = new Vector2(2.2f, 0.3f);
        public Vector2 RightArmShoulder = new Vector2(-2.2f, 0.3f);
        [Tooltip("The arm grows with the reach; past these it tucks behind her fur instead.")]
        [Min(0.1f)] public float ArmMinScale = 0.45f;
        [Min(0.1f)] public float ArmMaxScale = 1.3f;
        [Tooltip("Width of the lane the hand sweeps.")]
        [Min(0.5f)] public float LaneWidth = 2.6f;
        [Tooltip("How far above the room's far (bottom) edge the hand lands.")]
        [Min(0f)] public float FarMargin = 1.4f;
        [Tooltip("The hand stops this far below her wall (the top edge of the floor).")]
        [Min(0f)] public float WallMargin = 0.6f;
        [Min(0f)] public float DragTelegraph = 0.95f;
        [Min(0f)] public float EnragedDragTelegraph = 0.7f;
        [Tooltip("The hand rests at the far end for a moment before the pull.")]
        [Min(0f)] public float DragLandHold = 0.35f;
        [Min(0.1f)] public float DragSeconds = 1.25f;
        [Min(0.1f)] public float EnragedDragSeconds = 0.9f;
        [Tooltip("How far along the lane (above and below the palm) the hand catches.")]
        [Min(0.1f)] public float GrabReach = 1f;
        [Tooltip("The player is pushed this far ahead of the palm (toward the wall).")]
        public float CarryOffset = 0.55f;
        [Min(0f)] public float LandDamage = 14f;
        [Min(0f)] public float DragDamage = 5f;
        [Min(0.05f)] public float DragTickSeconds = 0.35f;
        [Min(0f)] public float WallSlamDamage = 16f;
        [Min(0f)] public float WallStunSeconds = 1.3f;
        [Min(0f)] public float WallKnockback = 7f;
        [Tooltip("A carried player who moves this far on their own (a dash) breaks free.")]
        [Min(0.05f)] public float BreakFreeDistance = 0.3f;
        [Min(1)] public int EnragedDrags = 2;
        public Color SlamAreaColor = new Color(1f, 0.15f, 0.25f, 0.26f);
        public Color SlamEdgeColor = new Color(1f, 0.32f, 0.38f, 0.95f);
        [Min(0f)] public float SlamHitStop = 0.12f;
        [Min(0)] public int DebrisCount = 12;
        public Color DebrisColor = new Color(0.3f, 0.16f, 0.5f, 1f);

        [Header("Goo")]
        public Sprite GooSprite;
        [Min(0.1f)] public float GooWidth = 1.1f;
        [Min(0.1f)] public float GooFlight = 0.9f;
        [Min(0f)] public float GooArc = 3f;
        [Min(1)] public int GooShots = 1;
        [Min(1)] public int EnragedGooShots = 3;
        [Min(0f)] public float GooSpread = 2.4f;
        [Min(0f)] public float GooStagger = 0.2f;
        [Min(0.1f)] public float GooRadius = 1f;
        [Min(0f)] public float GooDamage = 12f;
        [Min(0f)] public float GooKnockback = 5f;
        [Min(0f)] public float PuddleSeconds = 5f;
        [Min(0.1f)] public float PuddleRadius = 1.15f;
        [Range(0.1f, 1f)] public float PuddleSlow = 0.45f;
        public Color GooMarkerColor = new Color(1f, 0.6f, 0.15f, 0.4f);
        [Tooltip("Where the goo leaves her, from the boss root.")]
        public Vector2 GooMouth = new Vector2(0f, -0.8f);

        [Header("Feedback")]
        [Tooltip("Soft white disc for markers, rings and debris.")]
        public Sprite MarkerSprite;
        [Tooltip("Plain white square for the slam rectangle.")]
        public Sprite SquareSprite;
        public Material MarkerMaterial;
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest SlamShake = new CameraShakeRequest(0.32f, 0.45f);
        public CameraShakeRequest WallShake = new CameraShakeRequest(0.45f, 0.4f);
        public CameraShakeRequest GooShake = new CameraShakeRequest(0.12f, 0.15f);
        public CameraShakeRequest EnrageShake = new CameraShakeRequest(0.5f, 0.4f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, Busy, Recover }

        private sealed class Puddle
        {
            public SpriteRenderer Sprite;
            public float Ends;
        }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly VelourBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly List<GameObject> _spawned = new List<GameObject>();
            private readonly List<Puddle> _puddles = new List<Puddle>();
            private SpriteRenderer _eyeLeft, _eyeRight;
            private Phase _phase = Phase.Intro;
            private float _phaseEnds;
            private int _attackIndex;
            private bool _enraged, _dead;
            private Transform _slowTarget;
            private ISlowable _slowable;
            private readonly VelourArena _arena;

            // The player the dragging hand holds (null when nobody is caught).
            private Rigidbody2D _carried;
            private Vector2 _carriedAt;
            private float _nextDragTick;
            private bool _brokeFree;
            private float _holdMaxY;

            public Runtime(VelourBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phaseEnds = Time.time + cfg.IntroDelay;
                owner.Motor.SetImmovable(true);
                if (owner.Shadow != null) owner.Shadow.enabled = false; // she sits in the wall gap, not on the floor
                if (owner.Body != null)
                {
                    _eyeLeft = AddEye("Eye_Left", cfg.EyeLeftNormal);
                    _eyeRight = AddEye("Eye_Right", cfg.EyeRightRed);
                }
                _arena = owner.GetComponentInParent<VelourArena>();
                if (_arena != null) _arena.BeginFight();
                owner.Died += _ =>
                {
                    Cleanup();
                    if (_arena != null) _arena.Defeated();
                };
            }

            private SpriteRenderer AddEye(string name, Sprite sprite)
            {
                if (sprite == null) return null;
                // Eye layers share the body's canvas pivot: at the body's origin they sit on the face.
                var go = new GameObject(name);
                go.transform.SetParent(_owner.Body.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerID = _owner.Body.sortingLayerID;
                sr.sortingOrder = _owner.Body.sortingOrder + 1;
                return sr;
            }

            private bool BelowThreshold => _owner.Health != null && _owner.Health.Current <= _owner.Health.Max * _cfg.EnrageHealthFraction;
            private Vector2 Root => _owner.transform.position;
            private int ArmOrder => _owner.Body != null ? _owner.Body.sortingOrder + 2 : 12;
            // The arm is drawn behind her, so its shoulder end tucks into her fur at any reach.
            private int ArmBehindOrder => _owner.Body != null ? _owner.Body.sortingOrder - 1 : 9;

            public void Tick(float dt)
            {
                if (_dead) return;
                _owner.Motor.Stop();
                TickPuddles();
                if (!_enraged && BelowThreshold) Enrage();

                switch (_phase)
                {
                    case Phase.Intro:
                    case Phase.Recover:
                        if (Time.time >= _phaseEnds) StartAttack();
                        break;
                }
            }

            public void OnStunned() { }
            public void OnCollision(Collision2D collision) { }

            private void StartAttack()
            {
                Transform target = _owner.Target;
                if (target == null) { _phaseEnds = Time.time + 0.5f; return; }
                _phase = Phase.Busy;
                if (_attackIndex++ % 2 == 0) BeginDrag(_enraged ? _cfg.EnragedDrags : 1);
                else BeginGoo();
            }

            private void Recover()
            {
                if (_dead) return;
                _phase = Phase.Recover;
                _phaseEnds = Time.time + (_enraged ? _cfg.EnragedRecoverSeconds : _cfg.RecoverSeconds);
            }

            // ---------------------------------------------------------------- enrage

            private void Enrage()
            {
                _enraged = true;
                if (_eyeLeft != null && _cfg.EyeLeftRed != null) _eyeLeft.sprite = _cfg.EyeLeftRed;
                foreach (SpriteRenderer eye in new[] { _eyeLeft, _eyeRight })
                {
                    if (eye == null) continue;
                    eye.transform.DOKill();
                    eye.transform.localScale = Vector3.one;
                    eye.transform.DOPunchScale(Vector3.one * 0.35f, 0.5f, 6, 0.6f).SetLink(eye.gameObject);
                    // A slow glow: the red eyes keep pulsing for the rest of the fight.
                    DOTween.To(() => eye.color, c => eye.color = c, new Color(1f, 0.7f, 0.7f, 1f), 0.6f)
                        .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(eye.gameObject);
                }
                BossFx.Flash(_owner, _cfg.EnrageFlashColor, 0.5f);
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, Root + _cfg.GooMouth, 5f, new Color(1f, 0.2f, 0.2f, 0.6f), _cfg.MarkerMaterial, 0.6f);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.EnrageShake);
            }

            // ---------------------------------------------------------------- hand drag

            /// <summary>The floor she reaches over (from her room; a fallback below her otherwise).</summary>
            private Rect Floor => _arena != null
                ? _arena.Floor
                : new Rect(Root.x - 7f, Root.y - 12f, 14f, 9f);

            private void BeginDrag(int remaining)
            {
                if (_dead) return;
                Transform target = _owner.Target;
                if (target == null) { Recover(); return; }

                // A lane at the player's column, from the room's far end up to her wall.
                Rect floor = Floor;
                float half = _cfg.LaneWidth * 0.5f;
                float x = Mathf.Clamp(target.position.x, floor.xMin + half, floor.xMax - half);
                var far = new Vector2(x, floor.yMin + _cfg.FarMargin);
                var wall = new Vector2(x, WallY(x, floor));
                _holdMaxY = wall.y + _cfg.CarryOffset;

                // The arm on the player's side reaches (LeftArm.PNG leaves from screen right).
                bool rightSide = x >= Root.x;
                Sprite sprite = rightSide ? _cfg.LeftArmSprite : _cfg.RightArmSprite;
                Vector2 reach = rightSide ? _cfg.LeftArmReach : _cfg.RightArmReach;
                Vector2 shoulder = Root + (rightSide ? _cfg.LeftArmShoulder : _cfg.RightArmShoulder);
                if (sprite == null || reach.sqrMagnitude < 0.01f) { Recover(); return; }

                var armGo = Track(new GameObject("Velour_Arm"));
                var arm = armGo.AddComponent<SpriteRenderer>();
                arm.sprite = sprite;
                arm.sortingOrder = ArmBehindOrder;
                arm.color = new Color(1f, 1f, 1f, 0f);
                Transform t = armGo.transform;

                GameObject lane = LaneMarker(far, wall);
                AttackFx.Glint(_owner, _cfg.SlamEdgeColor, 2f);
                float tele = _enraged ? _cfg.EnragedDragTelegraph : _cfg.DragTelegraph;
                float drag = _enraged ? _cfg.EnragedDragSeconds : _cfg.DragSeconds;
                Vector2 up = (shoulder - far).normalized;
                Vector2 hover = far + up * 1.6f;
                Vector2 tucked = new Vector2(x, Mathf.Min(wall.y, shoulder.y) - 0.2f);
                Vector2 palm = tucked;
                float squash = 1f;
                void Pose() => PoseArm(t, palm, shoulder, reach, squash);
                Pose();
                _carried = null;
                _brokeFree = false;

                DOTween.Sequence().SetLink(armGo)
                    // Out over the far end of the room.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, hover, tele * 0.6f).SetEase(Ease.OutCubic))
                    .Join(DOTween.To(() => arm.color, c => arm.color = c, Color.white, 0.2f))
                    // Wind-up: a little higher and squashed.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, hover + up * 0.4f, tele * 0.4f).SetEase(Ease.OutQuad))
                    .Join(DOTween.To(() => squash, v => { squash = v; Pose(); }, 0.9f, tele * 0.4f))
                    // Slam down at the far end.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, far, 0.07f).SetEase(Ease.InQuad))
                    .Join(DOTween.To(() => squash, v => { squash = v; Pose(); }, 1.1f, 0.07f))
                    .AppendCallback(() => LandImpact(far))
                    .Append(DOTween.To(() => squash, v => { squash = v; Pose(); }, 1f, 0.15f).SetEase(Ease.OutBack))
                    .AppendInterval(_cfg.DragLandHold)
                    // The drag: slow to start, faster as it nears her wall.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); DragTick(palm); }, wall, drag).SetEase(Ease.InQuad))
                    .AppendCallback(() => WallImpact(wall, lane))
                    .AppendInterval(0.3f)
                    // Back into her fur.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, tucked + Vector2.up * 0.6f, 0.4f).SetEase(Ease.InCubic))
                    .Join(DOTween.To(() => arm.color, c => arm.color = c, new Color(1f, 1f, 1f, 0f), 0.25f).SetDelay(0.15f))
                    .OnComplete(() =>
                    {
                        Untrack(armGo);
                        if (remaining > 1) BeginDrag(remaining - 1);
                        else Recover();
                    })
                    .OnKill(Release);
            }

            // Where the hand stops: short of her wall, and short of her own body (her collider hangs
            // over the top of the floor) so the crushed player is not shoved out sideways.
            private float WallY(float x, Rect floor)
            {
                float y = floor.yMax - _cfg.WallMargin;
                if (_owner.TryGetComponent(out CircleCollider2D circle) && circle.enabled)
                {
                    Vector2 c = circle.bounds.center;
                    float r = circle.bounds.extents.x;
                    float dx = Mathf.Abs(x - c.x);
                    if (dx < r) y = Mathf.Min(y, c.y - Mathf.Sqrt(r * r - dx * dx) - 0.5f - _cfg.CarryOffset);
                }
                return Mathf.Max(y, floor.yMin + _cfg.FarMargin + 1f);
            }

            // Palm on the point, pointing back at the shoulder; longer reach = bigger arm (clamped,
            // the rest hides behind her).
            private void PoseArm(Transform arm, Vector2 palm, Vector2 shoulder, Vector2 reach, float squash)
            {
                Vector2 toShoulder = shoulder - palm;
                Vector2 dir = toShoulder.sqrMagnitude > 0.01f ? toShoulder.normalized : Vector2.up;
                float scale = Mathf.Clamp(toShoulder.magnitude / reach.magnitude, _cfg.ArmMinScale, _cfg.ArmMaxScale);
                arm.position = palm;
                arm.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(reach, dir));
                arm.localScale = new Vector3(scale * (2f - squash), scale * squash, 1f);
            }

            // The lane the hand will sweep: a long rectangle from the far end up to her wall.
            private GameObject LaneMarker(Vector2 far, Vector2 wall)
            {
                var root = Track(new GameObject("Velour_DragLane"));
                float bottom = far.y - _cfg.GrabReach;
                float top = wall.y + _cfg.GrabReach * 0.5f;
                var size = new Vector2(_cfg.LaneWidth, top - bottom);
                root.transform.position = new Vector2(far.x, (top + bottom) * 0.5f);
                SpriteRenderer fill = Quad(root.transform, "Fill", Vector2.zero, size, _cfg.SlamAreaColor);
                const float edge = 0.08f;
                Quad(root.transform, "Edge_B", new Vector2(0f, -size.y * 0.5f), new Vector2(size.x, edge), _cfg.SlamEdgeColor);
                Quad(root.transform, "Edge_L", new Vector2(-size.x * 0.5f, 0f), new Vector2(edge, size.y), _cfg.SlamEdgeColor);
                Quad(root.transform, "Edge_R", new Vector2(size.x * 0.5f, 0f), new Vector2(edge, size.y), _cfg.SlamEdgeColor);
                // Chevrons pointing at her: the way you get dragged.
                for (float y = bottom + 1.2f; y < top - 0.6f; y += 1.6f)
                {
                    SpriteRenderer a = Quad(root.transform, "Arrow_L", new Vector2(-0.28f, y - root.transform.position.y), new Vector2(0.75f, 0.1f), _cfg.SlamEdgeColor);
                    a.transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
                    SpriteRenderer b = Quad(root.transform, "Arrow_R", new Vector2(0.28f, y - root.transform.position.y), new Vector2(0.75f, 0.1f), _cfg.SlamEdgeColor);
                    b.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
                }
                root.transform.localScale = new Vector3(0.4f, 1f, 1f);
                root.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(root);
                Color faded = new Color(_cfg.SlamAreaColor.r, _cfg.SlamAreaColor.g, _cfg.SlamAreaColor.b, _cfg.SlamAreaColor.a * 0.45f);
                DOTween.To(() => fill.color, c => fill.color = c, faded, 0.18f).SetLoops(-1, LoopType.Yoyo).SetLink(root);
                return root;
            }

            private SpriteRenderer Quad(Transform parent, string name, Vector2 local, Vector2 size, Color color)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = local;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cfg.SquareSprite;
                if (_cfg.MarkerMaterial != null) sr.sharedMaterial = _cfg.MarkerMaterial;
                sr.color = color;
                sr.sortingOrder = (_owner.Body != null ? _owner.Body.sortingOrder : 10) - 8;
                Vector2 spriteSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
                go.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
                return sr;
            }

            private void LandImpact(Vector2 at)
            {
                if (_dead) return;
                GameTime.HitStop(_cfg.SlamHitStop);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.SlamShake);
                Color ring = new Color(0.85f, 0.6f, 1f, 0.7f);
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, at, _cfg.LaneWidth, ring, _cfg.MarkerMaterial, 0.3f);
                DOVirtual.DelayedCall(0.08f, () => BossFx.Shockwave(_owner, _cfg.MarkerSprite, at, _cfg.LaneWidth * 1.3f, ring, _cfg.MarkerMaterial, 0.3f))
                    .SetLink(_owner.gameObject);
                Debris(at);
                // Right under the hand: hurt, and caught for the drag.
                if (InHand(at, out Transform target))
                {
                    Hurt(target, _cfg.LandDamage, Vector2.up, 0f, at);
                    Grab(target);
                }
            }

            private bool InHand(Vector2 palm, out Transform target)
            {
                target = _owner.Target;
                if (target == null) return false;
                Vector2 d = (Vector2)target.position - palm;
                return Mathf.Abs(d.x) <= _cfg.LaneWidth * 0.5f && d.y >= -_cfg.GrabReach && d.y <= _cfg.GrabReach + _cfg.CarryOffset;
            }

            private void Grab(Transform target)
            {
                if (_carried != null || _brokeFree) return;
                _carried = target.GetComponentInParent<Rigidbody2D>();
                if (_carried == null) return;
                _carriedAt = _carried.position;
                _nextDragTick = Time.time + _cfg.DragTickSeconds;
            }

            private void Release() => _carried = null;

            // Every frame of the pull: catch whoever the hand sweeps over, push them ahead of it.
            private void DragTick(Vector2 palm)
            {
                if (_dead) return;
                if (_carried == null)
                {
                    if (InHand(palm, out Transform target)) Grab(target);
                    if (_carried == null) return;
                    Hurt(target, _cfg.DragDamage, Vector2.up, 0f, palm);
                }

                // A dash (or any shove) moved them since the last frame: they slipped out.
                if ((_carried.position - _carriedAt).magnitude > _cfg.BreakFreeDistance)
                {
                    _carried = null;
                    _brokeFree = true;
                    return;
                }

                var hold = new Vector2(palm.x, Mathf.Min(palm.y + _cfg.CarryOffset, _holdMaxY));
                _carried.position = hold;
                _carried.linearVelocity = Vector2.zero;
                _carriedAt = hold;
                if (_carried.TryGetComponent(out IStunnable stunnable)) stunnable.Stun(0.12f); // no walking out of the grip
                if (Time.time >= _nextDragTick)
                {
                    _nextDragTick = Time.time + _cfg.DragTickSeconds;
                    Hurt(_carried.transform, _cfg.DragDamage, Vector2.up, 0f, palm);
                }
            }

            // The hand reaches her wall: whoever it still holds is crushed into it and stunned.
            private void WallImpact(Vector2 at, GameObject lane)
            {
                Untrack(lane);
                if (_dead) return;
                Rigidbody2D carried = _carried;
                _carried = null;
                if (carried == null)
                {
                    if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.GooShake);
                    return;
                }
                GameTime.HitStop(_cfg.SlamHitStop * 1.5f);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.WallShake);
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, carried.position, 2.2f, new Color(1f, 0.9f, 0.5f, 0.8f), _cfg.MarkerMaterial, 0.3f);
                Debris(carried.position);
                Hurt(carried.transform, _cfg.WallSlamDamage, Vector2.down, _cfg.WallKnockback, at);
                if (carried.TryGetComponent(out IStunnable stunnable)) stunnable.Stun(_cfg.WallStunSeconds);
            }

            private void Hurt(Transform target, float amount, Vector2 dir, float knockback, Vector2 at)
            {
                if (target == null || amount <= 0f) return;
                IDamageable damageable = target.GetComponentInParent<IDamageable>();
                damageable?.TakeDamage(new DamageInfo(amount, dir, knockback, at, Faction.Enemy, _owner.gameObject));
            }

            private void Debris(Vector2 at)
            {
                for (int i = 0; i < _cfg.DebrisCount; i++)
                {
                    var go = new GameObject("Velour_Debris");
                    go.transform.position = at + Random.insideUnitCircle * 0.4f;
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _cfg.MarkerSprite;
                    if (_cfg.MarkerMaterial != null) sr.sharedMaterial = _cfg.MarkerMaterial;
                    sr.color = Color.Lerp(_cfg.DebrisColor, Color.white, Random.Range(0f, 0.3f));
                    sr.sortingOrder = ArmOrder + 1;
                    float size = Random.Range(0.12f, 0.3f);
                    Vector2 spriteSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
                    go.transform.localScale = new Vector3(size / spriteSize.x, size / spriteSize.y, 1f);
                    Vector2 fly = Random.insideUnitCircle.normalized * Random.Range(1.2f, 3.2f);
                    float life = Random.Range(0.35f, 0.55f);
                    go.transform.DOMove(at + fly, life).SetEase(Ease.OutQuad).SetLink(go);
                    DOTween.To(() => sr.color, c => sr.color = c, new Color(sr.color.r, sr.color.g, sr.color.b, 0f), life)
                        .SetEase(Ease.InQuad).SetLink(go).OnComplete(() => Object.Destroy(go));
                }
            }

            // ---------------------------------------------------------------- goo

            private void BeginGoo()
            {
                Transform target = _owner.Target;
                if (target == null) { Recover(); return; }
                int shots = _enraged ? _cfg.EnragedGooShots : _cfg.GooShots;
                for (int i = 0; i < shots; i++)
                {
                    int index = i;
                    DOVirtual.DelayedCall(i * _cfg.GooStagger, () =>
                    {
                        Transform tr = _owner.Target;
                        if (_dead || tr == null) return;
                        Vector2 land = (Vector2)tr.position + (index == 0 ? Vector2.zero : Random.insideUnitCircle * _cfg.GooSpread);
                        Throw(land);
                    }).SetLink(_owner.gameObject);
                }
                DOVirtual.DelayedCall((shots - 1) * _cfg.GooStagger + _cfg.GooFlight + 0.3f, Recover).SetLink(_owner.gameObject);
            }

            private void Throw(Vector2 land)
            {
                Vector2 start = Root + _cfg.GooMouth;
                SpriteRenderer marker = BossFx.Marker(_owner, _cfg.MarkerSprite, land, _cfg.GooRadius * 0.3f, _cfg.GooMarkerColor, _cfg.MarkerMaterial);
                Track(marker.gameObject);
                marker.transform.DOScale(BossFx.MarkerScale(marker, _cfg.GooRadius), _cfg.GooFlight).SetEase(Ease.OutQuad).SetLink(marker.gameObject);

                var blob = Track(new GameObject("Velour_Goo"));
                var sr = blob.AddComponent<SpriteRenderer>();
                sr.sprite = _cfg.GooSprite;
                sr.sortingOrder = ArmOrder + 1;
                float baseScale = sr.sprite != null ? _cfg.GooWidth / sr.sprite.bounds.size.x : 1f;
                blob.transform.position = start;
                blob.transform.localScale = Vector3.one * baseScale * 0.5f;
                FxKit.Halo(blob.transform, FxKit.Alpha(new Color(1f, 0.6f, 0.2f), 0.55f),
                           sr.sprite != null ? sr.sprite.bounds.size.x * 1.9f : 1.5f, sr.sortingLayerID, sr.sortingOrder - 1, 0.15f);
                blob.transform.DOScale(baseScale, _cfg.GooFlight * 0.4f).SetEase(Ease.OutBack).SetLink(blob);
                float spin = Random.Range(-240f, 240f);
                DOVirtual.Float(0f, 1f, _cfg.GooFlight, v =>
                    {
                        if (blob == null) return;
                        blob.transform.position = Vector2.Lerp(start, land, v) + Vector2.up * (_cfg.GooArc * 4f * v * (1f - v));
                        blob.transform.rotation = Quaternion.Euler(0f, 0f, spin * v);
                    })
                    .SetEase(Ease.Linear).SetLink(blob)
                    .OnComplete(() =>
                    {
                        Untrack(blob);
                        Untrack(marker.gameObject);
                        GooLand(land);
                    });
            }

            private void GooLand(Vector2 at)
            {
                if (_dead) return;
                BossFx.HitTarget(_owner, at, _cfg.GooRadius, _cfg.GooDamage, _cfg.GooKnockback);
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, at, _cfg.GooRadius * 1.3f, new Color(1f, 0.65f, 0.2f, 0.7f), _cfg.MarkerMaterial, 0.25f);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.GooShake);

                // Sticky puddle: a flattened splat that slows whoever wades through it.
                var go = new GameObject("Velour_GooPuddle");
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cfg.GooSprite;
                sr.color = new Color(1f, 0.9f, 0.8f, 0.9f);
                sr.sortingOrder = (_owner.Body != null ? _owner.Body.sortingOrder : 10) - 9;
                float w = sr.sprite != null ? _cfg.PuddleRadius * 2f / sr.sprite.bounds.size.x : 1f;
                var full = new Vector3(w, w * 0.6f, 1f);
                go.transform.localScale = new Vector3(w * 0.4f, w * 0.2f, 1f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
                go.transform.DOScale(full, 0.22f).SetEase(Ease.OutBack).SetLink(go);
                _puddles.Add(new Puddle { Sprite = sr, Ends = Time.time + _cfg.PuddleSeconds });
            }

            private void TickPuddles()
            {
                if (_puddles.Count == 0) return;
                Transform target = _owner.Target;
                if (target != _slowTarget)
                {
                    _slowTarget = target;
                    _slowable = target != null ? target.GetComponentInParent<ISlowable>() : null;
                }
                for (int i = _puddles.Count - 1; i >= 0; i--)
                {
                    Puddle p = _puddles[i];
                    if (p.Sprite == null) { _puddles.RemoveAt(i); continue; }
                    if (Time.time >= p.Ends)
                    {
                        _puddles.RemoveAt(i);
                        FadeAndDestroy(p.Sprite, 0.4f);
                        continue;
                    }
                    if (_slowable != null && Vector2.Distance(target.position, p.Sprite.transform.position) <= _cfg.PuddleRadius)
                        _slowable.Slow(_cfg.PuddleSlow, 0.15f);
                }
            }

            // ---------------------------------------------------------------- bookkeeping

            private GameObject Track(GameObject go)
            {
                _spawned.Add(go);
                return go;
            }

            private void Untrack(GameObject go)
            {
                _spawned.Remove(go);
                if (go != null) Object.Destroy(go);
            }

            private static void FadeAndDestroy(SpriteRenderer sr, float seconds)
            {
                if (sr == null) return;
                GameObject go = sr.gameObject;
                go.transform.DOKill();
                DOTween.To(() => sr.color, c => sr.color = c, new Color(sr.color.r, sr.color.g, sr.color.b, 0f), seconds)
                    .SetLink(go).OnComplete(() => Object.Destroy(go));
            }

            private void Cleanup()
            {
                _dead = true;
                _carried = null;
                foreach (GameObject go in _spawned) if (go != null) Object.Destroy(go);
                _spawned.Clear();
                foreach (Puddle p in _puddles) FadeAndDestroy(p.Sprite, 0.5f);
                _puddles.Clear();
            }
        }
    }
}
