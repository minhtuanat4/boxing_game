using UnityEngine;

namespace BoxingGame
{
    [CreateAssetMenu(menuName = "Boxing Game/Combat")]
    public sealed class CombatConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float chargeSeconds = 3f;
        [SerializeField, Min(0.01f)] private float leftCooldown = 0.24f;
        [SerializeField, Min(0.01f)] private float rightCooldown = 0.24f;
        [SerializeField, Min(0.01f)] private float normalWindup = 0.06f;
        [SerializeField, Min(0.01f)] private float normalExtension = 0.05f;
        [SerializeField, Min(0.01f)] private float normalActive = 0.06f;
        [SerializeField, Min(0.01f)] private float normalRecovery = 0.07f;
        [SerializeField, Min(0.01f)] private float normalRetraction = 0.09f;
        [SerializeField, Min(0.01f)] private float specialWindup = 0.2f;
        [SerializeField, Min(0.01f)] private float specialActive = 0.12f;
        [SerializeField, Min(0.01f)] private float specialRecovery = 0.48f;

        [SerializeField, Min(0.01f)] private float specialExtension = 0.085f;
        [SerializeField, Min(0.01f)] private float specialRetraction = 0.16f;
        [SerializeField, Min(0f)] private float specialCooldown = 0.45f;

        public float ChargeSeconds => chargeSeconds;
        public float LeftCooldown => leftCooldown;
        public float RightCooldown => rightCooldown;
        public PunchTimings NormalPunch =>
            new PunchTimings(normalWindup, normalExtension, normalActive, normalRetraction, normalRecovery,
                leftCooldown, rightCooldown);

        public PunchTimings SpecialPunch =>
            new PunchTimings(specialWindup, specialExtension, specialActive, specialRetraction, specialRecovery,
                specialCooldown, specialCooldown);

        public float NormalWindup => normalWindup;
        public float NormalActive => normalActive;
        public float NormalRecovery => normalRecovery;
        public float SpecialWindup => specialWindup;
        public float SpecialActive => specialActive;
        public float SpecialRecovery => specialRecovery;
    }
}
