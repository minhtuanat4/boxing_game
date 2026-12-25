using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/AIDifficulty")]
    public sealed class AIDifficultyConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float reactionSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float attackIntervalSeconds = 0.9f;
        [SerializeField, Min(0.01f)] private float preferredDistance = 1.12f;
        [SerializeField, Range(0f, 1f)] private float retreatProbability = 0.25f;
        [SerializeField, Range(0f, 1f)] private float specialProbability = 0.15f;

        [SerializeField, Min(0.1f)] private float attackRange = 1.27f;
        [SerializeField, Range(0.1f, 1f)] private float approachSpeed = 0.88f;
        [SerializeField, Range(0.1f, 1f)] private float strafeSpeed = 0.66f;
        [SerializeField, Range(0f, 1f)] private float circleProbability = 0.44f;

        public AIBoxerTuning Tuning => new AIBoxerTuning(reactionSeconds, attackIntervalSeconds,
            preferredDistance, attackRange, approachSpeed, strafeSpeed, circleProbability, retreatProbability, specialProbability);

        public float ReactionSeconds => reactionSeconds;
        public float AttackIntervalSeconds => attackIntervalSeconds;
        public float PreferredDistance => preferredDistance;
        public float RetreatProbability => retreatProbability;
        public float SpecialProbability => specialProbability;
    }
}
