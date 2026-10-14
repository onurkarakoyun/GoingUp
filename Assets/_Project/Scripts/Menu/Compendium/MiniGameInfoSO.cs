using System.Collections.Generic;
using Elevator.Enemies;
using Elevator.Items;
using Elevator.Skills;
using UnityEngine;

namespace Elevator.Menu.Compendium
{
    /// <summary>Archive page for a world console. Text comes from minigame.&lt;Id&gt;.* keys.</summary>
    [CreateAssetMenu(menuName = "Elevator/Compendium/Mini-Game Info", fileName = "MiniGame_")]
    public sealed class MiniGameInfoSO : ScriptableObject
    {
        [Tooltip("Matches the console's WorldMiniGameBase id.")]
        public string Id = "minigame";
        public Sprite Icon;
    }
}
