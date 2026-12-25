using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig), typeof(Rigidbody))]
    public sealed class BoxerMovement : MonoBehaviour
    {
        private BoxerRig rig;
        private BoxerStun stun;
        private Rigidbody body;
        private IBoxerInputSource inputSource;
        private Transform opponent;
        private Vector3 previousPosition;
        private bool matchAllowsMovement = true;
        private CollisionDetectionMode movementCollisionMode;

        public Vector3 LocalVelocity { get; private set; }

        public void SetInputSource(IBoxerInputSource source) => inputSource = source;

        public void SetOpponent(Transform target) => opponent = target;

        internal void PresentReplicaVelocity(Vector3 velocity) => LocalVelocity = velocity;

        internal void SetMatchMovement(bool allowed)
        {
            matchAllowsMovement = allowed;
            if (!body)
                return;

            if (allowed)
            {
                body.isKinematic = false;
                body.collisionDetectionMode = movementCollisionMode;
            }

            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            if (!allowed)
            {
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.isKinematic = true;
            }
            previousPosition = body.position;
            LocalVelocity = Vector3.zero;
        }

        internal void ResetAt(Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            previousPosition = position;
            LocalVelocity = Vector3.zero;
        }

        private void Awake()
        {
            rig = GetComponent<BoxerRig>();
            body = GetComponent<Rigidbody>();
            movementCollisionMode = body.collisionDetectionMode;
            stun = GetComponent<BoxerStun>();
        }

        private void OnEnable()
        {
            previousPosition = body.position;
            LocalVelocity = Vector3.zero;
        }

        private void FixedUpdate()
        {
            if (!matchAllowsMovement)
                return;

            float step = Time.fixedDeltaTime;
            Vector3 position = body.position;
            LocalVelocity = Quaternion.Inverse(body.rotation) * ((position - previousPosition) / step);
            previousPosition = position;

            if (stun && stun.IsStunned)
            {
                LocalVelocity = Vector3.zero;
                return;
            }

            Vector3 forward = body.rotation * Vector3.forward;
            if (opponent)
            {
                Vector3 separation = opponent.position - position;
                separation.y = 0f;
                if (separation.sqrMagnitude > 0.0001f)
                    forward = separation.normalized;
            }

            MovementConfig settings = rig.Configuration.Movement;
            Quaternion facing = Quaternion.LookRotation(forward, Vector3.up);
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, facing, settings.TurnSpeed * step));

            Vector2 command = inputSource?.ReadInput().Movement ?? Vector2.zero;
            Vector3 targetVelocity = facing * new Vector3(command.x, 0f, command.y) * settings.Speed;
            Vector3 velocity = body.linearVelocity;
            velocity.y = 0f;
            float rate = command.sqrMagnitude > 0f ? settings.Acceleration : settings.Deceleration;
            body.linearVelocity = Vector3.MoveTowards(velocity, targetVelocity, rate * step);
            body.angularVelocity = Vector3.zero;
        }
    }
}
