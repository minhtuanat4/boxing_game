using System;

namespace BoxingGame
{
    public enum MatchOutcome : byte { RedWins, BlueWins, Draw }

    public readonly struct MatchResult
    {
        public int RedScore { get; }
        public int BlueScore { get; }

        public MatchOutcome Outcome => RedScore > BlueScore ? MatchOutcome.RedWins :
            BlueScore > RedScore ? MatchOutcome.BlueWins : MatchOutcome.Draw;

        public MatchResult(int redScore, int blueScore)
        {
            RedScore = redScore;
            BlueScore = blueScore;
        }
    }

    // The authority feeds elapsed simulation time and a snapshot of the confirmed scores.
    public sealed class MatchStateMachine
    {
        private const double TickPrecision = 0.00001d;
        private readonly double countdown;
        private readonly double roundLength;
        private readonly double roundBreak;
        private MatchResult previousRoundTotals;
        private MatchResult lastRoundTotals;

        public MatchState State { get; private set; } = MatchState.Waiting;
        public int RoundNumber { get; private set; }
        public int RoundCount { get; }
        public double TimeRemaining { get; private set; }
        public MatchResult? RoundResult { get; private set; }
        public MatchResult? Result { get; private set; }

        public MatchStateMachine(double countdownSeconds, double roundSeconds, int roundCount, double roundBreakSeconds)
        {
            countdown = Math.Max(0.01d, countdownSeconds);
            roundLength = Math.Max(0.01d, roundSeconds);
            roundBreak = Math.Max(0.01d, roundBreakSeconds);
            RoundCount = Math.Max(1, roundCount);
        }

        public bool TryStartMatch()
        {
            if (State != MatchState.Waiting && State != MatchState.MatchEnded)
                return false;

            Reset();
            RoundNumber = 1;
            Enter(MatchState.Countdown, countdown);
            return true;
        }

        public void Advance(double seconds, MatchResult totals)
        {
            if (State == MatchState.Waiting || State == MatchState.MatchEnded)
                return;

            TimeRemaining = Math.Max(0d, TimeRemaining - Math.Max(0d, seconds));
            if (TimeRemaining > TickPrecision)
                return;

            // Each transition happens at a simulation boundary before the fighters run their next tick.
            switch (State)
            {
                case MatchState.Countdown:
                    Enter(MatchState.Playing, roundLength);
                    break;
                case MatchState.Playing:
                    lastRoundTotals = totals;
                    RoundResult = new MatchResult(totals.RedScore - previousRoundTotals.RedScore,
                        totals.BlueScore - previousRoundTotals.BlueScore);
                    Enter(MatchState.RoundEnded, roundBreak);
                    break;
                case MatchState.RoundEnded:
                    if (RoundNumber == RoundCount)
                    {
                        Result = lastRoundTotals;
                        Enter(MatchState.MatchEnded, 0d);
                    }
                    else
                    {
                        RoundNumber++;
                        previousRoundTotals = lastRoundTotals;
                        RoundResult = null;
                        Enter(MatchState.Countdown, countdown);
                    }
                    break;
            }
        }

        public void Reset()
        {
            previousRoundTotals = default;
            lastRoundTotals = default;
            RoundNumber = 0;
            RoundResult = null;
            Result = null;
            Enter(MatchState.Waiting, 0d);
        }

        private void Enter(MatchState state, double duration)
        {
            State = state;
            TimeRemaining = duration;
        }
    }
}
