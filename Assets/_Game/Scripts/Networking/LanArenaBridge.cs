using System.IO;
using UnityEngine;

namespace BoxingGame
{
    [DefaultExecutionOrder(-30)]
    public sealed class LanArenaBridge : MonoBehaviour
    {
        private LanSession session;
        private MatchManager match;
        private ArenaCombatSession combatSession;
        private BoxerMovement red, blue;
        private BoxerRig redRig, blueRig;
        private CharacterCombatController redCombat, blueCombat;
        private BoxerStun redStun, blueStun;
        private KeyboardBoxerInput keyboard;
        private readonly LanRemoteInput remote = new LanRemoteInput();
        private readonly LanInputOrder snapshots = new LanInputOrder();
        private uint movementSequence, punchSequence, snapshotSequence, roundEpoch;
        private ulong redHit, blueHit;
        private double nextSend;
        private float snapshotInterval;
        private bool hasFrames;
        private bool bound;
        private bool ended;
        private LanFighterFrame redFrame, blueFrame;
        private uint? pendingRematchEpoch;

        internal void Bind(LanSession connection, BoxerMovement first, BoxerMovement second, KeyboardBoxerInput localKeyboard)
        {
            session = connection;
            match = GetComponent<MatchManager>();
            combatSession = GetComponent<ArenaCombatSession>();
            red = first;
            blue = second;
            redRig = red.GetComponent<BoxerRig>();
            blueRig = blue.GetComponent<BoxerRig>();
            redCombat = first.GetComponent<CharacterCombatController>();
            blueCombat = second.GetComponent<CharacterCombatController>();
            redStun = first.GetComponent<BoxerStun>();
            blueStun = second.GetComponent<BoxerStun>();
            keyboard = localKeyboard;
            snapshotInterval = 1f / session.SnapshotRate;
            bound = true;

            if (session.IsHost)
            {
                red.SetInputSource(keyboard);
                redCombat.SetInputSource(keyboard);
                blue.SetInputSource(remote);
                blueCombat.SetInputSource(remote);
                match.StateChanged += OnHostMatchState;
                combatSession.HitConfirmed += OnHostHit;
            }
            else
            {
                redCombat.EnablePresentationReplica();
                blueCombat.EnablePresentationReplica();
                keyboard.PunchInputChanged += OnLocalPunch;
            }

            session.Attach(this);
        }

        internal bool TryStartHostMatch() => session.IsHost && match.TryStartMatch();

        internal void RequestRematch()
        {
            if (session.IsHost)
                match.TryStartMatch();
            else if (hasFrames && match.State == MatchState.MatchEnded)
                session.SendToHost(LanProtocol.Encode(LanMessage.Rematch, w => w.Write(roundEpoch)), true);
        }

        private void FixedUpdate()
        {
            if (bound && !ended && session.IsHost)
            {
                if (pendingRematchEpoch == roundEpoch && match.State == MatchState.MatchEnded)
                    match.TryStartMatch();

                pendingRematchEpoch = null;
                if (match.State == MatchState.Playing)
                    remote.Drain();
            }
        }

        private void Update()
        {
            if (!bound || ended || session.IsHost || !hasFrames)
                return;

            Present(red, redCombat, redStun, redFrame, false);
            Present(blue, blueCombat, blueStun, blueFrame, true);
            double now = Time.unscaledTimeAsDouble;
            if (match.State == MatchState.Playing && now >= nextSend)
            {
                nextSend = now + snapshotInterval;
                Vector2 move = Application.isFocused ? keyboard.ReadInput().Movement : Vector2.zero;
                session.SendToHost(LanProtocol.Encode(LanMessage.Move, w =>
                {
                    w.Write(roundEpoch);
                    w.Write(++movementSequence);
                    w.Write(move.x);
                    w.Write(move.y);
                }), false);
            }
        }

        private void LateUpdate()
        {
            double now = Time.unscaledTimeAsDouble;
            if (!bound || ended || !session.IsHost || !session.BothReady || now < nextSend)
                return;

            nextSend = now + snapshotInterval;
            LanFighterFrame first = Capture(red, redCombat, redStun);
            LanFighterFrame second = Capture(blue, blueCombat, blueStun);
            LanMatchFrame state = new LanMatchFrame(match.State, (float)match.TimeRemaining, match.RoundNumber,
                match.RoundCount, match.Scores, match.RoundResult, match.Result);
            session.SendToOpponent(LanProtocol.Encode(LanMessage.State, w =>
            {
                w.Write(++snapshotSequence);
                w.Write(roundEpoch);
                state.Write(w);
                first.Write(w);
                second.Write(w);
            }), false);
        }

        private void OnHostMatchState(MatchState state)
        {
            if (state == MatchState.Countdown)
                roundEpoch++;
            remote.ResetInput();
            nextSend = 0d;
        }

        private void OnLocalPunch(PunchHand hand, PunchInputTransition transition)
        {
            if (ended || !hasFrames || match.State != MatchState.Playing)
                return;

            session.SendToHost(LanProtocol.Encode(LanMessage.Punch, w =>
            {
                w.Write(roundEpoch);
                w.Write(++punchSequence);
                w.Write((byte)hand);
                w.Write((byte)transition);
            }), true);
        }

        internal void ReceiveClient(LanMessage message, BinaryReader r)
        {
            if (ended)
                return;
            // The connection identifies Blue. Clients never supply fighter IDs, time, positions or scores.
            int length = (int)r.BaseStream.Length;
            if (message == LanMessage.Rematch && length == 5)
            {
                pendingRematchEpoch = r.ReadUInt32();
                return;
            }
            if (match.State != MatchState.Playing)
                return;

            if (message == LanMessage.Move && length == 17 && r.ReadUInt32() == roundEpoch)
            {
                uint order = r.ReadUInt32();
                if (LanProtocol.TryMovement(r.ReadSingle(), r.ReadSingle(), out Vector2 move))
                    remote.SubmitMovement(order, move);
            }
            else if (message == LanMessage.Punch && length == 11 && r.ReadUInt32() == roundEpoch)
            {
                uint order = r.ReadUInt32();
                var hand = (PunchHand)r.ReadByte();
                var transition = (PunchInputTransition)r.ReadByte();
                if ((byte)hand <= (byte)PunchHand.Right && (byte)transition <= (byte)PunchInputTransition.Reset &&
                    !remote.SubmitPunch(order, hand, transition))
                    session.Leave();
            }
        }

        internal bool ReceiveHost(LanMessage message, BinaryReader r)
        {
            if (ended)
                return false;
            if (message == LanMessage.State)
            {
                uint sequence = r.ReadUInt32();
                uint epoch = r.ReadUInt32();
                LanMatchFrame display = LanMatchFrame.Read(r);
                LanFighterFrame first = LanFighterFrame.Read(r);
                LanFighterFrame second = LanFighterFrame.Read(r);
                if (r.BaseStream.Position != r.BaseStream.Length || !display.IsValid || !first.IsValid ||
                    !second.IsValid || !snapshots.Accept(sequence))
                    return false;

                bool snap = !hasFrames || roundEpoch != epoch;
                roundEpoch = epoch;
                redFrame = first;
                blueFrame = second;
                hasFrames = true;
                match.PresentReplica(display);
                if (snap)
                {
                    red.transform.SetPositionAndRotation(first.Position, first.Rotation);
                    blue.transform.SetPositionAndRotation(second.Position, second.Rotation);
                }
                return true;
            }
            if (message == LanMessage.Hit && hasFrames)
                ReceiveHit(r);
            return false;
        }

        private void OnHostHit(ConfirmedBoxingHit hit)
        {
            session.SendToOpponent(LanProtocol.Encode(LanMessage.Hit, w =>
            {
                w.Write(roundEpoch);
                w.Write(hit.Attacker.transform == red.transform);
                LanProtocol.Write(w, hit.Attack);
                LanProtocol.Write(w, hit.Point);
                w.Write(hit.AttackerScore);
            }), true);
        }

        private void ReceiveHit(BinaryReader r)
        {
            if (r.ReadUInt32() != roundEpoch)
                return;

            bool first = r.ReadBoolean();
            PunchAttack attack = LanProtocol.ReadAttack(r);
            Vector3 point = LanProtocol.ReadVector(r);
            int score = r.ReadInt32();
            ref ulong last = ref (first ? ref redHit : ref blueHit);
            if (attack.Id <= last || !LanProtocol.IsAttack(attack) || !LanProtocol.IsFinite(point) ||
                score < 0 || r.BaseStream.Position != r.BaseStream.Length)
                return;

            last = attack.Id;
            combatSession.PresentReplicaHit(new ConfirmedBoxingHit(
                first ? redRig : blueRig, first ? blueRig : redRig,
                attack, point, score));
        }

        private static LanFighterFrame Capture(BoxerMovement motor, CharacterCombatController combat, BoxerStun stun) =>
            new LanFighterFrame(motor.transform.position, motor.transform.rotation, motor.LocalVelocity,
                combat.Attack, combat.Phase, combat.PhaseProgress, combat.GetChargeProgress(PunchHand.Left),
                combat.GetChargeProgress(PunchHand.Right), stun.IsStunned
                    ? (float)System.Math.Max(0d, stun.EndsAtSimulationTime - Time.fixedTimeAsDouble) : 0f);

        private void Present(BoxerMovement motor, CharacterCombatController combat, BoxerStun stun,
            LanFighterFrame frame, bool local)
        {
            float blend = 1f - Mathf.Exp(-(local ? 24f : 16f) * Time.unscaledDeltaTime);
            Transform fighter = motor.transform;
            fighter.SetPositionAndRotation(Vector3.Lerp(fighter.position, frame.Position, blend),
                Quaternion.Slerp(fighter.rotation, frame.Rotation, blend));

            Vector3 velocity = frame.LocalVelocity;
            // Predict only local footwork, never position, hits, or charge eligibility.
            if (local && match.State == MatchState.Playing && frame.StunSeconds <= 0f)
            {
                Vector2 move = Application.isFocused ? keyboard.ReadInput().Movement : Vector2.zero;
                float speed = blueRig.Configuration.Movement.Speed;
                velocity = Vector3.Lerp(velocity, new Vector3(move.x, 0f, move.y) * speed, 0.55f);
            }
            motor.PresentReplicaVelocity(velocity);
            combat.PresentReplica(frame);
            stun.PresentReplica(frame.StunSeconds);
        }

        internal void EndConnection()
        {
            if (ended)
                return;
            ended = true;
            if (session.IsHost)
            {
                remote.ResetInput();
                match.ResetForDisconnect();
                red.SetInputSource(null);
                redCombat.SetInputSource(null);
                blue.SetInputSource(null);
                blueCombat.SetInputSource(null);
            }
            else
            {
                redCombat.ClearPresentationReplica();
                blueCombat.ClearPresentationReplica();
                redStun.PresentReplica(0f);
                blueStun.PresentReplica(0f);
            }
        }

        private void OnDestroy()
        {
            if (!bound)
                return;
            if (session && session.IsHost)
            {
                match.StateChanged -= OnHostMatchState;
                combatSession.HitConfirmed -= OnHostHit;
            }
            keyboard.PunchInputChanged -= OnLocalPunch;
        }
    }
}
