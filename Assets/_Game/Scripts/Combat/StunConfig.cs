using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/Stun")]
    public sealed class StunConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float durationSeconds = 1.5f;

        public float DurationSeconds => durationSeconds;
    }
}
