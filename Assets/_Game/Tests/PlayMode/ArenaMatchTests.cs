using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BoxingGame.Tests
{
    public sealed class ArenaMatchTests
    {
        private sealed class ForwardCommand : IBoxerInputSource
        {
            public BoxerInput ReadInput() => new BoxerInput(Vector2.up, HeldPunches.None);
        }

        [UnityTest]
        public IEnumerator CountdownScoringTimeoutAndRematchResetTheArena()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Game/Scenes/BoxingArena.unity");
            yield return null;
            var match = Object.FindAnyObjectByType<MatchManager>();
            Assert.That(match, Is.Not.Null);
            var rigs = Object.FindObjectsByType<BoxerRig>();
            BoxerRig red = rigs.Single(rig => rig.transform.parent.name.Contains("Red"));
            BoxerRig blue = rigs.Single(rig => rig != red);
            var redBody = red.GetComponent<Rigidbody>();
            var blueBody = blue.GetComponent<Rigidbody>();
            var combat = red.GetComponent<CharacterCombatController>();
            var movement = red.GetComponent<BoxerMovement>();
            var stun = blue.GetComponent<BoxerStun>();
            Vector3 redCorner = redBody.position;
            Vector3 blueCorner = blueBody.position;
            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(redCorner.x, Is.GreaterThan(1.8f));
            Assert.That(redCorner.z, Is.LessThan(-1.8f));
            Assert.That(blueCorner.x, Is.LessThan(-1.8f));
            Assert.That(blueCorner.z, Is.GreaterThan(1.8f));

            movement.SetInputSource(new ForwardCommand());
            Punch(combat, PunchHand.Left);
            yield return new WaitForSeconds(0.18f);
            Assert.That(redBody.position, Is.EqualTo(redCorner));
            Assert.That(combat.Attack, Is.Null);
            Assert.That(combat.GetChargeProgress(PunchHand.Left), Is.Zero);
            movement.SetInputSource(null);

            yield return new WaitUntil(() => match.State == MatchState.Playing);
            Assert.That(redBody.isKinematic || blueBody.isKinematic, Is.False);
            Place(redBody, -0.52f, Quaternion.identity);
            Place(blueBody, 0.52f, Quaternion.Euler(0f, 180f, 0f));
            Punch(combat, PunchHand.Left);
            yield return new WaitForSeconds(0.4f);
            Assert.That(match.Scores.RedScore, Is.EqualTo(red.Configuration.Scoring.NormalPoints));
            Assert.That(match.Scores.BlueScore, Is.Zero);

            float priorScale = Time.timeScale;
            try
            {
                Time.timeScale = 24f;
                yield return new WaitUntil(() => match.TimeRemaining <= 4.15d);
            }
            finally
            {
                Time.timeScale = priorScale;
            }

            combat.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            combat.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            yield return new WaitUntil(() => match.TimeRemaining <= 0.44d);
            Assert.That(combat.IsSpecialReady(PunchHand.Right), Is.True);
            combat.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            yield return new WaitUntil(() => stun.IsStunned || match.State != MatchState.Playing);
            Assert.That(stun.IsStunned, Is.True, "Special hit should stun before the round clock expires.");
            yield return new WaitUntil(() => match.State == MatchState.RoundEnded);

            Assert.That(redBody.isKinematic && blueBody.isKinematic, Is.True);
            Assert.That(stun.IsStunned, Is.False);
            Assert.That(combat.Attack, Is.Null);
            Assert.That(combat.GetChargeProgress(PunchHand.Left), Is.Zero);
            Assert.That(match.RoundResult.Value.Outcome, Is.EqualTo(MatchOutcome.RedWins));
            yield return new WaitUntil(() => match.State == MatchState.MatchEnded);

            Assert.That(match.Result.Value.Outcome, Is.EqualTo(MatchOutcome.RedWins));
            Assert.That(match.Result.Value.RedScore, Is.EqualTo(red.Configuration.Scoring.NormalPoints + red.Configuration.Scoring.SpecialPoints));
            Assert.That(match.TryStartMatch(), Is.True);
            Assert.That(match.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(match.RoundNumber, Is.EqualTo(1));
            Assert.That(match.Scores.RedScore + match.Scores.BlueScore, Is.Zero);
            Assert.That(match.Result, Is.Null);
            Assert.That(redBody.position, Is.EqualTo(redCorner));
            Assert.That(blueBody.position, Is.EqualTo(blueCorner));
            Assert.That(combat.LeftHandPhase, Is.EqualTo(PunchPhase.Idle));
            Assert.That(combat.RightHandPhase, Is.EqualTo(PunchPhase.Idle));
            Assert.That(stun.IsStunned, Is.False);
        }

        private static void Punch(CharacterCombatController combat, PunchHand hand)
        {
            combat.ApplyInput(hand, PunchInputTransition.Down);
            combat.ApplyInput(hand, PunchInputTransition.Up);
        }

        private static void Place(Rigidbody body, float z, Quaternion rotation)
        {
            body.position = new Vector3(0f, 0f, z);
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }
    }
}
