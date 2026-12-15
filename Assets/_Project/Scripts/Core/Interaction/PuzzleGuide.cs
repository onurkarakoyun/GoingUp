using System;

namespace Elevator.Core.Interaction
{
    /// <summary>
    /// The rules card for the mini-game room the player is standing in. Puzzles publish their
    /// texts here; the HUD panel listens. One owner at a time: a puzzle only hides its own card.
    /// </summary>
    public static class PuzzleGuide
    {
        private static object _owner;

        public static bool Visible => _owner != null;
        public static string Title { get; private set; } = "";
        public static string Body { get; private set; } = "";

        public static event Action Changed;

        public static void Show(object owner, string title, string body)
        {
            if (owner == null) return;
            if (_owner == owner && Title == title && Body == body) return;
            _owner = owner;
            Title = title ?? "";
            Body = body ?? "";
            Changed?.Invoke();
        }

        /// <summary>
        /// Rules text as a bullet list: one bullet per line of <paramref name="steps"/> (old
        /// "1." numbering is dropped), wrapped lines hang under the text, then the reward line.
        /// </summary>
        public static string Format(string steps, string rewardLabel, string reward)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string raw in (steps ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                line = System.Text.RegularExpressions.Regex.Replace(line, @"^\d+\.\s*", "");
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(Bullet(line));
            }
            if (!string.IsNullOrEmpty(reward))
            {
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("<color=#8CB3FF>").Append(rewardLabel).Append(":</color> ").Append(reward);
            }
            return sb.ToString();
        }

        /// <summary>One gold bullet with a hanging indent.</summary>
        public static string Bullet(string text) => "<color=#8CB3FF>•</color><indent=0.9em>" + text + "</indent>";

        public static void Hide(object owner)
        {
            if (_owner == null || _owner != owner) return;
            _owner = null;
            Changed?.Invoke();
        }
    }
}
