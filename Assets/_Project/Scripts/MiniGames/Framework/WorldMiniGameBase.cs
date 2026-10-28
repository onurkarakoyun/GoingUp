using System;
using DG.Tweening;
using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Shared console behaviour: locked / active / solved states, status light,
    /// mistake shake, solve punch. Subclasses implement only the puzzle rules.
    /// </summary>
    public abstract class WorldMiniGameBase : MonoBehaviour, IWorldMiniGame
    {
        [SerializeField] private string id = "minigame";

        [Header("Console Visuals")]
        [SerializeField] private Transform consoleRoot;
        [SerializeField] private SpriteRenderer statusLight;
        [SerializeField] private Color lockedColor = new Color(0.35f, 0.35f, 0.35f);
        [SerializeField] private Color activeColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField] private Color solvedColor = new Color(0.3f, 1f, 0.4f);

        [Header("Audio")]
        [SerializeField] private SoundCue clickSound;
        [SerializeField] private SoundCue mistakeSound;
        [SerializeField] private SoundCue completeSound;

        [Header("Parts")]
        [SerializeField] protected MiniGamePart[] parts = new MiniGamePart[0];

        private Tween _lightPulse;

        public string Id => id;
        public bool IsActive { get; private set; }
        public bool IsSolved { get; private set; }
        public event Action<IWorldMiniGame> Solved;
        /// <summary>False while a wall machine keeps the puzzle folded away (see ConsoleMachine).</summary>
        public bool IsOpen { get; private set; } = true;

        protected Transform ConsoleRoot => consoleRoot != null ? consoleRoot : transform;
        protected bool CanInteract => IsActive && IsOpen && !IsSolved && !IsBusy;

        /// <summary>Shown / folded away by a wall machine. Puzzles that play something to watch restart it on open.</summary>
        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            OnOpenChanged(open);
        }

        protected virtual void OnOpenChanged(bool open) { }

        /// <summary>True while the console plays a sequence and ignores input.</summary>
        protected virtual bool IsBusy => false;

        protected virtual void Awake()
        {
            foreach (MiniGamePart part in parts)
            {
                if (part != null) part.Bind(() => CanInteract, HandlePartClicked);
            }
            SetLight(lockedColor, pulse: false);
        }

        public void Activate()
        {
            if (IsActive || IsSolved) return;
            IsActive = true;
            SetLight(activeColor, pulse: true);
            OnActivated();
        }

        /// <summary>Debug / test hook: completes the puzzle immediately.</summary>
        [ContextMenu("Force Solve")]
        public void ForceSolve()
        {
            if (!IsActive) Activate();
            Complete();
        }

        private void HandlePartClicked(MiniGamePart part)
        {
            clickSound.Play();
            OnPartClicked(part);
        }

        protected abstract void OnActivated();
        protected abstract void OnPartClicked(MiniGamePart part);

        protected void Complete()
        {
            if (IsSolved) return;
            IsSolved = true;
            IsActive = false;
            SetLight(solvedColor, pulse: false);
            completeSound.Play();

            ConsoleRoot.DOKill(complete: true);
            ConsoleRoot.DOPunchScale(new Vector3(0.25f, 0.25f, 0f), 0.45f, 8, 0.6f).SetLink(gameObject);
            OnSolvedVisuals();
            Solved?.Invoke(this);
        }

        protected virtual void OnSolvedVisuals() { }

        /// <summary>Wrong input: rattle the console.</summary>
        protected void Mistake()
        {
            mistakeSound.Play();
            ConsoleRoot.DOKill(complete: true);
            ConsoleRoot.DOShakePosition(0.3f, new Vector3(0.12f, 0.04f, 0f), 30, 90f, false, true).SetLink(gameObject);
            if (statusLight != null)
            {
                statusLight.DOKill();
                Color c = statusLight.color;
                statusLight.color = Color.white;
                DOTween.To(() => statusLight.color, x => statusLight.color = x, c, 0.25f).SetTarget(statusLight).SetLink(gameObject);
            }
        }

        private void SetLight(Color color, bool pulse)
        {
            if (statusLight == null) return;
            _lightPulse?.Kill();
            statusLight.DOKill(); // a mistake flash must not paint over the new state
            statusLight.color = color;
            if (!pulse) return;
            Color dim = color * 0.45f;
            dim.a = 1f;
            _lightPulse = DOTween.To(() => statusLight.color, x => statusLight.color = x, dim, 0.5f)
                .SetLoops(-1, LoopType.Yoyo).SetTarget(statusLight).SetLink(gameObject);
        }

        protected static void Tint(SpriteRenderer sr, Color color, float duration = 0.1f)
        {
            if (sr == null) return;
            sr.DOKill();
            DOTween.To(() => sr.color, c => sr.color = c, color, duration).SetTarget(sr).SetLink(sr.gameObject);
        }
    }
}
