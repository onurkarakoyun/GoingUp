namespace Elevator.Combat
{
    public readonly struct HealthChangedArgs
    {
        public readonly float Current;
        public readonly float Max;
        public readonly float Delta;
        /// <summary>The object whose health changed (may be null).</summary>
        public readonly UnityEngine.GameObject Source;

        public HealthChangedArgs(float current, float max, float delta, UnityEngine.GameObject source = null)
        {
            Current = current;
            Max = max;
            Delta = delta;
            Source = source;
        }

        public float Normalized => Max > 0f ? Current / Max : 0f;
    }
}
