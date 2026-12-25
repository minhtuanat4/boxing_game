using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BoxingGame.Tests
{
    public sealed class ArenaSinglePlayerTests
    {
        [UnityTest]
        public IEnumerator EasyCompletesAFullMatch() => CompleteMatch(SinglePlayerDifficulty.Easy);

        [UnityTest]
        public IEnumerator NormalCompletesAFullMatch() => CompleteMatch(SinglePlayerDifficulty.Normal);

        [UnityTest]
        public IEnumerator HardCompletesAFullMatch() => CompleteMatch(SinglePlayerDifficulty.Hard);

        private static IEnumerator CompleteMatch(SinglePlayerDifficulty difficulty)
        {
            yield return SinglePlayerSession.StartMatch(difficulty);
            yield return null;

            var match = Object.FindAnyObjectByType<MatchManager>();
            var session = Object.FindAnyObjectByType<ArenaMovementSession>();
            var combat = Object.FindAnyObjectByType<ArenaCombatSession>();
            var ai = Object.FindAnyObjectByType<AIBoxerController>();
            var ring = Object.FindAnyObjectByType<BoxingRingDimensions>();
            var fighters = Object.FindObjectsByType<BoxerRig>();
            BoxerRig blue = fighters.Single(rig => rig.transform.parent.name.Contains("Blue"));

            Assert.That(session.SelectedDifficulty, Is.EqualTo(difficulty));
            Assert.That(ai.IsConfigured, Is.True);
            Assert.That(ai.Difficulty.name, Is.EqualTo(difficulty.ToString()));
            Assert.That(match.RoundCount, Is.EqualTo(1));
            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(combat.Scores.GetScore(2), Is.Zero);

            int acceptedPoints = 0;
            var seen = new HashSet<ulong>();
            void RecordHit(ConfirmedBoxingHit hit)
            {
                if (hit.Attacker != blue)
                    return;
                Assert.That(seen.Add(hit.Attack.Id), Is.True);
                acceptedPoints += hit.Attack.Kind == PunchKind.Special
                    ? blue.Configuration.Scoring.SpecialPoints : blue.Configuration.Scoring.NormalPoints;
            }
            combat.HitConfirmed += RecordHit;

            float originalScale = Time.timeScale;
            bool sawPlaying = false;
            bool wasOutside = false;
            float start = Time.realtimeSinceStartup;
            try
            {
                Time.timeScale = 20f;
                while (match.State != MatchState.MatchEnded && Time.realtimeSinceStartup - start < 45f)
                {
                    if (match.State == MatchState.Playing)
                    {
                        sawPlaying = true;
                        Vector3 local = ring.transform.InverseTransformPoint(blue.transform.position);
                        wasOutside |= Mathf.Abs(local.x) > 3f || Mathf.Abs(local.z) > 3f;
                    }

                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = originalScale;
                combat.HitConfirmed -= RecordHit;
            }

            Assert.That(sawPlaying, Is.True);
            Assert.That(wasOutside, Is.False);
            Assert.That(match.State, Is.EqualTo(MatchState.MatchEnded));
            Assert.That(seen.Count, Is.GreaterThan(0), $"The {difficulty} opponent should land at least one validated hit.");
            Assert.That(match.Result.Value.BlueScore, Is.EqualTo(acceptedPoints));
            Assert.That(match.Result.Value.Outcome, Is.EqualTo(MatchOutcome.BlueWins));
            Assert.That(match.TryStartMatch(), Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(match.Scores.RedScore + match.Scores.BlueScore, Is.Zero);
            Assert.That(ai.Difficulty.name, Is.EqualTo(difficulty.ToString()));
            Assert.That(ai.State, Is.EqualTo(AIBoxerState.Idle));
        }
    }
}
