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

        public static void Hide(object owner)
        {
            if (_owner == null || _owner != owner) return;
            _owner = null;
            Changed?.Invoke();
        }
    }
}
