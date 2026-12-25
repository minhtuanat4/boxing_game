using NUnit.Framework;

namespace BoxingGame.Tests
{
    public sealed class MatchStateMachineTests
    {
        [Test]
        public void WaitsForStartAndUsesTheFullCountdown()
        {
            var match = new MatchStateMachine(3d, 120d, 1, 1.5d);
            match.Advance(9d, default);
            Assert.That(match.State, Is.EqualTo(MatchState.Waiting));
            Assert.That(match.TryStartMatch(), Is.True);
            Assert.That(match.TryStartMatch(), Is.False);
            for (int i = 0; i < 149; i++)
                match.Advance(0.02f, default);

            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            match.Advance(0.02f, default);
            Assert.That(match.State, Is.EqualTo(MatchState.Playing));
            Assert.That(match.TimeRemaining, Is.EqualTo(120d));
            Assert.That(match.RoundNumber, Is.EqualTo(1));
        }

        [TestCase(4, 1, MatchOutcome.RedWins)]
        [TestCase(0, 3, MatchOutcome.BlueWins)]
        [TestCase(0, 0, MatchOutcome.Draw)]
        [TestCase(5, 5, MatchOutcome.Draw)]
        public void TimeExpiryDeterminesWinnerOrDrawFromFinalPoints(int red, int blue, MatchOutcome expected)
        {
            var match = new MatchStateMachine(3d, 120d, 1, 1.5d);
            var scores = new MatchResult(red, blue);
            match.TryStartMatch();
            match.Advance(3d, scores);
            for (int i = 0; i < 5999; i++)
                match.Advance(0.02f, scores);

            Assert.That(match.State, Is.EqualTo(MatchState.Playing));
            match.Advance(0.02f, scores);
            Assert.That(match.State, Is.EqualTo(MatchState.RoundEnded));
            Assert.That(match.TimeRemaining, Is.EqualTo(1.5d));
            Assert.That(match.RoundResult.Value.Outcome, Is.EqualTo(expected));
            Assert.That(match.TryStartMatch(), Is.False);
            match.Advance(1.5d, new MatchResult(999, 999));

            Assert.That(match.State, Is.EqualTo(MatchState.MatchEnded));
            Assert.That(match.Result.Value.Outcome, Is.EqualTo(expected));
            Assert.That(match.Result.Value.RedScore, Is.EqualTo(red));
            Assert.That(match.Result.Value.BlueScore, Is.EqualTo(blue));
        }

        [Test]
        public void MultipleRoundsUsePerRoundResultsAndCumulativePoints()
        {
            var match = new MatchStateMachine(3d, 20d, 2, 1.5d);
            match.TryStartMatch();
            match.Advance(3d, default);
            match.Advance(20d, new MatchResult(6, 1));
            Assert.That(match.RoundResult.Value.Outcome, Is.EqualTo(MatchOutcome.RedWins));
            match.Advance(1.5d, new MatchResult(6, 1));
            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(match.RoundNumber, Is.EqualTo(2));
            Assert.That(match.RoundResult.HasValue, Is.False);
            match.Advance(3d, new MatchResult(6, 1));
            match.Advance(20d, new MatchResult(6, 4));
            Assert.That(match.RoundResult.Value.Outcome, Is.EqualTo(MatchOutcome.BlueWins));
            Assert.That(match.RoundResult.Value.BlueScore, Is.EqualTo(3));
            match.Advance(1.5d, default);
            Assert.That(match.Result.Value.Outcome, Is.EqualTo(MatchOutcome.RedWins));
        }

        [Test]
        public void RematchAndDisconnectResetTimerRoundAndResults()
        {
            var match = new MatchStateMachine(3d, 20d, 1, 1.5d);
            match.TryStartMatch();
            match.Advance(3d, default);
            match.Advance(20d, new MatchResult(3, 0));
            match.Advance(1.5d, default);

            Assert.That(match.TryStartMatch(), Is.True);
            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(match.RoundNumber, Is.EqualTo(1));
            Assert.That(match.TimeRemaining, Is.EqualTo(3d));
            Assert.That(match.Result.HasValue || match.RoundResult.HasValue, Is.False);

            match.Reset();
            Assert.That(match.State, Is.EqualTo(MatchState.Waiting));
            Assert.That(match.RoundNumber, Is.Zero);
            Assert.That(match.TimeRemaining, Is.Zero);
        }
    }
}
