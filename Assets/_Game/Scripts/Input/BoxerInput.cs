using System;
using UnityEngine;

namespace BoxingGame
{
    [Flags]
    public enum HeldPunches : byte
    {
        None = 0,
        Left = 1,
        Right = 2
    }

    // A frame of intent, sampled anew each simulation tick by every input source.
    public readonly struct BoxerInput
    {
        public Vector2 Movement { get; }
        public HeldPunches Punches { get; }

        public BoxerInput(Vector2 movement, HeldPunches punches)
        {
            Movement = Vector2.ClampMagnitude(movement, 1f);
            Punches = punches & (HeldPunches.Left | HeldPunches.Right);
        }
    }

    public interface IBoxerInputSource
    {
        BoxerInput ReadInput();
    }
}
