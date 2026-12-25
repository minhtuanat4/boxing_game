using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/Networking")]
    public sealed class NetworkingConfig : ScriptableObject
    {
        [SerializeField, Range(1, 65535)] private int defaultPort = 7777;
        [SerializeField, Min(0.01f)] private float connectionTimeoutSeconds = 10f;
        [SerializeField, Min(1)] private int tickRate = 60;

        public int DefaultPort => defaultPort;
        public float ConnectionTimeoutSeconds => connectionTimeoutSeconds;
        public int TickRate => tickRate;
    }
}
