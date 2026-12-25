using System.Collections.Generic;
using NUnit.Framework;

namespace BoxingGame.Tests
{
    public sealed class HitValidationTests
    {
        private const int Red = 1;
        private const int Blue = 2;
        private HitValidationService service;

        [SetUp]
        public void SetUp() => service = new HitValidationService(Red, Blue);

        [Test]
        public void ValidActiveHitIsAccepted()
        {
            PunchAttack attack = NewPunch(PunchHand.Left);
            Assert.That(service.OpenAttack(MatchState.Playing, Red, attack), Is.True);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.True);
        }

        [Test]
        public void MissedPunchCannotScoreAfterClosing()
        {
            PunchAttack attack = NewPunch(PunchHand.Left);
            Assert.That(service.OpenAttack(MatchState.Playing, Red, attack), Is.True);
            service.CloseAttack(Red, attack);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.False);
            Assert.That(service.OpenAttack(MatchState.Playing, Red, attack), Is.False);
        }

        [Test]
        public void DuplicateContactsCanOnlyConsumeAnAttackOnce()
        {
            PunchAttack attack = NewPunch(PunchHand.Right);
            service.OpenAttack(MatchState.Playing, Red, attack);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.True);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.False);
        }

        [Test]
        public void SelfAndUnknownTargetsDoNotConsumeAttack()
        {
            PunchAttack attack = NewPunch(PunchHand.Left);
            service.OpenAttack(MatchState.Playing, Red, attack);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Red, attack, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, 9, attack, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.True);
        }

        [Test]
        public void InactiveHitboxOrNonPlayingMatchCannotScore()
        {
            PunchAttack attack = NewPunch(PunchHand.Left);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.False);
            Assert.That(service.OpenAttack(MatchState.Countdown, Red, attack), Is.False);
            service.OpenAttack(MatchState.Playing, Red, attack);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, false), Is.False);
            Assert.That(service.TryAccept(MatchState.RoundEnded, Red, Blue, attack, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, attack, true), Is.True);
        }

        [Test]
        public void RepeatedAttacksRequireTheirOwnIdentityAndWindow()
        {
            PunchAttack first = NewPunch(PunchHand.Left);
            PunchAttack second = NewPunch(PunchHand.Right);
            service.OpenAttack(MatchState.Playing, Red, first);
            Assert.That(service.TryAccept(MatchState.Playing, Blue, Red, first, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, second, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, default, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, first, true), Is.True);
            service.CloseAttack(Red, first);
            Assert.That(service.OpenAttack(MatchState.Playing, Red, second), Is.True);
            service.CloseAttack(Red, first);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, first, true), Is.False);
            Assert.That(service.TryAccept(MatchState.Playing, Red, Blue, second, true), Is.True);
        }

        [Test]
        public void ActivePoseSamplesIncludeTheEndOfTheWindowEvenWhenAStepSpansIt()
        {
            var timeline = CreateTimeline();
            var order = new List<string>();
            timeline.HitWindowChanged += (_, active) => order.Add(active ? "open" : "close");
            timeline.ActivePunchSampled += _ =>
            {
                Assert.That(timeline.Phase, Is.EqualTo(PunchPhase.Active));
                Assert.That(timeline.PhaseProgress, Is.EqualTo(1d).Within(0.001d));
                order.Add("sample");
            };
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            timeline.Advance(1d);
            Assert.That(order, Is.EqualTo(new[] { "open", "sample", "close" }));
        }

        private static PunchAttack NewPunch(PunchHand hand)
        {
            var timeline = CreateTimeline();
            timeline.ApplyInput(hand, PunchInputTransition.Down);
            timeline.ApplyInput(hand, PunchInputTransition.Up);
            return timeline.Attack.Value;
        }

        private static PunchTimeline CreateTimeline()
        {
            var normal = new PunchTimings(.06f, .05f, .06f, .09f, .07f, .24f, .24f);
            var special = new PunchTimings(.2f, .085f, .12f, .16f, .48f, .45f, .45f);
            return new PunchTimeline(normal, special, 3f);
        }
    }
}
