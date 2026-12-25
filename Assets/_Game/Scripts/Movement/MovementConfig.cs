using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/Movement")]
    public sealed class MovementConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float speed = 3.5f;
        [SerializeField, Min(0.01f)] private float acceleration = 18f;
        [SerializeField, Min(0.01f)] private float deceleration = 22f;
        [SerializeField, Min(0.01f)] private float turnSpeed = 540f;

        public float Speed => speed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float TurnSpeed => turnSpeed;
    }
}
