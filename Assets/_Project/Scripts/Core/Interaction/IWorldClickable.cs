namespace Elevator.Core.Interaction
{
    /// <summary>
    /// In-world object the mouse can hover and click (elevator buttons, mini-game consoles).
    /// Needs a Collider2D on the same object or a child.
    /// </summary>
    public interface IWorldClickable
    {
        bool IsInteractable { get; }
        void OnPointerEnter();
        void OnPointerExit();
        void OnPointerClick();
    }
}
