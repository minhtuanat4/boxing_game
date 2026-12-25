using System;
using UnityEngine;

namespace BoxingGame
{
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class AIBoxerController : MonoBehaviour, IBoxerInputSource, IPunchInputSource
    {
        private MatchManager match;
        private BoxerMovement movement;
        private CharacterCombatController combat;
        private BoxerStun stun;
        private Transform opponent;
        private BoxingRingDimensions ring;
        private AIBoxerBrain brain;
        private Vector2 movementIntent;
        private PunchHand? held;

        public AIBoxerState State => brain?.State ?? AIBoxerState.Idle;
        public AIDifficultyConfig Difficulty { get; private set; }
        public bool IsConfigured => brain != null;

        public event Action<PunchHand, PunchInputTransition> PunchInputChanged;

        internal void Configure(MatchManager authority, BoxerMovement boxer, Transform target,
            BoxingRingDimensions boxingRing, AIDifficultyConfig difficulty)
        {
            match = authority;
            movement = boxer;
            opponent = target;
            ring = boxingRing;
            Difficulty = difficulty;
            combat = boxer.GetComponent<CharacterCombatController>();
            stun = boxer.GetComponent<BoxerStun>();
            brain = new AIBoxerBrain(difficulty.Tuning);
            movement.SetInputSource(this);
            combat.SetInputSource(this);
        }

        public BoxerInput ReadInput() => new BoxerInput(movementIntent, held switch
        {
            PunchHand.Left => HeldPunches.Left,
            PunchHand.Right => HeldPunches.Right,
            _ => HeldPunches.None
        });

        private void FixedUpdate()
        {
            if (brain == null)
                return;

            Vector3 separation = opponent.position - movement.transform.position;
            separation.y = 0f;
            bool playing = match.OwnsMatchSimulation && match.State == MatchState.Playing;
            var frame = new AIBoxerObservation(playing, stun.IsStunned, combat.Attack.HasValue, separation.magnitude,
                combat.LeftHandPhase, combat.RightHandPhase);
            AIBoxerCommand command = brain.Step(Time.fixedDeltaTime, frame);
            if (!playing || stun.IsStunned)
            {
                ResetInput();
                return;
            }

            movementIntent = StayInside(new Vector2(command.Strafe, command.Forward), separation);
            if (held != command.Hold)
            {
                if (held is PunchHand previous)
                    PunchInputChanged?.Invoke(previous, PunchInputTransition.Up);
                held = command.Hold;
                if (held is PunchHand next)
                    PunchInputChanged?.Invoke(next, PunchInputTransition.Down);
            }
        }

        private Vector2 StayInside(Vector2 intent, Vector3 separation)
        {
            if (!ring || intent.sqrMagnitude < 0.0001f || separation.sqrMagnitude < 0.0001f)
                return intent;

            Vector3 ahead = separation.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            Vector3 world = right * intent.x + ahead * intent.y;
            Transform space = ring.transform;
            Vector3 localPosition = space.InverseTransformPoint(movement.transform.position);
            Vector3 localIntent = space.InverseTransformDirection(world);
            const float start = 2.18f;
            const float stop = 2.58f;
            if (localPosition.x * localIntent.x > 0f)
                localIntent.x *= 1f - Mathf.InverseLerp(start, stop, Mathf.Abs(localPosition.x));
            if (localPosition.z * localIntent.z > 0f)
                localIntent.z *= 1f - Mathf.InverseLerp(start, stop, Mathf.Abs(localPosition.z));
            world = space.TransformDirection(localIntent);
            return new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, ahead));
        }

        private void ResetInput()
        {
            movementIntent = Vector2.zero;
            if (held is PunchHand hand)
                PunchInputChanged?.Invoke(hand, PunchInputTransition.Reset);
            held = null;
        }

        private void OnDisable() => ResetInput();
    }
}
