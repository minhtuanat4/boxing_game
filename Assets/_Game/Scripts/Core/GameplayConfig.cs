using UnityEngine;

namespace BoxingGame
{
    public sealed class GameplayConfig : ScriptableObject
    {
        [field: SerializeField] public MovementConfig Movement { get; private set; }
        [field: SerializeField] public CombatConfig Combat { get; private set; }
        [field: SerializeField] public ScoringConfig Scoring { get; private set; }
        [field: SerializeField] public StunConfig Stun { get; private set; }
        [field: SerializeField] public MatchRulesConfig MatchRules { get; private set; }
        [field: SerializeField] public AIDifficultyConfig Easy { get; private set; }
        [field: SerializeField] public AIDifficultyConfig Normal { get; private set; }
        [field: SerializeField] public AIDifficultyConfig Hard { get; private set; }
        [field: SerializeField] public NetworkingConfig Networking { get; private set; }
    }
}
