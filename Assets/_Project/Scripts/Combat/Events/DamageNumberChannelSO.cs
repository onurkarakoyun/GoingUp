using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Combat
{
    [CreateAssetMenu(menuName = "Elevator/Events/Damage Number Channel", fileName = "DamageNumberChannel")]
    public sealed class DamageNumberChannelSO : EventChannelSO<DamageNumberEvent> { }
}
