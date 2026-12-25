using System;

namespace BoxingGame
{
    public enum AIBoxerState : byte
    {
        Idle, ApproachTarget, MaintainDistance, CircleTarget, Retreat,
        NormalAttack, ChargeSpecialAttack, SpecialAttack, Recover, Stunned
    }

    public readonly struct AIBoxerTuning
    {
        public readonly float Reaction, AttackInterval, PreferredDistance, AttackRange, ApproachSpeed,
            StrafeSpeed, CircleProbability, RetreatProbability, SpecialProbability;

        public AIBoxerTuning(float reaction, float attackInterval, float preferredDistance, float attackRange,
            float approachSpeed, float strafeSpeed, float circleProbability, float retreatProbability, float specialProbability)
        {
            Reaction = reaction;
            AttackInterval = attackInterval;
            PreferredDistance = preferredDistance;
            AttackRange = attackRange;
            ApproachSpeed = approachSpeed;
            StrafeSpeed = strafeSpeed;
            CircleProbability = circleProbability;
            RetreatProbability = retreatProbability;
            SpecialProbability = specialProbability;
        }
    }

    public readonly struct AIBoxerObservation
    {
        public readonly bool Playing, Stunned, Attacking;
        public readonly float Distance;
        public readonly PunchPhase Left, Right;

        public AIBoxerObservation(bool playing, bool stunned, bool attacking, float distance, PunchPhase left, PunchPhase right)
        {
            Playing = playing;
            Stunned = stunned;
            Attacking = attacking;
            Distance = distance;
            Left = left;
            Right = right;
        }

        public PunchPhase HandPhase(PunchHand hand) => hand == PunchHand.Left ? Left : Right;
    }

    public readonly struct AIBoxerCommand
    {
        public readonly float Strafe, Forward;
        public readonly PunchHand? Hold;

        public AIBoxerCommand(float strafe, float forward, PunchHand? hold = null)
        {
            Strafe = strafe;
            Forward = forward;
            Hold = hold;
        }
    }

    // The brain chooses intent only. The combat timeline decides when a held hand is ready.
    public sealed class AIBoxerBrain
    {
        private readonly AIBoxerTuning settings;
        private readonly Random random;
        private double time;
        private double decideAt;
        private double nextAttackAt;
        private double releaseAt;
        private PunchHand nextHand;
        private bool released;
        private bool sawAttack;
        private float circleDirection = 1f;

        public AIBoxerState State { get; private set; }

        public AIBoxerBrain(AIBoxerTuning settings, int? seed = null)
        {
            this.settings = settings;
            random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public AIBoxerCommand Step(double delta, AIBoxerObservation fighter)
        {
            time += Math.Max(0d, delta);
            if (!fighter.Playing || fighter.Stunned)
            {
                State = fighter.Playing ? AIBoxerState.Stunned : AIBoxerState.Idle;
                decideAt = time + settings.Reaction;
                nextAttackAt = decideAt;
                if (!fighter.Playing)
                    nextHand = PunchHand.Left;
                released = sawAttack = false;
                return default;
            }

            if (released)
            {
                if (fighter.Attacking)
                {
                    if (!sawAttack)
                    {
                        sawAttack = true;
                        nextHand = nextHand == PunchHand.Left ? PunchHand.Right : PunchHand.Left;
                        nextAttackAt = time + settings.AttackInterval;
                    }
                    return default;
                }

                released = sawAttack = false;
                State = AIBoxerState.Recover;
                decideAt = time + settings.Reaction;
                return default;
            }

            if (fighter.Attacking)
            {
                State = AIBoxerState.Recover;
                return default;
            }

            if (State == AIBoxerState.NormalAttack)
            {
                if (time >= releaseAt)
                    return Release(AIBoxerState.NormalAttack);
                return new AIBoxerCommand(0f, 0f, nextHand);
            }

            if (State == AIBoxerState.ChargeSpecialAttack)
            {
                if (fighter.HandPhase(nextHand) == PunchPhase.Ready && fighter.Distance <= settings.AttackRange)
                    return Release(AIBoxerState.SpecialAttack);

                float advance = fighter.Distance > settings.AttackRange
                    ? Math.Min(settings.ApproachSpeed, 0.58f) : 0f;
                return new AIBoxerCommand(0f, advance, nextHand);
            }

            if (time >= decideAt)
            {
                decideAt = time + settings.Reaction;
                if (fighter.Distance <= settings.AttackRange && time >= nextAttackAt &&
                    fighter.HandPhase(nextHand) == PunchPhase.Idle)
                {
                    State = random.NextDouble() < settings.SpecialProbability
                        ? AIBoxerState.ChargeSpecialAttack : AIBoxerState.NormalAttack;
                    releaseAt = time + Math.Clamp(settings.Reaction * 0.30d, 0.055d, 0.12d);
                    return new AIBoxerCommand(0f, 0f, nextHand);
                }

                double footwork = random.NextDouble();
                if (fighter.Distance > settings.PreferredDistance + 0.13f)
                    State = AIBoxerState.ApproachTarget;
                else if (fighter.Distance < settings.PreferredDistance - 0.24f ||
                    (fighter.Distance < settings.PreferredDistance && footwork < settings.RetreatProbability))
                    State = AIBoxerState.Retreat;
                else if (footwork < settings.CircleProbability)
                {
                    State = AIBoxerState.CircleTarget;
                    if (random.NextDouble() < 0.24d)
                        circleDirection = -circleDirection;
                }
                else
                    State = AIBoxerState.MaintainDistance;
            }

            float correction = Math.Clamp((fighter.Distance - settings.PreferredDistance) * 1.55f, -0.3f, 0.45f);
            return State switch
            {
                AIBoxerState.ApproachTarget => new AIBoxerCommand(0f, settings.ApproachSpeed * Math.Clamp((fighter.Distance - settings.PreferredDistance) * 1.7f, 0f, 1f)),
                AIBoxerState.MaintainDistance => new AIBoxerCommand(0f, correction),
                AIBoxerState.CircleTarget => new AIBoxerCommand(circleDirection * settings.StrafeSpeed, correction),
                AIBoxerState.Retreat => new AIBoxerCommand(circleDirection * settings.StrafeSpeed * 0.46f, -0.48f),
                _ => default
            };
        }

        private AIBoxerCommand Release(AIBoxerState attack)
        {
            State = attack;
            released = true;
            return default;
        }
    }
}
