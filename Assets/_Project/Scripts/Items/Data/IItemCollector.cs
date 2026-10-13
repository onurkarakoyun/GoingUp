namespace Elevator.Items
{
    /// <summary>Anything that can take a passive item (the player).</summary>
    public interface IItemCollector
    {
        bool TryCollect(ItemData item);
    }
}
