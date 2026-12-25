using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BoxingGame.Tests
{
    public sealed class ArenaCombatTests
    {
        [UnityTest]
        public IEnumerator MissAndTwoConfirmedPunchesUseTheActualArenaPrefabs()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Game/Scenes/BoxingArena.unity");
            yield return null;
            var match = Object.FindAnyObjectByType<MatchManager>();
            Assert.That(match, Is.Not.Null);
            yield return new WaitUntil(() => match.State == MatchState.Playing);
            var session = Object.FindAnyObjectByType<ArenaCombatSession>();
            Assert.That(session, Is.Not.Null);
            var boxers = Object.FindObjectsByType<BoxerRig>();
            var red = boxers.Single(x => x.transform.parent.name.Contains("Red"));
            var blue = boxers.Single(x => x != red);
            var combat = red.GetComponent<CharacterCombatController>();
            var gloves = red.GetComponentsInChildren<GloveHitbox>().Select(x => x.GetComponent<SphereCollider>()).ToArray();
            Assert.That(gloves.Length, Is.EqualTo(2));
            Assert.That(gloves.All(x => !x.enabled), Is.True);
            int impacts = 0;
            int opened = 0;
            int closed = 0;
            session.HitConfirmed += _ => impacts++;
            combat.HitWindowChanged += (_, active) =>
            {
                if (active)
                {
                    Assert.That(gloves.Count(x => x.enabled), Is.EqualTo(1));
                    opened++;
                }
                else
                {
                    Assert.That(gloves.All(x => !x.enabled), Is.True);
                    closed++;
                }
            };
            int points = red.Configuration.Scoring.NormalPoints;

            Place(red, -2.15f, Quaternion.identity);
            Place(blue, 2.15f, Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForFixedUpdate();
            Punch(combat, PunchHand.Left);
            yield return new WaitForSeconds(0.66f);
            Assert.That(session.GetScore(red), Is.Zero);
            Assert.That(impacts, Is.Zero);
            Assert.That(gloves.All(x => !x.enabled), Is.True);

            Place(red, -0.54f, Quaternion.identity);
            Place(blue, 0.54f, Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForFixedUpdate();
            Transform recoil = blue.Head.Find("Head Visual Recoil");
            ParticleSystem impact = session.GetComponentInChildren<ParticleSystem>();
            Assert.That(recoil, Is.Not.Null);
            Assert.That(impact, Is.Not.Null);
            Vector3 neutral = recoil.localPosition;
            float maxRecoil = 0f;
            bool emitted = false;
            Punch(combat, PunchHand.Left);
            float observeUntil = Time.time + 0.40f;
            while (Time.time < observeUntil)
            {
                yield return null;
                maxRecoil = Mathf.Max(maxRecoil, Vector3.Distance(neutral, recoil.localPosition));
                emitted |= impact.particleCount > 0;
            }
            Assert.That(maxRecoil, Is.GreaterThan(0.01f));
            Assert.That(emitted, Is.True);
            Assert.That(gloves.All(x => !x.enabled), Is.True);
            Assert.That(session.GetScore(red), Is.EqualTo(points));
            Assert.That(impacts, Is.EqualTo(1));

            Punch(combat, PunchHand.Right);
            yield return new WaitForSeconds(0.40f);
            Assert.That(session.GetScore(red), Is.EqualTo(points * 2));
            Assert.That(session.GetScore(blue), Is.Zero);
            Assert.That(impacts, Is.EqualTo(2));
            Assert.That(opened, Is.EqualTo(3));
            Assert.That(closed, Is.EqualTo(3));
        }

        private static void Punch(CharacterCombatController combat, PunchHand hand)
        {
            combat.ApplyInput(hand, PunchInputTransition.Down);
            combat.ApplyInput(hand, PunchInputTransition.Up);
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
