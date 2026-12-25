using System.Collections.Generic;
using NUnit.Framework;

namespace BoxingGame.Tests
{
    public sealed class ChargeAndStunTests
    {
        [TestCase(2.99d, PunchKind.Normal)]
        [TestCase(3d, PunchKind.Special)]
        [TestCase(4.1d, PunchKind.Special)]
        public void ReleaseUsesTheAuthoritativeChargeThreshold(double seconds, PunchKind expected)
        {
            PunchTimeline timeline = CreateTimeline();
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            timeline.Advance(seconds);

            Assert.That(timeline.IsReady(PunchHand.Left), Is.EqualTo(expected == PunchKind.Special));
            Assert.That(timeline.Attack.HasValue, Is.False);
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            Assert.That(timeline.Attack.Value.Kind, Is.EqualTo(expected));
            Assert.That(timeline.Attack.Value.Hand, Is.EqualTo(PunchHand.Left));
            Assert.That(timeline.ChargeProgress(PunchHand.Left), Is.Zero);
        }

        [Test]
        public void ChargeUsesFixedTicksWithoutLosingTheThreeSecondBoundary()
        {
            PunchTimeline timeline = CreateTimeline();
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            for (int tick = 0; tick < 149; tick++)
                timeline.Advance(0.02f);
            Assert.That(timeline.IsReady(PunchHand.Left), Is.False);
            timeline.Advance(0.02f);
            Assert.That(timeline.IsReady(PunchHand.Left), Is.True);
        }

        [Test]
        public void BothHandsChargeIndependentlyButOnlyOneCanExecute()
        {
            PunchTimeline timeline = CreateTimeline();
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            timeline.Advance(1.2d);
            timeline.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            timeline.Advance(1.8d);

            Assert.That(timeline.IsReady(PunchHand.Left), Is.True);
            Assert.That(timeline.ChargeProgress(PunchHand.Right), Is.EqualTo(0.6d).Within(0.0001d));
            timeline.Advance(1.4d);
            Assert.That(timeline.IsReady(PunchHand.Right), Is.True);
            Assert.That(timeline.Attack.HasValue, Is.False);

            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            ulong attack = timeline.Attack.Value.Id;
            timeline.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            Assert.That(timeline.Attack.Value.Id, Is.EqualTo(attack));
            timeline.Advance(2d);
            Assert.That(timeline.Attack.HasValue, Is.False);
            Assert.That(timeline.ChargeProgress(PunchHand.Right), Is.Zero);
        }

        [Test]
        public void CancellationClosesAWindowAndClearsBothCharges()
        {
            PunchTimeline timeline = CreateTimeline();
            var windows = new List<bool>();
            timeline.HitWindowChanged += (_, open) => windows.Add(open);
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            timeline.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            timeline.Advance(3d);
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            timeline.Advance(.32d);
            Assert.That(timeline.Phase, Is.EqualTo(PunchPhase.Active));
            timeline.Stop();

            Assert.That(windows, Is.EqualTo(new[] { true, false }));
            Assert.That(timeline.Attack.HasValue, Is.False);
            Assert.That(timeline.ChargeProgress(PunchHand.Left), Is.Zero);
            Assert.That(timeline.ChargeProgress(PunchHand.Right), Is.Zero);
            timeline.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            Assert.That(timeline.Attack.HasValue, Is.False);
        }

        [Test]
        public void MissedAndDuplicateSpecialsUseTheSameValidationAsNormalPunches()
        {
            PunchTimeline timeline = CreateTimeline();
            var validation = new HitValidationService(1, 2);
            timeline.HitWindowChanged += (attack, active) =>
            {
                if (active)
                    validation.OpenAttack(MatchState.Playing, 1, attack);
                else
                    validation.CloseAttack(1, attack);
            };

            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            timeline.Advance(3d);
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            PunchAttack missed = timeline.Attack.Value;
            timeline.Advance(1.6d);
            Assert.That(validation.TryAccept(MatchState.Playing, 1, 2, missed, true), Is.False);

            timeline.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            timeline.Advance(3d);
            timeline.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            PunchAttack hit = timeline.Attack.Value;
            Assert.That(hit.Kind, Is.EqualTo(PunchKind.Special));
            timeline.Advance(.32d);
            Assert.That(validation.TryAccept(MatchState.Playing, 1, 2, hit, true), Is.True);
            Assert.That(validation.TryAccept(MatchState.Playing, 1, 2, hit, true), Is.False);
        }

        [Test]
        public void StunExpiresAtItsOriginalDeadlineAndCanBeCleared()
        {
            var timer = new StunTimer();
            Assert.That(timer.TryApply(10d, 1.5d), Is.True);
            Assert.That(timer.TryApply(10.8d, 1.5d), Is.False);
            Assert.That(timer.EndTime, Is.EqualTo(11.5d));
            Assert.That(timer.IsActive(11.499d), Is.True);
            Assert.That(timer.IsActive(11.5d), Is.False);
            Assert.That(timer.TryApply(11.5d, .80d), Is.True);
            Assert.That(timer.EndTime, Is.EqualTo(12.30d).Within(0.0001d));
            timer.Clear();
            Assert.That(timer.IsActive(11.6d), Is.False);
        }

        private static PunchTimeline CreateTimeline() => new PunchTimeline(
            new PunchTimings(.06f, .05f, .06f, .09f, .07f, .24f, .24f),
            new PunchTimings(.2f, .085f, .12f, .16f, .48f, .45f, .45f), 3f);
    }
}
