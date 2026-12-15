using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Feel;
using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Cup room: the shell game. Optional (doors stay open); winning opens the sealed door.
    /// Step on the floor tile: the floating hands appear, the bunny is covered and the cups are
    /// shuffled (more swaps, faster, each round). One hand sweeps under the row when they stop,
    /// then E on a cup to pick it. Right three times opens the seal; a wrong pick hurts and
    /// starts over from round one.
    /// </summary>
    public sealed class CupGamePuzzle : RoomPuzzle
    {
        private enum Phase { Idle, Busy, Choosing, Done }

        [Header("Table")]
        [SerializeField] private Transform[] cups = new Transform[3];
        [Tooltip("Floor points under the cups (left to right).")]
        [SerializeField] private Vector2[] slots = new Vector2[3];
        [Tooltip("From a slot to the centre of a cup sitting on it.")]
        [SerializeField] private Vector2 cupOffset = new Vector2(0f, 1f);
        [SerializeField] private float liftHeight = 1.6f;
        [SerializeField] private SpriteRenderer bunny;
        [SerializeField] private Transform startTile;

        [Header("Hands")]
        [SerializeField] private SpriteRenderer leftHand;
        [SerializeField] private SpriteRenderer rightHand;
        [Tooltip("The open hand that sweeps under the cups when the shuffle stops.")]
        [SerializeField] private SpriteRenderer presentHand;
        [SerializeField] private float handHover = 2.2f;

        [Header("Rounds")]
        [SerializeField] private int[] swaps = { 4, 7, 10 };
        [SerializeField] private float[] swapSeconds = { 0.5f, 0.36f, 0.26f };

        [Header("Doors")]
        [Tooltip("The room's ordinary doors: shut while a round is being played, dim while waiting.")]
        [SerializeField] private RoomDoor[] roomDoors = new RoomDoor[0];
        [SerializeField, Range(0f, 1f)] private float idleDoorGlow = 0.3f;

        [Header("Reward")]
        [Tooltip("The sealed door this game opens.")]
        [SerializeField] private RoomDoor sealedDoor;

        [Header("Audio")]
        [SerializeField] private SoundCue startSound;
        [SerializeField] private SoundCue swapSound;
        [SerializeField] private SoundCue rightSound;
        [SerializeField] private SoundCue wrongSound;
        [SerializeField] private SoundCue solvedSound;

        private Phase _phase = Phase.Idle;
        private int[] _cupInSlot;
        private int _bunnyCup;
        private int _round;
        private Vector3 _leftRest, _rightRest, _presentRest;
        private SpriteRenderer _pickRing, _pickGlow;
        private int _focused = -1;

        public bool Choosing => IsRunning && _phase == Phase.Choosing;

        private void Awake()
        {
            _cupInSlot = new int[cups.Length];
            for (int i = 0; i < cups.Length; i++)
            {
                _cupInSlot[i] = i;
                if (cups[i] != null && cups[i].TryGetComponent(out CupChoice choice)) choice.Init(this, i);
            }
            _leftRest = leftHand.transform.position;
            _rightRest = rightHand.transform.position;
            _presentRest = presentHand.transform.position;
            SetAlpha(leftHand, 0f);
            SetAlpha(rightHand, 0f);
            SetAlpha(presentHand, 0f);
            // Waiting: cups up on the table, the bunny sitting in the middle in plain view.
            for (int s = 0; s < cups.Length; s++) cups[_cupInSlot[s]].position = CupPos(s, lifted: true);
            _bunnyCup = _cupInSlot[1];
            ShowBunny(1);
            SetDoors(locked: false, glow: idleDoorGlow);
        }

        // ------------------------------------------------------------------ doors

        private void SetDoors(bool locked, float glow)
        {
            foreach (RoomDoor d in roomDoors)
            {
                if (d == null) continue;
                d.SetGlowScale(glow);
                if (locked && !d.IsLocked) d.Lock();
                else if (!locked && d.IsLocked) d.Unlock();
            }
        }

        // ------------------------------------------------------------------ pick highlight

        // While choosing: the cup E (or a hit) would lift glows on a gold ring and rises a little;
        // the others sit back a shade darker.
        private void Update()
        {
            int focus = -1;
            if (Choosing && InteractFocus.Current is CupChoice c)
                for (int i = 0; i < cups.Length; i++) if (cups[i] == c.transform) focus = i;
            if (focus != _focused)
            {
                if (_focused >= 0 && _focused < cups.Length) Tint(_focused, Choosing ? 0.72f : 1f);
                _focused = focus;
            }
            if (!Choosing)
            {
                if (_pickRing != null) _pickRing.enabled = _pickGlow.enabled = false;
                return;
            }

            EnsurePickFx();
            for (int i = 0; i < cups.Length; i++) Tint(i, i == focus ? 1.12f : 0.72f);
            if (focus < 0)
            {
                _pickRing.enabled = _pickGlow.enabled = false;
                return;
            }
            int slot = System.Array.IndexOf(_cupInSlot, focus);
            float bob = Mathf.Sin(Time.time * 6f);
            cups[focus].position = CupPos(slot, false) + Vector3.up * (0.18f + 0.06f * bob);
            Vector3 at = slots[slot];
            _pickRing.enabled = _pickGlow.enabled = true;
            _pickRing.transform.position = Vector3.Lerp(_pickRing.transform.position, at, 1f - Mathf.Exp(-Time.deltaTime * 20f));
            _pickGlow.transform.position = _pickRing.transform.position;
            float s = 3.1f * (1f + 0.08f * bob);
            _pickRing.transform.localScale = new Vector3(s, s * 0.45f, 1f);
        }

        private void Tint(int cup, float k)
        {
            if (cups[cup] == null || !cups[cup].TryGetComponent(out SpriteRenderer sr)) return;
            Color c = new Color(Mathf.Min(1f, k), Mathf.Min(1f, k), Mathf.Min(1f, k * (k > 1f ? 0.92f : 1f)), sr.color.a);
            sr.color = Color.Lerp(sr.color, c, 1f - Mathf.Exp(-Time.deltaTime * 14f));
        }

        // Brighter, more saturated than FxKit.Gold so the pick reads at a glance.
        private static Color PickColor(float a) => new Color(1f, 0.88f, 0.15f, a);

        private void EnsurePickFx()
        {
            if (_pickRing != null) return;
            SpriteRenderer any = cups[0].GetComponent<SpriteRenderer>();
            int layer = any != null ? any.sortingLayerID : 0, order = bunny != null ? bunny.sortingOrder - 1 : 5;
            _pickGlow = FxKit.Spawn("CupPick_Glow", FxKit.Glow, slots[0], PickColor(0.8f), layer, order);
            _pickGlow.transform.SetParent(transform, true);
            _pickGlow.transform.localScale = new Vector3(4.4f, 2.2f, 1f);
            _pickRing = FxKit.Spawn("CupPick_Ring", FxKit.Ring, slots[0], PickColor(1f), layer, order + 1);
            _pickRing.transform.SetParent(transform, true);
        }

        protected override string GuideId => "shell_game";

        protected override void OnBegin() { }

        protected override void OnAbort()
        {
            DOTween.Kill(this);
            SetDoors(locked: false, glow: 1f);
        }

        private Vector3 CupPos(int slot, bool lifted) =>
            (Vector3)(slots[slot] + cupOffset + (lifted ? Vector2.up * liftHeight : Vector2.zero));

        private void ShowBunny(int slot)
        {
            bunny.enabled = true;
            bunny.transform.position = slots[slot];
        }

        // ------------------------------------------------------------------ flow

        public void OnTileStepped()
        {
            if (!IsRunning || _phase != Phase.Idle) return;
            _phase = Phase.Busy;
            startSound.Play();
            SetDoors(locked: true, glow: idleDoorGlow);
            if (startTile != null) startTile.DOPunchScale(new Vector3(0.1f, -0.1f, 0f), 0.25f, 6, 0.6f).SetLink(gameObject);
            _round = 0;
            PlayRound();
        }

        private void PlayRound()
        {
            Sequence s = DOTween.Sequence().SetTarget(this).SetLink(gameObject);

            // Hands drift in and hover over the table.
            s.Append(FadeHand(leftHand, 1f, 0.4f));
            s.Join(FadeHand(rightHand, 1f, 0.4f));
            s.Join(leftHand.transform.DOMove(HandOver(0), 0.5f).SetEase(Ease.OutCubic));
            s.Join(rightHand.transform.DOMove(HandOver(cups.Length - 1), 0.5f).SetEase(Ease.OutCubic));

            // Bunny in the middle; every cup comes down over the table.
            s.AppendCallback(() =>
            {
                _bunnyCup = _cupInSlot[1];
                bunny.enabled = true;
            });
            s.Append(bunny.transform.DOMove(slots[1], 0.3f).SetEase(Ease.OutQuad));
            s.AppendInterval(0.15f);
            for (int slot = 0; slot < cups.Length; slot++)
                s.Join(cups[_cupInSlot[slot]].DOMove(CupPos(slot, false), 0.3f).SetEase(Ease.InQuad));
            s.AppendCallback(() => bunny.enabled = false);
            s.AppendInterval(0.3f);

            int count = swaps[Mathf.Min(_round, swaps.Length - 1)];
            float dur = swapSeconds[Mathf.Min(_round, swapSeconds.Length - 1)];
            int last = -1;
            for (int k = 0; k < count; k++)
            {
                // Plan the swap now (the order is fixed for the round), avoid repeating the same pair.
                int a = Random.Range(0, cups.Length), b;
                do b = Random.Range(0, cups.Length); while (b == a || a * 10 + b == last || b * 10 + a == last);
                last = a * 10 + b;
                AppendSwap(s, a, b, dur);
            }

            // The open hand sweeps under the row: "pick one".
            s.AppendCallback(() =>
            {
                presentHand.transform.position = new Vector3(slots[0].x - 2.5f, slots[0].y - 0.6f, 0f);
            });
            s.Append(FadeHand(presentHand, 1f, 0.2f));
            s.Join(presentHand.transform.DOMoveX(slots[cups.Length - 1].x + 1.5f, 0.9f).SetEase(Ease.InOutSine));
            s.Append(FadeHand(presentHand, 0f, 0.25f));
            s.AppendCallback(() =>
            {
                _phase = Phase.Choosing;
                InteractFocus.Refresh();
            });
        }

        // The cups in the two slots are looked up when the step plays (earlier swaps moved them).
        private void AppendSwap(Sequence s, int slotA, int slotB, float dur)
        {
            s.AppendCallback(() =>
            {
                swapSound.Play();
                int ca = _cupInSlot[slotA], cb = _cupInSlot[slotB];
                _cupInSlot[slotA] = cb;
                _cupInSlot[slotB] = ca;
                Vector3 pa = CupPos(slotA, false), pb = CupPos(slotB, false);
                Arc(cups[ca], pb, 0.45f, dur);
                Arc(cups[cb], pa, -0.45f, dur);
                leftHand.transform.DOMove(pb + Vector3.up * handHover, dur).SetEase(Ease.InOutSine).SetLink(gameObject);
                rightHand.transform.DOMove(pa + Vector3.up * handHover, dur).SetEase(Ease.InOutSine).SetLink(gameObject);
            });
            s.AppendInterval(dur + 0.04f);
        }

        // One cup passes in front (lower), the other behind (higher): reads as a swap, not a collision.
        private void Arc(Transform cup, Vector3 to, float bend, float dur)
        {
            Vector3 from = cup.position;
            Vector3 mid = (from + to) * 0.5f + Vector3.up * bend;
            cup.DOKill();
            cup.DOPath(new[] { mid, to }, dur, PathType.CatmullRom).SetEase(Ease.InOutSine).SetLink(gameObject);
        }

        private Vector3 HandOver(int slot) => CupPos(slot, false) + Vector3.up * handHover;

        public void Choose(int cup)
        {
            if (!Choosing) return;
            _phase = Phase.Busy;
            InteractFocus.Refresh();
            int slot = System.Array.IndexOf(_cupInSlot, cup);
            int bunnySlot = System.Array.IndexOf(_cupInSlot, _bunnyCup);
            bool right = cup == _bunnyCup;
            for (int i = 0; i < cups.Length; i++) if (cups[i].TryGetComponent(out SpriteRenderer csr)) csr.color = Color.white;
            SpriteRenderer cupSr = cups[cup].GetComponent<SpriteRenderer>();
            int fxLayer = cupSr != null ? cupSr.sortingLayerID : 0, fxOrder = cupSr != null ? cupSr.sortingOrder + 2 : 12;

            Sequence s = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
            s.AppendCallback(() => { if (right) ShowBunny(slot); });
            s.Append(cups[cup].DOMove(CupPos(slot, true), 0.3f).SetEase(Ease.OutBack));
            if (right)
            {
                s.AppendCallback(() =>
                {
                    rightSound.Play();
                    FxKit.Burst(slots[slot] + Vector2.up * 0.6f, FxKit.Gold, 0.9f, fxLayer, fxOrder, 9);
                });
                s.Append(bunny.transform.DOPunchPosition(Vector3.up * 0.4f, 0.4f, 2, 0.5f));
                s.AppendInterval(0.5f);
                _round++;
                if (_round >= swaps.Length)
                {
                    s.AppendCallback(Win);
                    return;
                }
                // Cups back up, the bunny back to the middle, next (harder) round.
                for (int i = 0; i < cups.Length; i++) s.Join(cups[_cupInSlot[i]].DOMove(CupPos(i, true), 0.3f));
                s.AppendCallback(PlayRound);
                return;
            }

            s.AppendCallback(() =>
            {
                wrongSound.Play();
                FxKit.Burst(cups[cup].position, FxKit.Danger, 0.7f, fxLayer, fxOrder, 5);
            });
            s.AppendInterval(0.25f);
            s.AppendCallback(() =>
            {
                ShowBunny(bunnySlot);
                FxKit.Burst(slots[bunnySlot] + Vector2.up * 0.6f, FxKit.Gold, 0.6f, fxLayer, fxOrder, 5);
            });
            s.Append(cups[_bunnyCup].DOMove(CupPos(bunnySlot, true), 0.3f).SetEase(Ease.OutBack));
            s.AppendCallback(() => HurtPlayer(cups[cup].position));
            s.AppendInterval(1f);
            s.Append(FadeHand(leftHand, 0f, 0.3f));
            s.Join(FadeHand(rightHand, 0f, 0.3f));
            s.Join(leftHand.transform.DOMove(_leftRest, 0.4f));
            s.Join(rightHand.transform.DOMove(_rightRest, 0.4f));
            for (int i = 0; i < cups.Length; i++) s.Join(cups[_cupInSlot[i]].DOMove(CupPos(i, true), 0.3f));
            s.AppendCallback(() =>
            {
                _phase = Phase.Idle;
                SetDoors(locked: false, glow: idleDoorGlow);
            });
        }

        private void Win()
        {
            _phase = Phase.Done;
            solvedSound.Play();
            Sequence s = DOTween.Sequence().SetLink(gameObject);
            s.Append(FadeHand(leftHand, 0f, 0.5f));
            s.Join(FadeHand(rightHand, 0f, 0.5f));
            s.Join(leftHand.transform.DOMove(_leftRest + Vector3.up * 2f, 0.6f).SetEase(Ease.InCubic));
            s.Join(rightHand.transform.DOMove(_rightRest + Vector3.up * 2f, 0.6f).SetEase(Ease.InCubic));
            if (sealedDoor != null) s.AppendCallback(sealedDoor.Unlock);
            s.AppendCallback(() => SetDoors(locked: false, glow: 1f));
            MarkSolved();
        }

        private static Tween FadeHand(SpriteRenderer sr, float alpha, float dur) =>
            DOTween.To(() => sr.color.a, a => SetAlpha(sr, a), alpha, dur).SetTarget(sr);

        private static void SetAlpha(SpriteRenderer sr, float a)
        {
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }
}
