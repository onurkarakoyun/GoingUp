using Elevator.Core.Save;
using Elevator.Core.Scenes;

namespace Elevator.Core.GameFlow
{
    /// <summary>Shared dependencies handed to every game state.</summary>
    public sealed class GameFlowContext
    {
        public GameFlowConfigSO Config { get; }
        public SceneLoader Scenes { get; }
        public SaveServiceSO Save { get; }
        public RunStateSO Run { get; }

        public GameFlowContext(GameFlowConfigSO config, SceneLoader scenes, SaveServiceSO save, RunStateSO run)
        {
            Config = config;
            Scenes = scenes;
            Save = save;
            Run = run;
        }
    }
}
