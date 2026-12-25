using System.Collections.Generic;
using NUnit.Framework;

namespace BoxingGame.Tests
{
    public sealed class AIBoxerBrainTests
    {
        private static readonly PunchTimings Normal = new PunchTimings(.06f, .05f, .06f, .09f, .07f, .24f, .24f);
        private static readonly PunchTimings Special = new PunchTimings(.2f, .085f, .12f, .16f, .48f, .45f, .45f);

        [Test]
        public void RespectsReactionDelayAndReturnsNoCommandsDuringStun()
        {
            var brain = new AIBoxerBrain(Tuning(.35f, .9f, .88f, .44f, .25f, 0f), 1);
            AIBoxerCommand command = brain.Step(.02d, Observe(false, false, 5f));
            Assert.That(brain.State, Is.EqualTo(AIBoxerState.Idle));
            Assert.That(command.Forward, Is.Zero);
            command = brain.Step(.18d, Observe(true, false, 5f));
            Assert.That(command.Forward, Is.Zero);
            command = brain.Step(.18d, Observe(true, false, 5f));
            Assert.That(brain.State, Is.EqualTo(AIBoxerState.ApproachTarget));
            Assert.That(command.Forward, Is.GreaterThan(.5f));
            command = brain.Step(.02d, Observe(true, true, 1f));
            Assert.That(brain.State, Is.EqualTo(AIBoxerState.Stunned));
            Assert.That(command.Forward, Is.Zero);
            Assert.That(command.Strafe, Is.Zero);
            Assert.That(command.Hold.HasValue, Is.False);
        }

        [Test]
        public void DifficultyChangesMovementDecisions()
        {
            AIBoxerBrain passive = new AIBoxerBrain(Tuning(.5f, 1.5f, .72f, 0f, 0f, 0f), 4);
            AIBoxerBrain active = new AIBoxerBrain(Tuning(.15f, .6f, 1f, 1f, 1f, 0f), 4);
            var outside = Observe(true, false, 5f);
            Assert.That(passive.Step(.02d, outside).Forward, Is.LessThan(active.Step(.02d, outside).Forward));

            var circlingDistance = new AIBoxerObservation(true, false, false, 1.17f, PunchPhase.Cooldown, PunchPhase.Cooldown);
            active.Step(.25d, circlingDistance);
            Assert.That(active.State, Is.EqualTo(AIBoxerState.CircleTarget));
            active.Step(.25d, new AIBoxerObservation(true, false, false, .86f, PunchPhase.Cooldown, PunchPhase.Cooldown));
            Assert.That(active.State, Is.EqualTo(AIBoxerState.Retreat));

            passive.Step(.65d, circlingDistance);
            Assert.That(passive.State, Is.EqualTo(AIBoxerState.MaintainDistance));
        }

        [Test]
        public void SpecialChargeWaitsForTheCombatTimeline()
        {
            var brain = new AIBoxerBrain(Tuning(.2f, .7f, .88f, .4f, .15f, 1f), 2);
            var timeline = new PunchTimeline(Normal, Special, 3f);
            PunchHand? held = null;
            double elapsed = 0d;
            while (!timeline.Attack.HasValue && elapsed < 5d)
            {
                AIBoxerCommand command = brain.Step(.02d, Observe(true, false, 1.02f, timeline));
                Apply(timeline, ref held, command.Hold);
                timeline.Advance(.02d);
                elapsed += .02d;
            }

            Assert.That(elapsed, Is.GreaterThanOrEqualTo(3d));
            Assert.That(timeline.Attack.HasValue, Is.True);
            Assert.That(timeline.Attack.Value.Kind, Is.EqualTo(PunchKind.Special));
            Assert.That(brain.State, Is.EqualTo(AIBoxerState.SpecialAttack));
        }

        [Test]
        public void AlternatesAcceptedHandsAndRecoversAtTheConfiguredFrequency()
        {
            List<(PunchAttack Attack, double Started)> fast = RecordAttacks(.6f);
            List<(PunchAttack Attack, double Started)> slow = RecordAttacks(1.5f);
            Assert.That(fast.Count, Is.GreaterThan(slow.Count));
            Assert.That(slow.Count, Is.GreaterThan(2));
            for (int i = 1; i < fast.Count; i++)
            {
                Assert.That(fast[i].Attack.Hand, Is.Not.EqualTo(fast[i - 1].Attack.Hand));
                Assert.That(fast[i].Started - fast[i - 1].Started, Is.GreaterThanOrEqualTo(.59d));
                Assert.That(fast[i].Attack.Kind, Is.EqualTo(PunchKind.Normal));
            }
        }

        [TestCase(.60f, 1.50f, .72f, .24f, .12f, .05f)]
        [TestCase(.35f, .90f, .88f, .44f, .25f, .15f)]
        [TestCase(.18f, .60f, 1f, .65f, .35f, .28f)]
        public void EachDifficultyCompletesAClockAndValidatedIntentSimulation(float reaction, float interval,
            float approach, float circle, float retreat, float special)
        {
            const double step = .02d;
            var clock = new MatchStateMachine(3d, 120d, 1, 1.5d);
            var brain = new AIBoxerBrain(Tuning(reaction, interval, approach, circle, retreat, special), 42);
            var timeline = new PunchTimeline(Normal, Special, 3f);
            var validator = new HitValidationService(1, 2);
            PunchHand? held = null;
            float spacing = 5.9f;
            int blue = 0;
            timeline.HitWindowChanged += (attack, opened) =>
            {
                if (!opened)
                {
                    validator.CloseAttack(2, attack);
                    return;
                }

                validator.OpenAttack(clock.State, 2, attack);
                // Model contact by tested spacing here. The Unity Play Mode suite uses the actual swept glove.
                if (spacing <= 1.22f && validator.TryAccept(clock.State, 2, 1, attack, true))
                    blue += attack.Kind == PunchKind.Special ? 3 : 1;
            };
            clock.TryStartMatch();
            bool wasPlaying = false;
            for (int i = 0; i < 6300 && clock.State != MatchState.MatchEnded; i++)
            {
                clock.Advance(step, new MatchResult(0, blue));
                bool playing = clock.State == MatchState.Playing;
                if (!playing && wasPlaying)
                {
                    timeline.Stop();
                    held = null;
                }

                AIBoxerCommand command = brain.Step(step, Observe(playing, false, spacing, timeline));
                Apply(timeline, ref held, command.Hold);
                timeline.Advance(step);
                spacing = System.Math.Clamp(spacing - command.Forward * .07f, .78f, 5.9f);
                wasPlaying = playing;
            }

            Assert.That(clock.State, Is.EqualTo(MatchState.MatchEnded));
            Assert.That(blue, Is.GreaterThan(0));
            Assert.That(clock.Result.Value.Outcome, Is.EqualTo(MatchOutcome.BlueWins));
            Assert.That(timeline.Attack.HasValue, Is.False);
        }

        private static List<(PunchAttack Attack, double Started)> RecordAttacks(float interval)
        {
            var result = new List<(PunchAttack, double)>();
            var brain = new AIBoxerBrain(Tuning(.2f, interval, .88f, .5f, .15f, 0f), 2);
            var timeline = new PunchTimeline(Normal, Special, 3f);
            PunchHand? held = null;
            ulong latest = 0;
            for (int tick = 0; tick < 400; tick++)
            {
                AIBoxerCommand command = brain.Step(.02d, Observe(true, false, 1.08f, timeline));
                Apply(timeline, ref held, command.Hold);
                timeline.Advance(.02d);
                if (timeline.Attack is PunchAttack attack && attack.Id != latest)
                {
                    latest = attack.Id;
                    result.Add((attack, tick * .02d));
                }
            }
            return result;
        }

        private static void Apply(PunchTimeline timeline, ref PunchHand? held, PunchHand? command)
        {
            if (held == command)
                return;
            if (held is PunchHand old)
                timeline.ApplyInput(old, PunchInputTransition.Up);
            held = command;
            if (command is PunchHand next)
                timeline.ApplyInput(next, PunchInputTransition.Down);
        }

        private static AIBoxerObservation Observe(bool playing, bool stunned, float distance, PunchTimeline timeline = null) =>
            new AIBoxerObservation(playing, stunned, timeline?.Attack.HasValue ?? false, distance,
                timeline?.GetHandPhase(PunchHand.Left) ?? PunchPhase.Idle,
                timeline?.GetHandPhase(PunchHand.Right) ?? PunchPhase.Idle);

        private static AIBoxerTuning Tuning(float reaction, float interval, float speed, float circle, float retreat, float special) =>
            new AIBoxerTuning(reaction, interval, 1.1f, 1.27f, speed, .66f, circle, retreat, special);
    }
}
