using UnityEngine;

namespace BoxingGame
{
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig), typeof(Rigidbody), typeof(CharacterCombatController))]
    public sealed class BoxerStun : MonoBehaviour
    {
        private readonly StunTimer timer = new StunTimer();
        private Rigidbody body;
        private BoxerRig rig;
        private CharacterCombatController combat;
        private RigidbodyConstraints originalConstraints;
        private bool presentationReplica;

        public bool IsStunned { get; private set; }
        public double EndsAtSimulationTime => timer.EndTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            rig = GetComponent<BoxerRig>();
            combat = GetComponent<CharacterCombatController>();
        }

        internal bool TryApply()
        {
            if (presentationReplica || !isActiveAndEnabled || IsStunned ||
                !timer.TryApply(Time.fixedTimeAsDouble, rig.Configuration.Stun.DurationSeconds))
                return false;

            IsStunned = true;
            originalConstraints = body.constraints;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.constraints = RigidbodyConstraints.FreezeAll;
            combat.StopCombat();
            return true;
        }

        internal void PresentReplica(float seconds)
        {
            presentationReplica = true;
            IsStunned = seconds > 0f;
        }

        private void FixedUpdate()
        {
            if (!presentationReplica && IsStunned && !timer.IsActive(Time.fixedTimeAsDouble))
                Clear();
        }

        internal void Clear()
        {
            timer.Clear();
            if (!IsStunned)
                return;

            IsStunned = false;
            if (!presentationReplica)
                body.constraints = originalConstraints;
        }

        private void OnDisable() => Clear();
    }
}
