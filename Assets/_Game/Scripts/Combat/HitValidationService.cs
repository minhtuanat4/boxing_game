using System.Collections.Generic;

namespace BoxingGame
{
    // Keep this on the simulation owner. Sequence numbers come from the authoritative timeline.
    public sealed class HitValidationService
    {
        private sealed class AttackWindow
        {
            public PunchAttack Attack;
            public bool Open;
            public bool Consumed;
        }

        private readonly Dictionary<int, AttackWindow> windows;

        public HitValidationService(int firstFighter, int secondFighter)
        {
            windows = new Dictionary<int, AttackWindow>
            {
                { firstFighter, new AttackWindow() },
                { secondFighter, new AttackWindow() }
            };
        }

        public bool OpenAttack(MatchState match, int attacker, PunchAttack attack)
        {
            if (match != MatchState.Playing || attack.Id == 0 ||
                !windows.TryGetValue(attacker, out AttackWindow window) || window.Open || attack.Id <= window.Attack.Id)
                return false;

            window.Attack = attack;
            window.Open = true;
            window.Consumed = false;
            return true;
        }

        public void CloseAttack(int attacker, PunchAttack attack)
        {
            if (windows.TryGetValue(attacker, out AttackWindow window) && Matches(window, attack))
                window.Open = false;
        }

        public bool TryAccept(MatchState match, int attacker, int target, PunchAttack attack, bool hitboxActive)
        {
            if (match != MatchState.Playing || !hitboxActive || attacker == target || attack.Id == 0 ||
                !windows.ContainsKey(target) || !windows.TryGetValue(attacker, out AttackWindow window) ||
                !window.Open || window.Consumed || !Matches(window, attack))
                return false;

            window.Consumed = true;
            return true;
        }

        private static bool Matches(AttackWindow window, PunchAttack attack) =>
            window.Attack.Id == attack.Id && window.Attack.Hand == attack.Hand && window.Attack.Kind == attack.Kind;
    }
}
