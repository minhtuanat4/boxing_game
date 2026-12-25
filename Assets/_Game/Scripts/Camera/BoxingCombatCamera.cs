using UnityEngine;

namespace BoxingGame
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public sealed class BoxingCombatCamera : MonoBehaviour
    {
        [SerializeField, Range(15f, 65f)] private float elevation = 35f;
        [SerializeField, Min(1f)] private float distance = 5f;
        [SerializeField, Range(30f, 90f)] private float fieldOfView = 55f;
        [SerializeField, Min(0.01f)] private float followTime = 0.13f;
        [SerializeField, Min(0.01f)] private float turnTime = 0.18f;
        [SerializeField, Min(0f)] private float wideFightPullback = 1.1f;
        [SerializeField] private LayerMask obstructionLayers = 1 << 14;
        [SerializeField, Min(0.05f)] private float obstructionRadius = 0.24f;

        private Camera view;
        private AudioListener listener;
        private Transform localTarget;
        private Transform opponentTarget;
        private Vector3 pivot;
        private Vector3 pivotVelocity;
        private float heading;
        private float headingVelocity;
        private float visibleDistance;
        private bool snap;

        private void Awake()
        {
            view = GetComponent<Camera>();
            listener = GetComponent<AudioListener>();
            SetLocalTargets(null, null);
        }

        // A local session assigns its own target pair. Remote network proxies do not enable a view.
        public void SetLocalTargets(Transform local, Transform opponent)
        {
            localTarget = local;
            opponentTarget = opponent;
            view.enabled = local;
            listener.enabled = local;
            view.fieldOfView = fieldOfView;
            snap = true;
        }

        private void LateUpdate()
        {
            if (!localTarget)
            {
                if (view.enabled)
                    SetLocalTargets(null, null);
                return;
            }

            Vector3 localPosition = localTarget.position;
            Vector3 separation = opponentTarget ? opponentTarget.position - localPosition : Vector3.zero;
            separation.y = 0f;
            float spacing = separation.magnitude;
            Vector3 facing = spacing > 0.05f ? separation / spacing : localTarget.forward;
            float dt = Time.deltaTime;
            float blend = Mathf.InverseLerp(1.25f, 5f, spacing);
            float closeOffset = Mathf.Lerp(38f, 0f, Mathf.InverseLerp(0.8f, 3f, spacing));
            float targetHeading = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg + closeOffset;

            bool firstFrame = snap;
            if (firstFrame)
            {
                pivot = localPosition;
                pivotVelocity = Vector3.zero;
                heading = targetHeading;
                headingVelocity = 0f;
                visibleDistance = distance;
                snap = false;
            }
            else
            {
                pivot = Vector3.SmoothDamp(pivot, localPosition, ref pivotVelocity, followTime, Mathf.Infinity, dt);
                heading = Mathf.SmoothDampAngle(heading, targetHeading, ref headingVelocity, turnTime, Mathf.Infinity, dt);
            }

            Vector3 boom = Quaternion.Euler(elevation, heading, 0f) * Vector3.back;
            float requestedDistance = distance + blend * wideFightPullback;
            if (Physics.SphereCast(pivot, obstructionRadius, boom, out RaycastHit obstacle, requestedDistance,
                obstructionLayers, QueryTriggerInteraction.Ignore))
                requestedDistance = Mathf.Max(0.25f, obstacle.distance - 0.06f);

            // Contract immediately at an obstruction and ease the camera back out after clearing it.
            visibleDistance = Mathf.Min(requestedDistance,
                Mathf.Lerp(visibleDistance, requestedDistance, 1f - Mathf.Exp(-7f * dt)));
            Vector3 position = pivot + boom * visibleDistance;
            float lead = Mathf.Min(spacing * 0.48f, visibleDistance * 0.40f);
            Vector3 lookAt = pivot + facing * lead - Vector3.up * 0.22f;
            Quaternion rotation = Quaternion.LookRotation(lookAt - position, Vector3.up);
            if (!firstFrame)
                rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-dt / turnTime));
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
