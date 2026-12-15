using DG.Tweening;
using Elevator.Combat;
using Elevator.Input;
using Elevator.Core.Utils;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Screwball: a jack-in-the-box that never moves. When the target comes within reach it winds
    /// a spring glove back, shoots it out, and on a hit holds the target in place and reels it in.
    /// It does not let go on its own: the player mashes Interact (E) to tear free.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Grabber", fileName = "Behaviour_Grabber")]
    public sealed class GrabberBehaviourSO : EnemyBehaviourSO
    {
        [Header("Gloves")]
        public Sprite GloveSprite;
        [Min(0.05f)] public float GloveHeight = 0.55f;
        [Tooltip("Rest positions in world units from the box centre (left, right).")]
        public Vector2 LeftRest = new Vector2(-0.75f, 0.15f);
        public Vector2 RightRest = new Vector2(0.75f, -0.1f);
        public Material SpringMaterial;
        public Color SpringColor = new Color(0.55f, 0.55f, 0.55f);
        [Min(0.005f)] public float SpringWidth = 0.05f;

        [Header("Grab")]
        [Min(0f)] public float ReachRange = 3.2f;
        [Min(0f)] public float TelegraphSeconds = 0.45f;
        [Min(0.02f)] public float ExtendSeconds = 0.14f;
        [Min(0f)] public float GrabRadius = 0.65f;
        [Min(0f)] public float HoldSeconds = 1.3f;
        [Tooltip("The held target is reeled in to this distance from the box.")]
        [Min(0f)] public float HoldDistance = 1f;
        [Min(0f)] public float ReelSpeed = 4f;
        [Min(0f)] public float GrabDamage = 8f;
        [Min(0f)] public float RetractSeconds = 0.25f;
        [Min(0f)] public float CooldownSeconds = 1.6f;
        public Color TelegraphColor = new Color(1f, 0.45f, 0.3f);

        [Header("Escape")]
        [Tooltip("Interact presses; each one counts as a tug on the glove.")]
        public InputReaderSO Input;
        [Min(1)] public int MashPresses = 6;
        [Tooltip("Tugs lost per second when the player stops mashing.")]
        [Min(0f)] public float MashDecay = 1.5f;
        [Min(0f)] public float SqueezeDamage = 3f;
        [Min(0.1f)] public float SqueezeInterval = 1f;
        [Tooltip("Without an input reader the hold ends after HoldSeconds as before.")]
        public Color PromptColor = new Color(1f, 0.92f, 0.6f);

        [Header("Counterplay")]
        [Tooltip("A held target moving faster than this (a dash) breaks free.")]
        [Min(0f)] public float BreakFreeSpeed = 8f;
        [Tooltip("Damage taken while a glove is out: punish the whiff.")]
        [Min(1f)] public float ExposedDamageMultiplier = 1.5f;

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Idle, Telegraph, Extend, Hold, Retract, Cooldown }

        private sealed class Glove
        {
            public Transform Hand;
            public LineRenderer Spring;
            public Vector2 Rest;
        }

        private sealed class Runtime : IEnemyBehaviour
        {
            private const int SpringPoints = 18;

            private readonly GrabberBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly Glove[] _gloves = new Glove[2];
            private Phase _phase = Phase.Idle;
            private float _phaseEnds;
            private Glove _active;
            private Transform _held;
            private Rigidbody2D _heldBody;
            private Tween _move;
            private IStunnable _heldStun;
            private readonly DamageScale _exposed = new DamageScale();
            private float _tugs;
            private float _nextSqueeze;
            private RectTransform _prompt;
            private Image _ringFill;
            private float _ringShown;
            private bool _subscribed;

            public Runtime(GrabberBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                owner.Health.AddModifier(_exposed);
                if (cfg.GloveSprite == null) return;
                _gloves[0] = CreateGlove("Glove_L", cfg.LeftRest, true);
                _gloves[1] = CreateGlove("Glove_R", cfg.RightRest, false);
                if (cfg.Input != null)
                {
                    cfg.Input.InteractPressed += OnMash;
                    _subscribed = true;
                }
            }

            private bool Mashable => _cfg.Input != null;

            private void OnMash()
            {
                if (_owner == null) { Unsubscribe(); return; }
                if (_phase != Phase.Hold) return;
                _tugs += 1f;
                if (_prompt != null)
                {
                    _prompt.DOKill(true);
                    _prompt.DOPunchScale(_prompt.localScale * 0.25f, 0.15f, 6, 0.5f).SetLink(_prompt.gameObject);
                }
                if (_active != null) _active.Hand.DOShakePosition(0.12f, 0.12f, 20).SetLink(_active.Hand.gameObject);
                if (_tugs >= _cfg.MashPresses) BreakFree();
            }

            private void Unsubscribe()
            {
                Elevator.Core.Interaction.InteractFocus.Release(this);
                if (!_subscribed) return;
                _subscribed = false;
                _cfg.Input.InteractPressed -= OnMash;
            }

            // Over the held player: a ring that fills with every tug around a bobbing "E".
            private void ShowPrompt(bool on)
            {
                if (!on)
                {
                    if (_prompt != null) Object.Destroy(_prompt.gameObject);
                    _prompt = null;
                    _ringFill = null;
                    return;
                }
                if (_prompt != null || _held == null) return;
                var go = new GameObject("BreakFreePrompt", typeof(RectTransform));
                go.transform.SetParent(_owner.transform, false); // goes away with the box
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 500;
                if (_owner.Body != null) canvas.sortingLayerID = _owner.Body.sortingLayerID;
                _prompt = (RectTransform)go.transform;
                _prompt.sizeDelta = new Vector2(100f, 100f);
                _prompt.localScale = Vector3.one * (0.0095f / Mathf.Max(0.01f, _owner.transform.lossyScale.x));

                Image Ring(string name, Color color, bool filled)
                {
                    var r = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
                    r.transform.SetParent(go.transform, false);
                    r.rectTransform.anchorMin = Vector2.zero;
                    r.rectTransform.anchorMax = Vector2.one;
                    r.rectTransform.offsetMin = r.rectTransform.offsetMax = Vector2.zero;
                    r.sprite = FxSprites.Ring;
                    r.color = color;
                    r.raycastTarget = false;
                    if (filled)
                    {
                        r.type = Image.Type.Filled;
                        r.fillMethod = Image.FillMethod.Radial360;
                        r.fillOrigin = (int)Image.Origin360.Top;
                        r.fillClockwise = true;
                        r.fillAmount = 0f;
                    }
                    return r;
                }
                Image back = Ring("Track", new Color(0.12f, 0.05f, 0.08f, 0.75f), false);
                back.rectTransform.offsetMin = new Vector2(-4f, -4f);
                back.rectTransform.offsetMax = new Vector2(4f, 4f);
                _ringFill = Ring("Fill", _cfg.PromptColor, true);
                _ringShown = 0f;

                var label = new GameObject("Key", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.transform.SetParent(go.transform, false);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.text = "E";
                label.fontSize = 52f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = _cfg.PromptColor;
                label.outlineWidth = 0.25f;
                label.outlineColor = new Color32(40, 10, 10, 255);
                label.raycastTarget = false;

                _prompt.localScale *= 0.2f;
                _prompt.DOScale(_prompt.localScale * 5f, 0.18f).SetEase(Ease.OutBack).SetLink(go);
            }

            private void UpdatePrompt()
            {
                if (_prompt == null || _held == null) return;
                _prompt.position = (Vector2)_held.position + new Vector2(0f, 2.7f + Mathf.Sin(Time.time * 6f) * 0.04f);
                float k = Mathf.Clamp01(_tugs / _cfg.MashPresses);
                _ringShown = Mathf.MoveTowards(_ringShown, k, Time.deltaTime * 5f);
                if (_ringFill != null) _ringFill.fillAmount = _ringShown;
            }

            private Vector2 Self => _owner.Motor.Position;

            private Glove CreateGlove(string name, Vector2 rest, bool flip)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_owner.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cfg.GloveSprite;
                sr.flipX = flip;
                if (_owner.Body != null)
                {
                    sr.sortingLayerID = _owner.Body.sortingLayerID;
                    sr.sortingOrder = _owner.Body.sortingOrder + 1;
                }
                float world = _cfg.GloveHeight / Mathf.Max(0.01f, _cfg.GloveSprite.bounds.size.y);
                go.transform.localScale = Vector3.one * world / Mathf.Max(0.01f, _owner.transform.lossyScale.y);
                go.transform.position = Self + rest;

                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = SpringPoints;
                line.widthMultiplier = _cfg.SpringWidth;
                line.sharedMaterial = _cfg.SpringMaterial;
                line.startColor = line.endColor = _cfg.SpringColor;
                line.sortingLayerID = sr.sortingLayerID;
                line.sortingOrder = sr.sortingOrder - 1;
                return new Glove { Hand = go.transform, Spring = line, Rest = rest };
            }

            public void Tick(float dt)
            {
                _owner.Motor.Stop();
                _exposed.Scale = _phase == Phase.Extend || _phase == Phase.Hold || _phase == Phase.Retract ? _cfg.ExposedDamageMultiplier : 1f;
                if (_gloves[0] == null) return;
                Transform target = _owner.Target;

                switch (_phase)
                {
                    case Phase.Idle:
                        Bob();
                        if (target == null) break;
                        Vector2 to = (Vector2)target.position - Self;
                        if (to.magnitude <= _cfg.ReachRange && _owner.Motor.HasLineOfSight(target.position))
                        {
                            BeginTelegraph(to.x < 0f ? _gloves[0] : _gloves[1]);
                        }
                        break;

                    case Phase.Telegraph:
                        if (Time.time >= _phaseEnds) BeginExtend(target);
                        break;

                    case Phase.Hold:
                        if (_held == null || (!Mashable && Time.time >= _phaseEnds)) { BeginRetract(); break; }
                        if (Mashable)
                        {
                            _tugs = Mathf.Max(0f, _tugs - _cfg.MashDecay * dt);
                            if (Time.time >= _nextSqueeze && _cfg.SqueezeDamage > 0f && _held.TryGetComponent(out IDamageable squeezed))
                            {
                                _nextSqueeze = Time.time + _cfg.SqueezeInterval;
                                Vector2 sd = ((Vector2)_held.position - Self).normalized;
                                squeezed.TakeDamage(new DamageInfo(_cfg.SqueezeDamage, sd, 0f, _held.position, Faction.Enemy, _owner.gameObject));
                            }
                            UpdatePrompt();
                        }
                        // Dashing tears free of the glove.
                        if (!Mashable && _heldBody != null && _heldBody.linearVelocity.magnitude > _cfg.BreakFreeSpeed) { BreakFree(); break; }
                        if (_heldBody != null) _heldBody.linearVelocity = Vector2.zero; // only E gets you out
                        _heldStun?.Stun(0.12f); // re-applied each frame so letting go frees it at once
                        Reel(dt);
                        break;

                    case Phase.Cooldown:
                        Bob();
                        if (Time.time >= _phaseEnds) _phase = Phase.Idle;
                        break;
                }
                foreach (Glove g in _gloves) DrawSpring(g);
            }

            private void Bob()
            {
                float t = Time.time * 3f;
                for (int i = 0; i < 2; i++)
                {
                    Glove g = _gloves[i];
                    g.Hand.position = Self + g.Rest + new Vector2(0f, Mathf.Sin(t + i * 1.7f) * 0.05f);
                }
            }

            private void BeginTelegraph(Glove glove)
            {
                _phase = Phase.Telegraph;
                _phaseEnds = Time.time + _cfg.TelegraphSeconds;
                _active = glove;
                // Pull the glove back (wind-up) and flash the box.
                Vector2 back = Self + glove.Rest * 0.7f;
                Kill();
                _move = glove.Hand.DOMove(back, _cfg.TelegraphSeconds).SetEase(Ease.OutQuad).SetLink(glove.Hand.gameObject);
                glove.Hand.DOShakeRotation(_cfg.TelegraphSeconds, new Vector3(0f, 0f, 18f), 20).SetLink(glove.Hand.gameObject);
                AttackFx.Glint(_owner, _cfg.TelegraphColor, 0.9f);
                SpriteRenderer body = _owner.Body;
                if (body != null)
                {
                    Color baseColor = _owner.Definition.Tint;
                    DOTween.To(() => body.color, c => body.color = c, _cfg.TelegraphColor, _cfg.TelegraphSeconds * 0.5f)
                        .SetLoops(2, LoopType.Yoyo).SetTarget(body).SetLink(_owner.gameObject)
                        .OnKill(() => { if (body != null) body.color = baseColor; });
                }
            }

            private void BeginExtend(Transform target)
            {
                if (target == null) { BeginRetract(); return; }
                _phase = Phase.Extend;
                Vector2 aim = target.position;
                Vector2 from = Self;
                // Never reach further than the range, even if the target ran.
                Vector2 dir = aim - from;
                if (dir.magnitude > _cfg.ReachRange) aim = from + dir.normalized * _cfg.ReachRange;
                Kill();
                _move = _active.Hand.DOMove(aim, _cfg.ExtendSeconds).SetEase(Ease.OutQuad).SetLink(_active.Hand.gameObject)
                    .OnComplete(() => TryGrab(target));
            }

            private void TryGrab(Transform target)
            {
                if (_phase != Phase.Extend) return;
                if (target == null || Vector2.Distance(target.position, _active.Hand.position) > _cfg.GrabRadius
                    || !target.TryGetComponent(out IStunnable stunnable))
                {
                    BeginRetract();
                    return;
                }

                stunnable.Stun(0.12f);
                _heldStun = stunnable;
                if (target.TryGetComponent(out IDamageable damageable) && _cfg.GrabDamage > 0f)
                {
                    Vector2 dir = ((Vector2)target.position - Self).normalized;
                    damageable.TakeDamage(new DamageInfo(_cfg.GrabDamage, dir, 0f, target.position, Faction.Enemy, _owner.gameObject));
                }
                _held = target;
                _heldBody = target.GetComponent<Rigidbody2D>();
                _phase = Phase.Hold;
                if (Mashable) Elevator.Core.Interaction.InteractFocus.Hold(this); // E tugs, never casts
                _phaseEnds = Time.time + _cfg.HoldSeconds;
                if (Mashable) stunnable.Stun(0.3f); // stun at once: the attack press that triggered nothing else
                _tugs = 0f;
                _nextSqueeze = Time.time + _cfg.SqueezeInterval;
                if (Mashable) ShowPrompt(true);
                _active.Hand.DOPunchScale(Vector3.one * 0.25f, 0.2f, 6, 0.5f).SetLink(_active.Hand.gameObject);
                AttackFx.Slam(_owner, _active.Hand.position, _cfg.TelegraphColor, 0.6f);
            }

            // Drag the held target toward the box; the glove stays clamped on it.
            private void Reel(float dt)
            {
                Vector2 pos = _held.position;
                Vector2 to = pos - Self;
                if (to.magnitude > _cfg.HoldDistance)
                {
                    Vector2 next = Vector2.MoveTowards(pos, Self + to.normalized * _cfg.HoldDistance, _cfg.ReelSpeed * dt);
                    if (_heldBody != null) _heldBody.MovePosition(next);
                    else _held.position = next;
                    pos = next;
                }
                _active.Hand.position = pos;
            }

            private void BreakFree()
            {
                if (_active != null) _active.Hand.DOShakeRotation(0.25f, new Vector3(0f, 0f, 40f), 25).SetLink(_active.Hand.gameObject);
                BeginRetract();
            }

            private void BeginRetract()
            {
                ShowPrompt(false);
                if (_owner == null) Unsubscribe();
                _held = null;
                _heldStun = null;
                _heldBody = null;
                _phase = Phase.Retract;
                Elevator.Core.Interaction.InteractFocus.Release(this);
                if (_active == null) { _phase = Phase.Cooldown; _phaseEnds = Time.time + _cfg.CooldownSeconds; return; }
                Kill();
                _move = _active.Hand.DOMove(Self + _active.Rest, _cfg.RetractSeconds).SetEase(Ease.InOutQuad)
                    .SetLink(_active.Hand.gameObject)
                    .OnComplete(() =>
                    {
                        _phase = Phase.Cooldown;
                        _phaseEnds = Time.time + _cfg.CooldownSeconds;
                    });
            }

            private void Kill()
            {
                _move?.Kill();
                _move = null;
            }

            // Zig-zag coil between the box edge and the glove.
            private void DrawSpring(Glove g)
            {
                Vector2 a = Self + g.Rest * 0.45f;
                Vector2 b = g.Hand.position;
                Vector2 d = b - a;
                Vector2 n = new Vector2(-d.y, d.x).normalized;
                float amp = 0.07f;
                for (int i = 0; i < SpringPoints; i++)
                {
                    float t = i / (float)(SpringPoints - 1);
                    float side = (i == 0 || i == SpringPoints - 1) ? 0f : (i % 2 == 0 ? amp : -amp);
                    g.Spring.SetPosition(i, a + d * t + n * side);
                }
            }

            public void OnStunned()
            {
                if (_phase == Phase.Hold || _phase == Phase.Extend || _phase == Phase.Telegraph) BeginRetract();
            }

            public void OnCollision(Collision2D collision) { }
        }
    }
}
