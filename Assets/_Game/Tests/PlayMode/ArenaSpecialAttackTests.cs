using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BoxingGame.Tests
{
    public sealed class ArenaSpecialAttackTests
    {
        private sealed class BackwardCommand : IBoxerInputSource
        {
            public BoxerInput ReadInput() => new BoxerInput(Vector2.down, HeldPunches.None);
        }

        [UnityTest]
        public IEnumerator EarlyReleaseIsNormalAndMissedSpecialAwardsNothing()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Game/Scenes/BoxingArena.unity");
            yield return null;
            var match = Object.FindAnyObjectByType<MatchManager>();
            Assert.That(match, Is.Not.Null);
            yield return new WaitUntil(() => match.State == MatchState.Playing);
            var session = Object.FindAnyObjectByType<ArenaCombatSession>();
            var (red, blue) = FindFighters();
            Place(red, -2f, Quaternion.identity);
            Place(blue, 2f, Quaternion.Euler(0f, 180f, 0f));

            var combat = red.GetComponent<CharacterCombatController>();
            combat.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            yield return new WaitForSeconds(0.2f);
            Assert.That(combat.IsSpecialReady(PunchHand.Left), Is.False);
            combat.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            Assert.That(combat.Attack.Value.Kind, Is.EqualTo(PunchKind.Normal));
            yield return new WaitForSeconds(0.7f);

            combat.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            combat.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            yield return new WaitForSeconds(red.Configuration.Combat.ChargeSeconds + 0.10f);
            Assert.That(combat.IsSpecialReady(PunchHand.Left), Is.True);
            Assert.That(combat.IsSpecialReady(PunchHand.Right), Is.True);
            Assert.That(combat.Attack.HasValue, Is.False);
            combat.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            combat.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            Assert.That(combat.Attack.Value.Kind, Is.EqualTo(PunchKind.Special));
            Assert.That(combat.Attack.Value.Hand, Is.EqualTo(PunchHand.Left));
            yield return new WaitForSeconds(red.Configuration.Combat.SpecialPunch.Duration + 0.10f);
            Assert.That(session.GetScore(red), Is.Zero);
            Assert.That(blue.GetComponent<BoxerStun>().IsStunned, Is.False);
            Assert.That(combat.Attack.HasValue, Is.False);
        }

        [UnityTest]
        public IEnumerator SpecialHitScoresOnceAndStunRestoresControl()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Game/Scenes/BoxingArena.unity");
            yield return null;
            var match = Object.FindAnyObjectByType<MatchManager>();
            Assert.That(match, Is.Not.Null);
            yield return new WaitUntil(() => match.State == MatchState.Playing);
            var session = Object.FindAnyObjectByType<ArenaCombatSession>();
            var (red, blue) = FindFighters();
            var attacker = red.GetComponent<CharacterCombatController>();
            var defender = blue.GetComponent<CharacterCombatController>();
            var stun = blue.GetComponent<BoxerStun>();
            Rigidbody body = blue.GetComponent<Rigidbody>();

            Place(red, -0.52f, Quaternion.identity);
            Place(blue, 0.52f, Quaternion.Euler(0f, 180f, 0f));
            attacker.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            defender.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            yield return new WaitForSeconds(red.Configuration.Combat.ChargeSeconds + 0.10f);

            int specials = 0;
            double hitTime = 0d;
            session.HitConfirmed += hit =>
            {
                if (hit.Attacker != red || hit.Attack.Kind != PunchKind.Special)
                    return;
                specials++;
                hitTime = Time.fixedTimeAsDouble;
            };
            attacker.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            float deadline = Time.time + 0.75f;
            while (!stun.IsStunned && Time.time < deadline)
                yield return null;

            Assert.That(stun.IsStunned, Is.True);
            Assert.That(body.constraints, Is.EqualTo(RigidbodyConstraints.FreezeAll));
            Assert.That(defender.GetChargeProgress(PunchHand.Left), Is.Zero);
            Assert.That(defender.Attack.HasValue, Is.False);
            Assert.That(stun.EndsAtSimulationTime - hitTime, Is.EqualTo(blue.Configuration.Stun.DurationSeconds).Within(0.001d));

            Vector3 frozenPosition = body.position;
            Quaternion frozenRotation = body.rotation;
            blue.GetComponent<BoxerMovement>().SetInputSource(new BackwardCommand());
            defender.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            defender.ApplyInput(PunchHand.Right, PunchInputTransition.Down);
            defender.ApplyInput(PunchHand.Right, PunchInputTransition.Up);
            yield return new WaitForSeconds(0.35f);

            Assert.That(stun.IsStunned, Is.True);
            Assert.That(Vector3.Distance(body.position, frozenPosition), Is.LessThan(0.015f));
            Assert.That(Quaternion.Angle(body.rotation, frozenRotation), Is.LessThan(1f));
            Assert.That(defender.Attack.HasValue, Is.False);
            Assert.That(session.GetScore(red), Is.EqualTo(red.Configuration.Scoring.SpecialPoints));
            Assert.That(specials, Is.EqualTo(1));

            deadline = Time.time + blue.Configuration.Stun.DurationSeconds + 0.25f;
            while (stun.IsStunned && Time.time < deadline)
                yield return null;
            Assert.That(stun.IsStunned, Is.False);
            Assert.That(body.constraints, Is.Not.EqualTo(RigidbodyConstraints.FreezeAll));
            Assert.That(Time.fixedTimeAsDouble - hitTime,
                Is.EqualTo(blue.Configuration.Stun.DurationSeconds).Within(2f * Time.fixedDeltaTime));
            yield return new WaitForSeconds(0.22f);
            Assert.That(Vector3.Distance(body.position, frozenPosition), Is.GreaterThan(0.15f));
            Assert.That(defender.Attack.HasValue, Is.False);
            defender.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            defender.ApplyInput(PunchHand.Left, PunchInputTransition.Up);
            Assert.That(defender.Attack.Value.Kind, Is.EqualTo(PunchKind.Normal));

            attacker.ApplyInput(PunchHand.Left, PunchInputTransition.Down);
            yield return new WaitForSeconds(0.25f);
            session.ResetForDisconnect();
            Assert.That(attacker.GetChargeProgress(PunchHand.Left), Is.Zero);
            Assert.That(defender.Attack.HasValue, Is.False);
            Assert.That(session.State, Is.EqualTo(MatchState.Waiting));
        }

        private static (BoxerRig Red, BoxerRig Blue) FindFighters()
        {
            var boxers = Object.FindObjectsByType<BoxerRig>();
            BoxerRig red = boxers.Single(x => x.transform.parent.name.Contains("Red"));
            return (red, boxers.Single(x => x != red));
        }

        private static void Place(BoxerRig boxer, float z, Quaternion rotation)
        {
            Rigidbody body = boxer.GetComponent<Rigidbody>();
            body.position = new Vector3(0f, 0f, z);
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }
    }
}
