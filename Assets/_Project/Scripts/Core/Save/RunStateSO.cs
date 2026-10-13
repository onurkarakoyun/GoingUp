using System;
using UnityEngine;

namespace Elevator.Core.Save
{
    /// <summary>
    /// Runtime container for the active run. Systems read and write run data here;
    /// the save service only serialises a snapshot of it on floor entry.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Run/Run State", fileName = "RunState")]
    public sealed class RunStateSO : ScriptableObject
    {
        [NonSerialized] private RunSaveData _data;
        [NonSerialized] private bool _hasActiveRun;

        public bool HasActiveRun => _hasActiveRun;

        /// <summary>Live run data. Null when no run is active.</summary>
        public RunSaveData Data => _data;

        public event Action RunStarted;
        public event Action RunCleared;

        private void OnEnable()
        {
            // ScriptableObjects keep values between editor play sessions; always start clean.
            _data = null;
            _hasActiveRun = false;
        }

        public void BeginNewRun(int seed)
        {
            _data = new RunSaveData { Seed = seed };
            _hasActiveRun = true;
            RunStarted?.Invoke();
        }

        public void LoadRun(RunSaveData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _hasActiveRun = true;
            RunStarted?.Invoke();
        }

        public void Clear()
        {
            _data = null;
            _hasActiveRun = false;
            RunCleared?.Invoke();
        }
    }
}
