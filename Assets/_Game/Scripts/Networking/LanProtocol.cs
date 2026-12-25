using System;
using System.IO;
using UnityEngine;

namespace BoxingGame
{
    internal enum LanMessage : byte { EnterArena = 1, Ready, Move, Punch, State, Hit, Rematch, Hello }

    internal readonly struct LanFighterFrame
    {
        internal readonly Vector3 Position, LocalVelocity;
        internal readonly Quaternion Rotation;
        internal readonly PunchAttack? Attack;
        internal readonly PunchPhase Phase;
        internal readonly float Progress, LeftCharge, RightCharge, StunSeconds;

        internal LanFighterFrame(Vector3 position, Quaternion rotation, Vector3 velocity, PunchAttack? attack,
            PunchPhase phase, float progress, float leftCharge, float rightCharge, float stunSeconds)
        {
            Position = position;
            Rotation = rotation;
            LocalVelocity = velocity;
            Attack = attack;
            Phase = phase;
            Progress = progress;
            LeftCharge = leftCharge;
            RightCharge = rightCharge;
            StunSeconds = stunSeconds;
        }

        internal bool IsValid =>
            LanProtocol.IsFinite(Position) && LanProtocol.IsFinite(LocalVelocity) &&
            LanProtocol.IsFinite(new Vector3(Rotation.x, Rotation.y, Rotation.z)) && LanProtocol.IsFinite(Rotation.w) &&
            Quaternion.Dot(Rotation, Rotation) is > 0.98f and < 1.02f &&
            (byte)Phase <= (byte)PunchPhase.Ready &&
            LanProtocol.IsFraction(Progress) && LanProtocol.IsFraction(LeftCharge) && LanProtocol.IsFraction(RightCharge) &&
            LanProtocol.IsFinite(StunSeconds) && StunSeconds >= 0f &&
            (!Attack.HasValue || LanProtocol.IsAttack(Attack.Value));

        internal void Write(BinaryWriter w)
        {
            LanProtocol.Write(w, Position);
            w.Write(Rotation.x);
            w.Write(Rotation.y);
            w.Write(Rotation.z);
            w.Write(Rotation.w);
            LanProtocol.Write(w, LocalVelocity);
            LanProtocol.Write(w, Attack.GetValueOrDefault());
            w.Write((byte)Phase);
            w.Write(Progress);
            w.Write(LeftCharge);
            w.Write(RightCharge);
            w.Write(StunSeconds);
        }

        internal static LanFighterFrame Read(BinaryReader r)
        {
            Vector3 position = LanProtocol.ReadVector(r);
            var rotation = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            Vector3 velocity = LanProtocol.ReadVector(r);
            PunchAttack attack = LanProtocol.ReadAttack(r);
            return new LanFighterFrame(position, rotation, velocity, attack.Id == 0 ? null : attack,
                (PunchPhase)r.ReadByte(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }
    }

    internal readonly struct LanMatchFrame
    {
        internal readonly MatchState State;
        internal readonly float Remaining;
        internal readonly int Round, RoundCount;
        internal readonly MatchResult Scores;
        internal readonly MatchResult? RoundResult, Result;

        internal LanMatchFrame(MatchState state, float remaining, int round, int count,
            MatchResult scores, MatchResult? roundResult, MatchResult? result)
        {
            State = state;
            Remaining = remaining;
            Round = round;
            RoundCount = count;
            Scores = scores;
            RoundResult = roundResult;
            Result = result;
        }

        internal bool IsValid =>
            (byte)State <= (byte)MatchState.MatchEnded && LanProtocol.IsFinite(Remaining) && Remaining >= 0f &&
            Round >= 0 && Round <= RoundCount && ValidScore(Scores) && ValidScore(RoundResult) && ValidScore(Result);

        private static bool ValidScore(MatchResult? result) =>
            !result.HasValue || (result.Value.RedScore >= 0 && result.Value.BlueScore >= 0);

        internal void Write(BinaryWriter w)
        {
            w.Write((byte)State);
            w.Write(Remaining);
            w.Write(Round);
            w.Write(RoundCount);
            WriteResult(w, Scores);
            WriteResult(w, RoundResult);
            WriteResult(w, Result);
        }

        internal static LanMatchFrame Read(BinaryReader r) => new LanMatchFrame((MatchState)r.ReadByte(),
            r.ReadSingle(), r.ReadInt32(), r.ReadInt32(), ReadResult(r) ?? default, ReadResult(r), ReadResult(r));

        private static void WriteResult(BinaryWriter w, MatchResult? result)
        {
            w.Write(result.HasValue);
            if (result is MatchResult value)
            {
                w.Write(value.RedScore);
                w.Write(value.BlueScore);
            }
        }

        private static MatchResult? ReadResult(BinaryReader r) =>
            r.ReadBoolean() ? new MatchResult(r.ReadInt32(), r.ReadInt32()) : null;
    }

    public static class LanProtocol
    {
        public static bool TryMovement(float x, float y, out Vector2 movement)
        {
            movement = Vector2.zero;
            if (!IsFinite(x) || !IsFinite(y) || Mathf.Abs(x) > 1f || Mathf.Abs(y) > 1f)
                return false;

            movement = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            return true;
        }

        internal static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        internal static bool IsFraction(float value) => IsFinite(value) && value >= 0f && value <= 1f;

        internal static bool IsAttack(PunchAttack attack) =>
            attack.Id != 0 && (byte)attack.Hand <= (byte)PunchHand.Right &&
            (byte)attack.Kind <= (byte)PunchKind.Special && IsFraction(attack.ReleasedCharge);

        internal static byte[] Encode(LanMessage message, Action<BinaryWriter> write = null)
        {
            using var stream = new MemoryStream(LanTransport.MaxPacketSize);
            using var writer = new BinaryWriter(stream);
            writer.Write((byte)message);
            write?.Invoke(writer);
            return stream.ToArray();
        }

        internal static void Write(BinaryWriter w, Vector3 value)
        {
            w.Write(value.x);
            w.Write(value.y);
            w.Write(value.z);
        }

        internal static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        internal static void Write(BinaryWriter w, PunchAttack attack)
        {
            w.Write(attack.Id);
            w.Write((byte)attack.Hand);
            w.Write((byte)attack.Kind);
            w.Write(attack.ReleasedCharge);
        }

        internal static PunchAttack ReadAttack(BinaryReader r) =>
            new PunchAttack(r.ReadUInt64(), (PunchHand)r.ReadByte(), (PunchKind)r.ReadByte(), r.ReadSingle());
    }
}
