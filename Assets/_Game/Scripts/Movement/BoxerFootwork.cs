using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig), typeof(BoxerMovement))]
    public sealed class BoxerFootwork : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float stride = 0.17f;
        [SerializeField, Min(0f)] private float lift = 0.085f;
        [SerializeField, Min(0.01f)] private float cyclesPerSecond = 2.4f;
        private BoxerMovement movement;
        private BoxerRig rig;
        private Leg left;
        private Leg right;
        private Vector3 gait;
        private float phase;

        private void Awake()
        {
            movement = GetComponent<BoxerMovement>();
            rig = GetComponent<BoxerRig>();
        }

        private void OnEnable()
        {
            left = new Leg(transform, rig.LeftLeg);
            right = new Leg(transform, rig.RightLeg);
            gait = Vector3.zero;
            phase = Mathf.PI * 0.5f;
        }

        private void LateUpdate()
        {
            Vector3 desired = movement.LocalVelocity / rig.Configuration.Movement.Speed;
            desired.y = 0f;
            gait = Vector3.Lerp(gait, Vector3.ClampMagnitude(desired, 1f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            float amount = gait.magnitude;
            phase = Mathf.Repeat(phase + 2f * Mathf.PI * cyclesPerSecond * amount * Time.deltaTime, 2f * Mathf.PI);

            left.Pose(transform, FootOffset(phase, amount));
            right.Pose(transform, FootOffset(phase + Mathf.PI, amount));
        }

        private Vector3 FootOffset(float cycle, float amount)
        {
            Vector3 offset = gait * (stride * Mathf.Cos(cycle));
            offset.y = lift * amount * Mathf.Max(0f, -Mathf.Sin(cycle));
            return offset;
        }

        private void OnDisable()
        {
            left?.Restore();
            right?.Restore();
        }

        private sealed class Leg
        {
            private readonly BoxerRig.Limb joints;
            private readonly Vector3 footPosition;
            private readonly Quaternion footRotation;
            private readonly Quaternion upperRotation;
            private readonly Quaternion lowerRotation;
            private readonly Quaternion ankleRotation;
            private readonly Vector3 bendDirection;
            private readonly float upperLength;
            private readonly float lowerLength;

            public Leg(Transform rigRoot, BoxerRig.Limb limb)
            {
                joints = limb;
                footPosition = rigRoot.InverseTransformPoint(limb.End.position);
                footRotation = Quaternion.Inverse(rigRoot.rotation) * limb.End.rotation;
                upperRotation = limb.Upper.localRotation;
                lowerRotation = limb.Lower.localRotation;
                ankleRotation = limb.End.localRotation;
                Vector3 leg = limb.End.position - limb.Upper.position;
                Vector3 knee = limb.Lower.position - limb.Upper.position;
                bendDirection = rigRoot.InverseTransformDirection(Vector3.ProjectOnPlane(knee, leg).normalized);
                upperLength = knee.magnitude;
                lowerLength = Vector3.Distance(limb.Lower.position, limb.End.position);
            }

            public void Pose(Transform root, Vector3 offset)
            {
                Vector3 hip = joints.Upper.position;
                Vector3 toFoot = root.TransformPoint(footPosition + offset) - hip;
                float distance = Mathf.Clamp(toFoot.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f,
                    upperLength + lowerLength - 0.001f);
                Vector3 axis = toFoot.normalized;
                Vector3 pole = Vector3.ProjectOnPlane(root.TransformDirection(bendDirection), axis).normalized;
                float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
                float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                Vector3 knee = hip + axis * along + pole * height;
                Vector3 foot = hip + axis * distance;

                joints.Upper.localRotation = upperRotation;
                joints.Upper.rotation = Quaternion.FromToRotation(joints.Lower.position - hip, knee - hip) * joints.Upper.rotation;
                joints.Lower.localRotation = lowerRotation;
                joints.Lower.rotation = Quaternion.FromToRotation(joints.End.position - joints.Lower.position,
                    foot - joints.Lower.position) * joints.Lower.rotation;
                joints.End.rotation = root.rotation * footRotation;
            }

            public void Restore()
            {
                joints.Upper.localRotation = upperRotation;
                joints.Lower.localRotation = lowerRotation;
                joints.End.localRotation = ankleRotation;
            }
        }
    }
}
