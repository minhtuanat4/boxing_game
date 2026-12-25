using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoxingGame
{
    internal sealed class LanRemoteInput : IBoxerInputSource, IPunchInputSource
    {
        private readonly Queue<(PunchHand Hand, PunchInputTransition Transition)> edges = new Queue<(PunchHand, PunchInputTransition)>();
        private readonly LanInputOrder movementOrder = new LanInputOrder();
        private readonly LanInputOrder punchOrder = new LanInputOrder();
        private Vector2 movement;
        private double lastMovement = double.NegativeInfinity;

        public event Action<PunchHand, PunchInputTransition> PunchInputChanged;

        public BoxerInput ReadInput() => new BoxerInput(
            Time.unscaledTimeAsDouble - lastMovement < 0.35d ? movement : Vector2.zero, HeldPunches.None);

        internal void SubmitMovement(uint sequence, Vector2 intent)
        {
            if (!movementOrder.Accept(sequence))
                return;
            movement = intent;
            lastMovement = Time.unscaledTimeAsDouble;
        }

        internal bool SubmitPunch(uint sequence, PunchHand hand, PunchInputTransition transition)
        {
            if (!punchOrder.Accept(sequence))
                return true;
            if (edges.Count >= 12)
                return false;

            edges.Enqueue((hand, transition));
            return true;
        }

        internal void Drain()
        {
            // Preserve fast taps, but process a bounded number of transitions per authoritative tick.
            for (int i = 0; i < 4 && edges.Count > 0; i++)
            {
                var (hand, transition) = edges.Dequeue();
                PunchInputChanged?.Invoke(hand, transition);
            }
        }

        internal void ResetInput()
        {
            movement = Vector2.zero;
            lastMovement = double.NegativeInfinity;
            edges.Clear();
            PunchInputChanged?.Invoke(PunchHand.Left, PunchInputTransition.Reset);
        }
    }
}
