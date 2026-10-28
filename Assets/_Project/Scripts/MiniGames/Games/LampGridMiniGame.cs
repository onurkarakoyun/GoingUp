using DG.Tweening;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Lamp board ("lights out", inverted): a 3x3 grid of bulbs. Clicking a bulb flips it and its
    /// up/down/left/right neighbours. Light every bulb. The board is scrambled from the solved
    /// state, so it is always solvable. Parts 0..8 = bulbs, row by row from the top-left.
    /// </summary>
    public sealed class LampGridMiniGame : WorldMiniGameBase
    {
        [SerializeField, Min(2)] private int size = 3;
        [SerializeField] private Sprite litSprite;
        [SerializeField] private Sprite unlitSprite;
        [Tooltip("Optional glow behind each bulb (same order as the parts).")]
        [SerializeField] private SpriteRenderer[] glows = new SpriteRenderer[0];
        [SerializeField, Min(1)] private int scrambleMin = 2;
        [SerializeField, Min(1)] private int scrambleMax = 2;

        private bool[] _lit;

        protected override void OnActivated()
        {
            int n = size * size;
            _lit = new bool[n];
            for (int i = 0; i < n; i++) _lit[i] = true;
            // Scramble with distinct random presses (pressing twice would cancel out).
            int presses = Random.Range(scrambleMin, scrambleMax + 1);
            var used = new System.Collections.Generic.HashSet<int>();
            while (used.Count < Mathf.Min(presses, n))
            {
                int k = Random.Range(0, n);
                if (used.Add(k)) Flip(k);
            }
            if (AllLit()) Flip(n / 2);
            Refresh(animate: false);
        }

        protected override void OnPartClicked(MiniGamePart part)
        {
            Flip(part.Index);
            Refresh(animate: true);
            if (AllLit()) Complete();
        }

        protected override void OnSolvedVisuals() => Refresh(animate: true);

        private void Flip(int index)
        {
            int x = index % size, y = index / size;
            Toggle(x, y);
            Toggle(x - 1, y);
            Toggle(x + 1, y);
            Toggle(x, y - 1);
            Toggle(x, y + 1);
        }

        private void Toggle(int x, int y)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            int i = y * size + x;
            _lit[i] = !_lit[i];
        }

        private bool AllLit()
        {
            foreach (bool b in _lit) if (!b) return false;
            return true;
        }

        private void Refresh(bool animate)
        {
            for (int i = 0; i < parts.Length && i < _lit.Length; i++)
            {
                MiniGamePart p = parts[i];
                if (p == null || p.Visual == null) continue;
                bool on = _lit[i];
                Sprite target = on ? litSprite : unlitSprite;
                if (target != null) p.Visual.sprite = target;
                else p.Visual.color = on ? new Color(1f, 0.85f, 0.4f) : new Color(0.25f, 0.23f, 0.22f);
                if (i < glows.Length && glows[i] != null)
                {
                    SpriteRenderer g = glows[i];
                    g.DOKill();
                    Color c = new Color(1f, 0.72f, 0.3f, on ? 0.28f : 0f);
                    if (animate) DOTween.To(() => g.color, v => g.color = v, c, 0.15f).SetTarget(g).SetLink(g.gameObject);
                    else g.color = c;
                }
            }
        }
    }
}
