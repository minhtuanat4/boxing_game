using System;
using System.Threading;

namespace BoxingGame
{
    public enum PunchHand : byte { Left, Right }

    public enum PunchKind : byte { Normal, Special }

    public enum PunchInputTransition : byte { Down, Up, Reset }

    public enum PunchPhase : byte
    {
        Idle, Held, Windup, Extension, Active, Retraction, Recovery, Cooldown, Ready
    }

    public readonly struct PunchAttack
    {
        public ulong Id { get; }
        public PunchHand Hand { get; }
        public PunchKind Kind { get; }
        public float ReleasedCharge { get; }

        internal PunchAttack(ulong id, PunchHand hand, PunchKind kind, float charge)
        {
            Id = id;
            Hand = hand;
            Kind = kind;
            ReleasedCharge = charge;
        }
    }

    public readonly struct PunchTimings
    {
        public float Windup { get; }
        public float Extension { get; }
        public float Active { get; }
        public float Retraction { get; }
        public float Recovery { get; }
        public float LeftCooldown { get; }
        public float RightCooldown { get; }

        public float Duration => Windup + Extension + Active + Retraction + Recovery;

        public PunchTimings(float windup, float extension, float active, float retraction, float recovery,
            float leftCooldown, float rightCooldown)
        {
            Windup = Math.Max(0.01f, windup);
            Extension = Math.Max(0.01f, extension);
            Active = Math.Max(0.01f, active);
            Retraction = Math.Max(0.01f, retraction);
            Recovery = Math.Max(0.01f, recovery);
            LeftCooldown = Math.Max(0f, leftCooldown);
            RightCooldown = Math.Max(0f, rightCooldown);
        }
    }

    // Simulation state shared by player input, AI intent, and future authoritative command streams.
    public sealed class PunchTimeline
    {
        private static long nextAttackId;
        private readonly PunchTimings normal;
        private readonly PunchTimings special;
        private readonly double chargeSeconds;
        private readonly double?[] heldSince = new double?[2];
        private const double TickPrecision = 0.000001d;
        private readonly double[] readyAt = new double[2];
        private double time;
        private double phaseEndsAt;
        private double phaseDuration;

        public PunchAttack? Attack { get; private set; }
        public PunchPhase Phase { get; private set; }
        public double PhaseProgress => Attack.HasValue
            ? Math.Clamp(1d - (phaseEndsAt - time) / phaseDuration, 0d, 1d)
            : 0d;

        public event Action<PunchAttack, bool> HitWindowChanged;
        public event Action<PunchAttack> ActivePunchSampled;

        public PunchTimeline(PunchTimings normal, PunchTimings special, float chargeSeconds)
        {
            this.normal = normal;
            this.special = special;
            this.chargeSeconds = Math.Max(0.01d, chargeSeconds);
        }

        public bool IsReady(PunchHand hand) =>
            heldSince[(int)hand] is double start && time - start + TickPrecision >= chargeSeconds;

        public double ChargeProgress(PunchHand hand)
        {
            if (heldSince[(int)hand] is not double start)
                return 0d;

            return IsReady(hand) ? 1d : Math.Clamp((time - start) / chargeSeconds, 0d, 1d);
        }

        public PunchPhase GetHandPhase(PunchHand hand)
        {
            if (Attack is PunchAttack attack && attack.Hand == hand)
                return Phase;

            int index = (int)hand;
            if (heldSince[index].HasValue)
                return IsReady(hand) ? PunchPhase.Ready : PunchPhase.Held;

            return time < readyAt[index] ? PunchPhase.Cooldown : PunchPhase.Idle;
        }

        public void ApplyInput(PunchHand hand, PunchInputTransition transition)
        {
            if (transition == PunchInputTransition.Reset)
            {
                heldSince[0] = heldSince[1] = null;
                return;
            }

            int index = (int)hand;
            if (transition == PunchInputTransition.Down)
            {
                heldSince[index] ??= time;
                return;
            }

            if (transition != PunchInputTransition.Up || !heldSince[index].HasValue)
                return;

            float charge = (float)ChargeProgress(hand);
            PunchKind kind = IsReady(hand) ? PunchKind.Special : PunchKind.Normal;
            heldSince[index] = null;
            if (Attack.HasValue || time < readyAt[index])
                return;

            Attack = new PunchAttack((ulong)Interlocked.Increment(ref nextAttackId), hand, kind, charge);
            Enter(PunchPhase.Windup, Timings(kind).Windup);
        }

        public void Advance(double delta)
        {
            double targetTime = time + Math.Max(0d, delta);
            while (Attack is PunchAttack attack && targetTime >= phaseEndsAt)
            {
                bool sampleBoundary = Phase == PunchPhase.Active && time < phaseEndsAt;
                time = phaseEndsAt;
                if (sampleBoundary)
                    ActivePunchSampled?.Invoke(attack);

                // Event listeners can disable the controller and clear the timeline.
                if (!Attack.HasValue)
                    break;

                PunchTimings settings = Timings(attack.Kind);
                switch (Phase)
                {
                    case PunchPhase.Windup:
                        Enter(PunchPhase.Extension, settings.Extension);
                        break;
                    case PunchPhase.Extension:
                        Enter(PunchPhase.Active, settings.Active);
                        HitWindowChanged?.Invoke(attack, true);
                        break;
                    case PunchPhase.Active:
                        Enter(PunchPhase.Retraction, settings.Retraction);
                        HitWindowChanged?.Invoke(attack, false);
                        break;
                    case PunchPhase.Retraction:
                        Enter(PunchPhase.Recovery, settings.Recovery);
                        break;
                    case PunchPhase.Recovery:
                        readyAt[(int)attack.Hand] = time +
                            (attack.Hand == PunchHand.Left ? settings.LeftCooldown : settings.RightCooldown);
                        Attack = null;
                        Phase = PunchPhase.Idle;
                        break;
                }
            }

            bool sampleInterior = Phase == PunchPhase.Active && targetTime > time;
            time = targetTime;
            if (sampleInterior && Attack is PunchAttack active)
                ActivePunchSampled?.Invoke(active);
        }

        public void Stop()
        {
            PunchAttack? closingAttack = Phase == PunchPhase.Active ? Attack : null;
            Attack = null;
            Phase = PunchPhase.Idle;
            heldSince[0] = heldSince[1] = null;
            readyAt[0] = readyAt[1] = 0d;
            if (closingAttack is PunchAttack attack)
                HitWindowChanged?.Invoke(attack, false);
        }

        private PunchTimings Timings(PunchKind kind) => kind == PunchKind.Special ? special : normal;

        private void Enter(PunchPhase phase, float duration)
        {
            Phase = phase;
            phaseDuration = duration;
            phaseEndsAt = time + duration;
        }
    }
}
