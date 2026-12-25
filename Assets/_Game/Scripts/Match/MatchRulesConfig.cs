using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/MatchRules")]
    public sealed class MatchRulesConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float roundSeconds = 120f;
        [SerializeField, Min(1)] private int roundCount = 1;
        [SerializeField, Min(0.01f)] private float countdownSeconds = 3f;

        [SerializeField, Min(0.01f)] private float roundBreakSeconds = 1.5f;

        public float RoundBreakSeconds => roundBreakSeconds;
        public float RoundSeconds => roundSeconds;
        public int RoundCount => roundCount;
        public float CountdownSeconds => countdownSeconds;
    }
}
