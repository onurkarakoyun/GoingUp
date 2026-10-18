using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Core.GameFlow
{
    [CreateAssetMenu(menuName = "Elevator/Events/Run Summary Channel", fileName = "RunSummaryChannel")]
    public sealed class RunSummaryChannelSO : EventChannelSO<RunSummary> { }
}
