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
    /// between the fur clumps and fights with two floating gloves and her goo. The hands hover at
    /// her sides. One slams down at the far end of the room, then drags back toward her along a
    /// marked lane: whoever it catches is pushed ahead of it, hurt on the way and stunned against
    /// her wall (a dash breaks free). Both hands flank the player and clap shut across a marked
    /// band. Between hand attacks she lobs sticky orange goo that leaves a slowing, burning puddle. Below the
    /// enrage threshold both eyes burn red (the left eye layer swaps), she drags and claps twice in
    /// a row and throws goo in volleys.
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

        [Header("Floating hands")]
        [Tooltip("her left hand (shown on screen right) and her right hand, pivot in the middle.")]
        public Sprite LeftHandSprite;
        public Sprite RightHandSprite;
        [Min(0.2f)] public float HandHeight = 2.8f;
        [Tooltip("Where each hand hovers while idle, from the boss root (her left = screen right).")]
        public Vector2 LeftHandRest = new Vector2(4.4f, -3.9f);
        public Vector2 RightHandRest = new Vector2(-4.4f, -3.9f);
        [Min(0f)] public float HandBob = 0.18f;

        [Header("Clap")]
        [Tooltip("How far to each side of the player the hands wait before clapping shut.")]
        [Min(0.5f)] public float ClapGap = 3.4f;
        [Tooltip("Height of the band the clap hits.")]
        [Min(0.2f)] public float ClapHeight = 1.3f;
        [Min(0f)] public float ClapTelegraph = 0.85f;
        [Min(0f)] public float EnragedClapTelegraph = 0.6f;
        [Min(0f)] public float ClapDamage = 16f;
        [Min(0f)] public float ClapKnockback = 6f;
        [Min(1)] public int EnragedClaps = 2;

        [Header("Hand drag")]
        [Tooltip("Old stretched-arm art (no longer drawn; the floating hands replace it).")]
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
        [Tooltip("The goo burns: damage dealt to whoever stands in a puddle, once per tick.")]
        [Min(0f)] public float PuddleBurnDamage = 5f;
        [Min(0.1f)] public float PuddleBurnTick = 0.5f;
        public Color PuddleBurnColor = new Color(1f, 0.55f, 0.12f, 1f);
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
            public float Seed;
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
            private float _nextBurn;
            private bool _wasBurning;

            // The player the dragging hand holds (null when nobody is caught).
            private Rigidbody2D _carried;
            private Vector2 _carriedAt;
            private float _nextDragTick;
            private bool _brokeFree;
            private float _holdMaxY;

            private sealed class Hand
            {
                public Transform T;
                public SpriteRenderer Sr;
                public Vector2 Rest;   // from the boss root
                public float Scale, Seed;
                public bool Busy;
            }

            // Her left hand floats on screen right, her right hand on screen left.
            private Hand _leftHand, _rightHand;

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
                _leftHand = MakeHand("Velour_Hand_Left", cfg.LeftHandSprite, cfg.LeftHandRest, 0f);
                _rightHand = MakeHand("Velour_Hand_Right", cfg.RightHandSprite, cfg.RightHandRest, 1.7f);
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
            // The hands pass over the room's cages and props (and the player they grab).
            private const int HandOrder = 30;

            public void Tick(float dt)
            {
                if (_dead) return;
                _owner.Motor.Stop();
                TickPuddles();
                IdleHands();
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
                switch (_attackIndex++ % 3)
                {
                    case 0: BeginDrag(_enraged ? _cfg.EnragedDrags : 1); break;
                    case 1: BeginGoo(); break;
                    default: BeginClap(_enraged ? _cfg.EnragedClaps : 1); break;
                }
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

                // The hand on the player's side does it (her left hand floats on screen right).
                Hand hand = x >= Root.x ? _leftHand : _rightHand;
                if (hand == null || hand.Busy) hand = hand == _leftHand ? _rightHand : _leftHand;
                if (hand == null || hand.Busy) { Recover(); return; }
                hand.Busy = true;

                GameObject lane = LaneMarker(far, wall);
                AttackFx.Glint(_owner, _cfg.SlamEdgeColor, 2f);
                float tele = _enraged ? _cfg.EnragedDragTelegraph : _cfg.DragTelegraph;
                float drag = _enraged ? _cfg.EnragedDragSeconds : _cfg.DragSeconds;
                Vector2 hover = far + Vector2.up * 1.8f;
                Vector2 palm = HandPalm(hand);
                float squash = 1f;
                void Pose() => PoseHand(hand, palm, squash, 0f);
                _carried = null;
                _brokeFree = false;

                hand.T.DOKill();
                bool finished = false;
                DOTween.Sequence().SetLink(hand.T.gameObject)
                    // Glides out over the far end of the room.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, hover, tele * 0.6f).SetEase(Ease.InOutCubic))
                    // Wind-up: a little higher, fingers bunched.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, hover + Vector2.up * 0.5f, tele * 0.4f).SetEase(Ease.OutQuad))
                    .Join(DOTween.To(() => squash, v => { squash = v; Pose(); }, 0.88f, tele * 0.4f))
                    // Slam down at the far end.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, far, 0.07f).SetEase(Ease.InQuad))
                    .Join(DOTween.To(() => squash, v => { squash = v; Pose(); }, 1.15f, 0.07f))
                    .AppendCallback(() => LandImpact(far))
                    .Append(DOTween.To(() => squash, v => { squash = v; Pose(); }, 1f, 0.15f).SetEase(Ease.OutBack))
                    .AppendInterval(_cfg.DragLandHold)
                    // The drag: slow to start, faster as it nears her wall.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); DragTick(palm); }, wall, drag).SetEase(Ease.InQuad))
                    .AppendCallback(() => WallImpact(wall, lane))
                    .AppendInterval(0.3f)
                    // Back to her side.
                    .Append(DOTween.To(() => palm, v => { palm = v; Pose(); }, Root + hand.Rest, 0.5f).SetEase(Ease.InOutCubic))
                    .OnComplete(() =>
                    {
                        finished = true;
                        hand.Busy = false;
                        if (remaining > 1) BeginDrag(remaining - 1);
                        else Recover();
                    })
                    .OnKill(() =>
                    {
                        if (finished) return; // completed: the next attack may already own the hand
                        Release();
                        hand.Busy = false;
                    });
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

            // ---------------------------------------------------------------- hands

            private Hand MakeHand(string name, Sprite sprite, Vector2 rest, float seed)
            {
                if (sprite == null) return null;
                var go = new GameObject(name);
                go.transform.position = Root + rest;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                if (_owner.Body != null) sr.sortingLayerID = _owner.Body.sortingLayerID;
                sr.sortingOrder = HandOrder;
                // Unlit: the hands must read against her dark fur and the dim floor.
                if (_cfg.MarkerMaterial != null) sr.sharedMaterial = _cfg.MarkerMaterial;
                var hand = new Hand { T = go.transform, Sr = sr, Rest = rest, Seed = seed,
                                      Scale = _cfg.HandHeight / Mathf.Max(0.01f, sprite.bounds.size.y) };
                go.transform.localScale = Vector3.one * hand.Scale * 0.6f;
                sr.color = new Color(1f, 1f, 1f, 0f);
                // Rise into place as the fight opens.
                go.transform.DOScale(hand.Scale, 0.6f).SetEase(Ease.OutBack).SetDelay(0.3f + seed * 0.1f).SetLink(go);
                DOTween.To(() => sr.color, c => sr.color = c, Color.white, 0.5f).SetDelay(0.3f + seed * 0.1f).SetLink(go);
                // A faint violet glow under each hand: they float.
                // Her claws are as dark as her fur: a bright violet-pink glow behind them keeps them readable.
                FxKit.Halo(go.transform, FxKit.Alpha(new Color(0.95f, 0.5f, 1f), 0.75f),
                           sprite.bounds.size.y * 1.45f, sr.sortingLayerID, sr.sortingOrder - 1, 0.1f);
                return hand;
            }

            // Idle hands drift beside her, each on its own beat.
            private void IdleHands()
            {
                float t = Time.time;
                foreach (Hand h in new[] { _leftHand, _rightHand })
                {
                    if (h == null || h.Busy || h.T == null) continue;
                    var bob = new Vector2(Mathf.Sin(t * 0.9f + h.Seed) * 0.12f, Mathf.Sin(t * 1.7f + h.Seed) * _cfg.HandBob);
                    h.T.position = Vector2.Lerp(h.T.position, Root + h.Rest + bob, 1f - Mathf.Exp(-Time.deltaTime * 6f));
                    h.T.rotation = Quaternion.Slerp(h.T.rotation, Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f + h.Seed) * 6f), Time.deltaTime * 5f);
                }
            }

            // The fingertips sit about a third of the hand below its middle.
            private Vector2 TipOffset => Vector2.down * (_cfg.HandHeight * 0.32f);

            private Vector2 HandPalm(Hand h) => (Vector2)h.T.position + TipOffset;

            // Fingertips on the point; squash flattens the hand (slams), angle turns it (claps).
            private void PoseHand(Hand h, Vector2 tips, float squash, float angle)
            {
                if (h == null || h.T == null) return;
                Quaternion rot = Quaternion.Euler(0f, 0f, angle);
                h.T.rotation = rot;
                h.T.position = tips - (Vector2)(rot * TipOffset);
                h.T.localScale = new Vector3(h.Scale * (2f - squash), h.Scale * squash, 1f);
            }

            // ---------------------------------------------------------------- clap

            private void BeginClap(int remaining)
            {
                if (_dead) return;
                Transform target = _owner.Target;
                if (target == null || _leftHand == null || _rightHand == null || _leftHand.Busy || _rightHand.Busy) { Recover(); return; }
                _leftHand.Busy = _rightHand.Busy = true;

                Rect floor = Floor;
                float gap = _cfg.ClapGap;
                var at = new Vector2(Mathf.Clamp(target.position.x, floor.xMin + 0.8f, floor.xMax - 0.8f),
                                     Mathf.Clamp(target.position.y, floor.yMin + 0.6f, floor.yMax - 0.6f));
                float tele = _enraged ? _cfg.EnragedClapTelegraph : _cfg.ClapTelegraph;
                GameObject band = ClapMarker(at, gap);
                AttackFx.Glint(_owner, _cfg.SlamEdgeColor, 2f);

                // Screen-left hand turns its fingers right, the screen-right one left.
                Hand l = _rightHand, r = _leftHand;
                Vector2 lTips = HandPalm(l), rTips = HandPalm(r);
                float la = l.T.eulerAngles.z, ra = r.T.eulerAngles.z;
                if (la > 180f) la -= 360f;
                if (ra > 180f) ra -= 360f;
                const float inner = 0.35f;
                l.T.DOKill(); r.T.DOKill();
                bool finished = false;

                DOTween.Sequence().SetLink(_owner.gameObject)
                    // Flank the player.
                    .Append(DOTween.To(() => lTips, v => { lTips = v; PoseHand(l, lTips, 1f, la); }, at + Vector2.left * gap, tele * 0.55f).SetEase(Ease.InOutCubic))
                    .Join(DOTween.To(() => rTips, v => { rTips = v; PoseHand(r, rTips, 1f, ra); }, at + Vector2.right * gap, tele * 0.55f).SetEase(Ease.InOutCubic))
                    .Join(DOTween.To(() => la, v => la = v, 90f, tele * 0.55f))
                    .Join(DOTween.To(() => ra, v => ra = v, -90f, tele * 0.55f))
                    // Wind-up: pull a little wider.
                    .Append(DOTween.To(() => lTips, v => { lTips = v; PoseHand(l, lTips, 0.92f, la); }, at + Vector2.left * (gap + 0.5f), tele * 0.45f).SetEase(Ease.OutQuad))
                    .Join(DOTween.To(() => rTips, v => { rTips = v; PoseHand(r, rTips, 0.92f, ra); }, at + Vector2.right * (gap + 0.5f), tele * 0.45f).SetEase(Ease.OutQuad))
                    // Shut.
                    .Append(DOTween.To(() => lTips, v => { lTips = v; PoseHand(l, lTips, 1.1f, la); }, at + Vector2.left * inner, 0.09f).SetEase(Ease.InQuad))
                    .Join(DOTween.To(() => rTips, v => { rTips = v; PoseHand(r, rTips, 1.1f, ra); }, at + Vector2.right * inner, 0.09f).SetEase(Ease.InQuad))
                    .AppendCallback(() => ClapImpact(at, gap, band))
                    .Append(DOTween.To(() => lTips, v => { lTips = v; PoseHand(l, lTips, 1f, la); }, at + Vector2.left * (inner + 0.4f), 0.18f).SetEase(Ease.OutBack))
                    .Join(DOTween.To(() => rTips, v => { rTips = v; PoseHand(r, rTips, 1f, ra); }, at + Vector2.right * (inner + 0.4f), 0.18f).SetEase(Ease.OutBack))
                    .AppendInterval(0.2f)
                    // Back to her sides, upright again.
                    .Append(DOTween.To(() => lTips, v => { lTips = v; PoseHand(l, lTips, 1f, la); }, Root + l.Rest + TipOffset, 0.5f).SetEase(Ease.InOutCubic))
                    .Join(DOTween.To(() => rTips, v => { rTips = v; PoseHand(r, rTips, 1f, ra); }, Root + r.Rest + TipOffset, 0.5f).SetEase(Ease.InOutCubic))
                    .Join(DOTween.To(() => la, v => la = v, 0f, 0.5f))
                    .Join(DOTween.To(() => ra, v => ra = v, 0f, 0.5f))
                    .OnComplete(() =>
                    {
                        finished = true;
                        l.Busy = r.Busy = false;
                        if (remaining > 1) BeginClap(remaining - 1);
                        else Recover();
                    })
                    .OnKill(() =>
                    {
                        if (finished) return;
                        l.Busy = r.Busy = false;
                        if (band != null) Untrack(band);
                    });
            }

            // The band the clap closes over: a wide strip at the player's height, arrows pointing in.
            private GameObject ClapMarker(Vector2 at, float gap)
            {
                var root = Track(new GameObject("Velour_ClapBand"));
                root.transform.position = at;
                var size = new Vector2(gap * 2f, _cfg.ClapHeight);
                SpriteRenderer fill = Quad(root.transform, "Fill", Vector2.zero, size, _cfg.SlamAreaColor);
                const float edge = 0.08f;
                Quad(root.transform, "Edge_T", new Vector2(0f, size.y * 0.5f), new Vector2(size.x, edge), _cfg.SlamEdgeColor);
                Quad(root.transform, "Edge_B", new Vector2(0f, -size.y * 0.5f), new Vector2(size.x, edge), _cfg.SlamEdgeColor);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * gap * 0.55f;
                    SpriteRenderer a = Quad(root.transform, "Arrow", new Vector2(x + side * 0.2f, 0.2f), new Vector2(0.6f, 0.1f), _cfg.SlamEdgeColor);
                    a.transform.localRotation = Quaternion.Euler(0f, 0f, side * 35f);
                    SpriteRenderer b = Quad(root.transform, "Arrow", new Vector2(x + side * 0.2f, -0.2f), new Vector2(0.6f, 0.1f), _cfg.SlamEdgeColor);
                    b.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 35f);
                }
                root.transform.localScale = new Vector3(1f, 0.3f, 1f);
                root.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(root);
                Color faded = new Color(_cfg.SlamAreaColor.r, _cfg.SlamAreaColor.g, _cfg.SlamAreaColor.b, _cfg.SlamAreaColor.a * 0.45f);
                DOTween.To(() => fill.color, c => fill.color = c, faded, 0.15f).SetLoops(-1, LoopType.Yoyo).SetLink(root);
                return root;
            }

            private void ClapImpact(Vector2 at, float gap, GameObject band)
            {
                if (band != null) Untrack(band);
                if (_dead) return;
                GameTime.HitStop(_cfg.SlamHitStop);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.SlamShake);
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, at, 2.4f, new Color(0.85f, 0.6f, 1f, 0.75f), _cfg.MarkerMaterial, 0.3f);
                Debris(at);
                Transform target = _owner.Target;
                if (target == null) return;
                Vector2 d = (Vector2)target.position - at;
                if (Mathf.Abs(d.x) <= gap && Mathf.Abs(d.y) <= _cfg.ClapHeight * 0.5f + 0.2f)
                    Hurt(target, _cfg.ClapDamage, Vector2.down, _cfg.ClapKnockback, at);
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
                // A hot glow under the splat so it reads as burning, not just sticky.
                FxKit.Halo(go.transform, FxKit.Alpha(_cfg.PuddleBurnColor, 0.55f), (sr.sprite != null ? sr.sprite.bounds.size.x : 1f) * 1.3f,
                    sr.sortingLayerID, sr.sortingOrder - 1, 0.25f);
                float w = sr.sprite != null ? _cfg.PuddleRadius * 2f / sr.sprite.bounds.size.x : 1f;
                var full = new Vector3(w, w * 0.6f, 1f);
                go.transform.localScale = new Vector3(w * 0.4f, w * 0.2f, 1f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
                go.transform.DOScale(full, 0.22f).SetEase(Ease.OutBack).SetLink(go);
                _puddles.Add(new Puddle { Sprite = sr, Ends = Time.time + _cfg.PuddleSeconds, Seed = Random.value * 10f });
            }

            private void TickPuddles()
            {
                if (_puddles.Count == 0) { _wasBurning = false; return; }
                Transform target = _owner.Target;
                bool burning = false;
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
                    // Flicker like embers.
                    float flick = 0.5f + 0.5f * Mathf.PerlinNoise(p.Seed, Time.time * 4f);
                    p.Sprite.color = Color.Lerp(new Color(1f, 0.9f, 0.8f, 0.9f), _cfg.PuddleBurnColor, flick * 0.6f);
                    if (Random.value < Time.deltaTime * 3f)
                        Ember((Vector2)p.Sprite.transform.position + Random.insideUnitCircle * _cfg.PuddleRadius * 0.8f, p.Sprite);

                    if (target == null || Vector2.Distance(target.position, p.Sprite.transform.position) > _cfg.PuddleRadius) continue;
                    if (_slowable != null) _slowable.Slow(_cfg.PuddleSlow, 0.15f);
                    burning = true;
                    // A short grace on stepping in, so grazing an edge does not bite at once.
                    if (!_wasBurning) { _wasBurning = true; _nextBurn = Time.time + 0.25f; }
                    if (_cfg.PuddleBurnDamage > 0f && Time.time >= _nextBurn
                        && target.TryGetComponent(out IDamageable damageable))
                    {
                        _nextBurn = Time.time + _cfg.PuddleBurnTick;
                        damageable.TakeDamage(new DamageInfo(_cfg.PuddleBurnDamage, Vector2.zero, 0f,
                            target.position, Faction.Enemy, _owner.gameObject));
                    }
                }
                _wasBurning = burning;
            }

            private void Ember(Vector2 at, SpriteRenderer puddle)
            {
                var go = new GameObject("Velour_Ember");
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cfg.MarkerSprite;
                sr.sharedMaterial = _cfg.MarkerMaterial;
                sr.color = _cfg.PuddleBurnColor;
                sr.sortingLayerID = puddle.sortingLayerID;
                sr.sortingOrder = puddle.sortingOrder + 1;
                float size = Random.Range(0.08f, 0.16f);
                go.transform.localScale = Vector3.one * (sr.sprite != null ? size / sr.sprite.bounds.size.x : size);
                float life = Random.Range(0.5f, 0.9f);
                go.transform.DOMove(at + new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1f)), life).SetEase(Ease.OutQuad).SetLink(go);
                Color c0 = sr.color;
                DOVirtual.Float(1f, 0f, life, a => { if (sr != null) sr.color = new Color(c0.r, c0.g, c0.b, a); })
                    .SetEase(Ease.InQuad).SetLink(go).OnComplete(() => Object.Destroy(go));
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
                foreach (Hand h in new[] { _leftHand, _rightHand })
                {
                    if (h == null || h.T == null) continue;
                    FadeAndDestroy(h.Sr, 0.4f);
                    h.T.DOScale(h.Scale * 0.4f, 0.4f).SetEase(Ease.InBack).SetLink(h.T.gameObject);
                }
                foreach (GameObject go in _spawned) if (go != null) Object.Destroy(go);
                _spawned.Clear();
                foreach (Puddle p in _puddles) FadeAndDestroy(p.Sprite, 0.5f);
                _puddles.Clear();
            }
        }
    }
}
