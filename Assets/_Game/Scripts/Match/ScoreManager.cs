using System;
using System.Collections.Generic;

namespace BoxingGame
{
    public sealed class ScoreManager
    {
        private readonly Dictionary<int, int> scores;
        private readonly int firstFighter;
        private readonly int secondFighter;
        private readonly int normalPoints;
        private readonly int specialPoints;

        public event Action<int, int> ScoreChanged;

        public ScoreManager(int firstFighter, int secondFighter, int normalPunchPoints, int specialPunchPoints)
        {
            this.firstFighter = firstFighter;
            this.secondFighter = secondFighter;
            scores = new Dictionary<int, int> { { firstFighter, 0 }, { secondFighter, 0 } };
            normalPoints = Math.Max(0, normalPunchPoints);
            specialPoints = Math.Max(0, specialPunchPoints);
        }

        public int GetScore(int fighter) => scores.TryGetValue(fighter, out int value) ? value : 0;

        internal void Reset()
        {
            scores[firstFighter] = 0;
            scores[secondFighter] = 0;
            ScoreChanged?.Invoke(firstFighter, 0);
            ScoreChanged?.Invoke(secondFighter, 0);
        }

        internal int AwardPunch(int fighter, PunchKind kind)
        {
            int total = scores[fighter] + (kind == PunchKind.Special ? specialPoints : normalPoints);
            scores[fighter] = total;
            ScoreChanged?.Invoke(fighter, total);
            return total;
        }
    }
}
