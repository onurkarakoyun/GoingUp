using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// The machine on the room's back wall that holds the room's puzzle. Walk up and press
    /// Interact (E): the puzzle unfolds as a big close-up panel over the room and is played with
    /// the mouse while the room keeps running. E again, walking away or solving it folds it back.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ConsoleMachine : MonoBehaviour, IInteractable
    {
        [SerializeField] private ConsoleSlot slot;
        [SerializeField] private SpriteRenderer iconPlate;
        [SerializeField] private SpriteRenderer lamp;
        [SerializeField] private SpriteRenderer dim;
        [SerializeField] private string[] iconIds = new string[0];
        [SerializeField] private Sprite[] icons = new Sprite[0];

        [Header("Close-up")]
        [SerializeField, Min(0.1f)] private float openScale = 1.25f;
        [SerializeField, Min(0.5f)] private float closeDistance = 3.2f;
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.45f;
        [SerializeField] private SoundCue openSound;
        [SerializeField] private SoundCue closeSound;

        private WorldMiniGameBase _game;
        private Transform _player;
        private bool _open;
        private Tween _lampPulse;
        private int _lampState = -1;

        private void Start()
        {
            _game = slot != null ? slot.Chosen : null;
            if (_game == null) return;
            _game.transform.localScale = Vector3.zero;
            _game.SetOpen(false);
            _game.Solved += OnSolved;
            for (int i = 0; i < iconIds.Length && i < icons.Length; i++)
                if (iconIds[i] == _game.Id && iconPlate != null) iconPlate.sprite = icons[i];
            if (dim != null) dim.color = new Color(0f, 0f, 0f, 0f);
        }

        private void OnDestroy()
        {
            if (_game != null) _game.Solved -= OnSolved;
            PuzzleGuide.Hide(this);
        }

        // Rules card on the HUD while the close-up is open (same card as the room puzzles).
        private void ShowGuide()
        {
            if (_game == null) return;
            string id = _game.Id;
            string body = PuzzleGuide.Format(Loc.Get($"minigame.{id}.steps", ""),
                Loc.Get("ui.puzzle_guide.reward", "Reward"), Loc.Get($"minigame.{id}.reward", ""));
            PuzzleGuide.Show(this, Loc.Get($"minigame.{id}.name", id).ToUpperInvariant(), body);
        }

        // ------------------------------------------------------------------ focus

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsPlayer(other)) InteractFocus.Enter(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayer(other)) InteractFocus.Exit(this);
        }

        private void OnDisable()
        {
            InteractFocus.Exit(this);
            InteractFocus.Release(this);
        }

        private bool IsPlayer(Collider2D other)
        {
            if (other.isTrigger) return false;
            Rigidbody2D body = other.attachedRigidbody;
            bool p = body != null ? body.CompareTag("Player") : other.CompareTag("Player");
            if (p) _player = body != null ? body.transform : other.transform;
            return p;
        }

        // ------------------------------------------------------------------ IInteractable

        public bool CanInteract => _game != null && _game.IsActive && !_game.IsSolved;

        public float FocusDistance => _player != null ? Vector2.Distance(_player.position, transform.position) : 99f;

        public string PromptTitle => _game != null ? Loc.Get($"minigame.{_game.Id}.name", _game.Id) : "";

        public string PromptBody => _open ? "" : Loc.Get("ui.console.body", "The doors open once it is fixed.");

        public string PromptAction => _open ? Loc.Get("ui.console.close", "Step back") : Loc.Get("ui.console.open", "Fix it");

        public Vector3 PromptAnchor => transform.position + Vector3.up * 2.4f;

        public void Interact()
        {
            if (_open) Close();
            else Open();
        }

        // ------------------------------------------------------------------ open / close

        private void Open()
        {
            if (_open || !CanInteract) return;
            _open = true;
            InteractFocus.Hold(this); // E belongs to the console while it is open
            openSound.Play();
            _game.SetOpen(true);
            ShowGuide();
            Transform t = _game.transform;
            t.DOKill();
            t.localScale = Vector3.one * 0.15f;
            t.DOScale(openScale, 0.28f).SetEase(Ease.OutBack).SetLink(gameObject);
            FadeDim(dimAlpha);
        }

        private void Close()
        {
            if (!_open) return;
            _open = false;
            InteractFocus.Release(this);
            closeSound.Play();
            _game.SetOpen(false);
            PuzzleGuide.Hide(this);
            Transform t = _game.transform;
            t.DOKill();
            t.DOScale(0f, 0.18f).SetEase(Ease.InBack).SetLink(gameObject);
            FadeDim(0f);
        }

        private void OnSolved(IWorldMiniGame _)
        {
            InteractFocus.Exit(this);
            // Let the solve punch play, then fold it away.
            DOVirtual.DelayedCall(0.8f, Close).SetLink(gameObject);
        }

        private void FadeDim(float alpha)
        {
            if (dim == null) return;
            dim.DOKill();
            DOTween.To(() => dim.color.a, a => dim.color = new Color(0f, 0f, 0f, a), alpha, 0.2f).SetTarget(dim).SetLink(gameObject);
        }

        private void Update()
        {
            if (_game == null) return;
            if (_open && _player != null && Vector2.Distance(_player.position, transform.position) > closeDistance) Close();
            UpdateLamp();
        }

        // Lamp: grey until the room starts, pulsing red while it needs fixing, green once fixed.
        private void UpdateLamp()
        {
            if (lamp == null) return;
            int state = _game.IsSolved ? 2 : _game.IsActive ? 1 : 0;
            if (state == _lampState) return;
            _lampState = state;
            _lampPulse?.Kill();
            Color c = state == 2 ? new Color(0.35f, 1f, 0.45f) : state == 1 ? new Color(1f, 0.25f, 0.2f) : new Color(0.35f, 0.33f, 0.32f);
            lamp.color = c;
            if (state != 1) return;
            Color low = c * 0.45f;
            low.a = 1f;
            _lampPulse = DOTween.To(() => lamp.color, x => lamp.color = x, low, 0.5f).SetLoops(-1, LoopType.Yoyo).SetTarget(lamp).SetLink(gameObject);
        }
    }
}
