using System;

namespace BoxingGame
{
    public sealed class StunTimer
    {
        public double EndTime { get; private set; } = double.NegativeInfinity;

        public bool IsActive(double simulationTime) => EndTime - simulationTime > 0.000001d;

        public bool TryApply(double simulationTime, double duration)
        {
            if (IsActive(simulationTime))
                return false;

            EndTime = simulationTime + Math.Max(0.01d, duration);
            return true;
        }

        public void Clear() => EndTime = double.NegativeInfinity;
    }
}
