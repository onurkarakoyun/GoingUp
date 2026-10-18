using System;

namespace Elevator.Core.Interaction
{
    /// <summary>One option of a "pick 1 of N" set (item pedestal, weapon pedestal).</summary>
    public interface IChoiceOption
    {
        /// <summary>Raised when the player takes this option.</summary>
        event Action<IChoiceOption> Chosen;

        /// <summary>Another option was taken: disappear without giving anything.</summary>
        void Withdraw();
    }
}
