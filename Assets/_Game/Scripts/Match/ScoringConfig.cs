using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/Scoring")]
    public sealed class ScoringConfig : ScriptableObject
    {
        [SerializeField, Min(0)] private int normalPoints = 1;
        [SerializeField, Min(0)] private int specialPoints = 3;

        public int NormalPoints => normalPoints;
        public int SpecialPoints => specialPoints;
    }
}
