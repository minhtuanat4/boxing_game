using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace BoxingGame.Tests
{
    public sealed class LanProtocolTests
    {
        [Test]
        public void InvalidMovementIsRejectedAndDiagonalsAreNormalized()
        {
            Assert.That(LanProtocol.TryMovement(float.NaN, 0f, out _), Is.False);
            Assert.That(LanProtocol.TryMovement(0f, float.PositiveInfinity, out _), Is.False);
            Assert.That(LanProtocol.TryMovement(-1.25f, 0f, out _), Is.False);
            Assert.That(LanProtocol.TryMovement(1f, 1f, out Vector2 move), Is.True);
            Assert.That(move.magnitude, Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void SnapshotRoundTripPreservesAttackStateChargeStunAndMatchResult()
        {
            var attack = new PunchAttack(10, PunchHand.Right, PunchKind.Special, 1f);
            var fighter = new LanFighterFrame(new Vector3(1, 0, -1), Quaternion.identity,
                new Vector3(.2f, 0, .1f), attack, PunchPhase.Active, .4f, .28f, 0f, 1.2f);
            var totals = new MatchResult(4, 7);
            var match = new LanMatchFrame(MatchState.MatchEnded, 0f, 1, 1, totals, totals, totals);
            byte[] packet = LanProtocol.Encode(LanMessage.State, w =>
            {
                match.Write(w);
                fighter.Write(w);
            });
            using var stream = new MemoryStream(packet);
            using var reader = new BinaryReader(stream);
            Assert.That(reader.ReadByte(), Is.EqualTo((byte)LanMessage.State));
            LanMatchFrame decodedMatch = LanMatchFrame.Read(reader);
            LanFighterFrame decodedFighter = LanFighterFrame.Read(reader);
            Assert.That(decodedMatch.IsValid && decodedFighter.IsValid, Is.True);
            Assert.That(decodedMatch.State, Is.EqualTo(MatchState.MatchEnded));
            Assert.That(decodedMatch.Result.Value.Outcome, Is.EqualTo(MatchOutcome.BlueWins));
            Assert.That(decodedMatch.Scores.BlueScore, Is.EqualTo(7));
            Assert.That(decodedFighter.Position, Is.EqualTo(fighter.Position));
            Assert.That(decodedFighter.LocalVelocity, Is.EqualTo(fighter.LocalVelocity));
            Assert.That(decodedFighter.Attack.Value.Id, Is.EqualTo(10ul));
            Assert.That(decodedFighter.Attack.Value.Kind, Is.EqualTo(PunchKind.Special));
            Assert.That(decodedFighter.Attack.Value.Hand, Is.EqualTo(PunchHand.Right));
            Assert.That(decodedFighter.Phase, Is.EqualTo(PunchPhase.Active));
            Assert.That(decodedFighter.Progress, Is.EqualTo(.4f));
            Assert.That(decodedFighter.LeftCharge, Is.EqualTo(.28f));
            Assert.That(decodedFighter.StunSeconds, Is.EqualTo(1.2f));
            Assert.That(stream.Position, Is.EqualTo(stream.Length));
            Assert.That(packet.Length, Is.LessThan(LanTransport.MaxPacketSize));
        }
    }
}
