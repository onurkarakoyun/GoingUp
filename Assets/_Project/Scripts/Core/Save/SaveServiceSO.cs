using UnityEngine;

namespace Elevator.Core.Save
{
    /// <summary>
    /// Abstract save backend. Core code depends only on this; the concrete JSON
    /// implementation lives in the Elevator.Save assembly.
    /// </summary>
    public abstract class SaveServiceSO : ScriptableObject
    {
        public abstract bool HasSave { get; }
        public abstract void Save(RunSaveData data);
        public abstract bool TryLoad(out RunSaveData data);
        public abstract void Delete();
    }
}
