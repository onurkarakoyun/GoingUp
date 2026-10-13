namespace Elevator.Combat
{
    public readonly struct HealthChangedArgs
    {
        public readonly float Current;
        public readonly float Max;
        public readonly float Delta;

        public HealthChangedArgs(float current, float max, float delta)
        {
            Current = current;
            Max = max;
            Delta = delta;
        }

        public float Normalized => Max > 0f ? Current / Max : 0f;
    }
}
