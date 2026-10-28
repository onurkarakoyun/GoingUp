using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Simon-style relay: the console flashes a sequence on its 4 buttons, then the player
    /// repeats it. A mistake replays a fresh sequence. Parts 0..3 = buttons.
    /// </summary>
    public sealed class MemorySequenceMiniGame : WorldMiniGameBase
    {
        [SerializeField] private Color[] buttonColors =
        {
            new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.6f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 1f, 0.4f)
        };
        [SerializeField, Range(0.1f, 1f)] private float dimFactor = 0.35f;
        [SerializeField] private int sequenceLength = 5;
        [SerializeField] private float flashOn = 0.3f;
        [SerializeField] private float flashGap = 0.1f;

        private readonly List<int> _sequence = new List<int>();
        private int _progress;
        private bool _playing;

        protected override bool IsBusy => _playing;

        protected override void OnActivated()
        {
            for (int i = 0; i < parts.Length; i++) SetDim(i);
            if (IsOpen) StartCoroutine(NewRound());
        }

        // Folded into a wall machine: the sequence is replayed every time it is opened.
        protected override void OnOpenChanged(bool open)
        {
            if (!IsActive || IsSolved) return;
            StopAllCoroutines();
            _playing = false;
            for (int i = 0; i < parts.Length; i++) SetDim(i);
            if (open) StartCoroutine(NewRound());
        }

        protected override void OnPartClicked(MiniGamePart part)
        {
            StartCoroutine(Flash(part.Index, 0.15f));

            if (part.Index != _sequence[_progress])
            {
                Mistake();
                StartCoroutine(NewRound());
                return;
            }

            _progress++;
            if (_progress >= _sequence.Count) Complete();
        }

        protected override void OnSolvedVisuals()
        {
            for (int i = 0; i < parts.Length; i++) SetLit(i);
        }

        private IEnumerator NewRound()
        {
            _playing = true;
            _progress = 0;
            _sequence.Clear();
            for (int i = 0; i < sequenceLength; i++) _sequence.Add(Random.Range(0, parts.Length));

            yield return new WaitForSeconds(0.5f);
            foreach (int index in _sequence)
            {
                yield return Flash(index, flashOn);
                yield return new WaitForSeconds(flashGap);
            }
            _playing = false;
        }

        private IEnumerator Flash(int index, float seconds)
        {
            SetLit(index);
            yield return new WaitForSeconds(seconds);
            if (!IsSolved) SetDim(index);
        }

        private void SetLit(int i)
        {
            if (parts[i] != null && parts[i].Visual != null) parts[i].Visual.color = buttonColors[i];
        }

        private void SetDim(int i)
        {
            if (parts[i] == null || parts[i].Visual == null) return;
            Color c = buttonColors[i] * dimFactor;
            c.a = 1f;
            parts[i].Visual.color = c;
        }
    }
}
