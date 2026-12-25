using System;

namespace BoxingGame
{
    public interface IPunchInputSource
    {
        event Action<PunchHand, PunchInputTransition> PunchInputChanged;
    }
}
