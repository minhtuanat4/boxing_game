using UnityEngine;

namespace BoxingGame
{
    [DefaultExecutionOrder(30)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig), typeof(CharacterCombatController))]
    public sealed class BoxerPunchPose : MonoBehaviour
    {
        private CharacterCombatController combat;
        private BoxerStun stun;
        private Transform chest;
        private Quaternion chestRestRotation;
        private Arm left;
        private Arm right;
        private bool posed;

        private void Awake()
        {
            BoxerRig rig = GetComponent<BoxerRig>();
            combat = GetComponent<CharacterCombatController>();
            stun = GetComponent<BoxerStun>();
            chest = rig.Chest;
            chestRestRotation = chest.localRotation;
            left = new Arm(chest, rig.LeftArm, 1f);
            right = new Arm(chest, rig.RightArm, -1f);
        }

        private const float ReachAtWindowStart = 0.82f;

        private void LateUpdate() => SampleCurrentPose();

        internal void SampleCurrentPose()
        {
            if (stun && stun.IsStunned)
            {
                posed = true;
                chest.localRotation = chestRestRotation * Quaternion.Euler(11f, 0f, 0f);
                left.Pose(chest, 0.40f, 0f, 0f, false, 0.19f);
                right.Pose(chest, 0.40f, 0f, 0f, false, 0.19f);
                return;
            }

            if (combat.Attack is not PunchAttack attack)
            {
                SampleCharge();
                return;
            }

            bool special = attack.Kind == PunchKind.Special;
            float style = special ? 1.32f : 1f;
            float activeReach = special ? 0.75f : ReachAtWindowStart;
            posed = true;
            float progress = Mathf.SmoothStep(0f, 1f, combat.PhaseProgress);
            Arm arm = attack.Hand == PunchHand.Left ? left : right;
            Arm guard = attack.Hand == PunchHand.Left ? right : left;
            PunchHand guardHand = attack.Hand == PunchHand.Left ? PunchHand.Right : PunchHand.Left;

            // A signed reach drives torso counter-rotation and a two-bone arm solve.
            float draw;
            float reach;
            switch (combat.Phase)
            {
                case PunchPhase.Windup:
                    float releasedDraw = 0.86f * Mathf.SmoothStep(0f, 1f, attack.ReleasedCharge) / style;
                    draw = Mathf.Lerp(releasedDraw, 1f, progress);
                    reach = 0f;
                    break;
                case PunchPhase.Extension:
                    draw = 1f - progress;
                    reach = activeReach * progress;
                    break;
                case PunchPhase.Active:
                    draw = 0f;
                    reach = Mathf.Lerp(activeReach, 1f, progress);
                    break;
                case PunchPhase.Retraction:
                    draw = 0.23f * progress;
                    reach = 1f - progress;
                    break;
                default:
                    draw = 0.23f * (1f - progress);
                    reach = 0f;
                    break;
            }

            float sweep = 4f * draw * reach;
            chest.localRotation = chestRestRotation * Quaternion.Euler(6f * reach - 3f * draw,
                arm.Inward * (32f * reach - 24f * draw) * style, -arm.Inward * (6f * reach + 4f * draw));
            float guardCharge = combat.GetChargeProgress(guardHand);
            if (guardCharge > 0f)
                guard.Pose(chest, ChargeDraw(guardCharge), 0f, 0f, true);
            else
                guard.Restore();
            arm.Pose(chest, draw * style, reach, sweep, special);
        }

        private void SampleCharge()
        {
            float leftCharge = combat.GetChargeProgress(PunchHand.Left);
            float rightCharge = combat.GetChargeProgress(PunchHand.Right);
            if (leftCharge <= 0f && rightCharge <= 0f)
            {
                Restore();
                return;
            }

            posed = true;
            float leftDraw = ChargeDraw(leftCharge);
            float rightDraw = ChargeDraw(rightCharge);
            chest.localRotation = chestRestRotation * Quaternion.Euler(-3f * Mathf.Max(leftCharge, rightCharge),
                24f * (rightCharge - leftCharge), 5f * (rightCharge - leftCharge));
            if (leftCharge > 0f)
                left.Pose(chest, leftDraw, 0f, 0f, true);
            else
                left.Restore();
            if (rightCharge > 0f)
                right.Pose(chest, rightDraw, 0f, 0f, true);
            else
                right.Restore();
        }

        private static float ChargeDraw(float charge)
        {
            float tremor = Mathf.Sin(Time.time * 44f) * 0.065f * Mathf.InverseLerp(0.82f, 1f, charge);
            return 0.86f * Mathf.SmoothStep(0f, 1f, charge) + tremor;
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            if (!posed)
                return;

            posed = false;
            chest.localRotation = chestRestRotation;
            left.Restore();
            right.Restore();
        }

        private sealed class Arm
        {
            private readonly BoxerRig.Limb joints;
            private readonly Vector3 guardPosition;
            private readonly Quaternion guardRotation;
            private readonly Quaternion shoulderRest;
            private readonly Quaternion elbowRest;
            private readonly Quaternion wristRest;
            private readonly Vector3 guardBend;
            private readonly float upperLength;
            private readonly float lowerLength;

            public float Inward { get; }

            public Arm(Transform torso, BoxerRig.Limb limb, float inward)
            {
                joints = limb;
                Inward = inward;
                guardPosition = torso.InverseTransformPoint(limb.End.position);
                guardRotation = Quaternion.Inverse(torso.rotation) * limb.End.rotation;
                shoulderRest = limb.Upper.localRotation;
                elbowRest = limb.Lower.localRotation;
                wristRest = limb.End.localRotation;
                Vector3 upper = limb.Lower.position - limb.Upper.position;
                Vector3 arm = limb.End.position - limb.Upper.position;
                guardBend = torso.InverseTransformDirection(Vector3.ProjectOnPlane(upper, arm).normalized);
                upperLength = upper.magnitude;
                lowerLength = Vector3.Distance(limb.Lower.position, limb.End.position);
            }

            public void Pose(Transform torso, float draw, float reach, float sweep, bool special, float guardDrop = 0f)
            {
                Vector3 origin = joints.Upper.position;
                Vector3 extension = new Vector3(-Inward * (special ? 0.24f : 0.10f), special ? 0.10f : 0.14f, 1f).normalized;
                Vector3 fullReach = torso.InverseTransformPoint(origin) + extension * ((upperLength + lowerLength) * 0.97f);
                Vector3 target = Vector3.Lerp(guardPosition, fullReach, reach)
                    + new Vector3(-Inward * 0.17f, -0.04f, -0.17f) * draw
                    + new Vector3(-Inward * 0.10f, 0.035f, 0f) * sweep - Vector3.up * guardDrop;
                Vector3 offset = torso.TransformPoint(target) - origin;
                Vector3 axis = offset.normalized;
                float length = Mathf.Clamp(offset.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f,
                    upperLength + lowerLength - 0.001f);
                Vector3 bend = Vector3.Lerp(guardBend, new Vector3(-Inward * 0.5f, -1f, 0f), reach)
                    + Vector3.left * (Inward * (0.52f * draw + 0.35f * sweep));
                Vector3 pole = Vector3.ProjectOnPlane(torso.TransformDirection(bend), axis).normalized;
                float along = (upperLength * upperLength - lowerLength * lowerLength + length * length) / (2f * length);
                float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                Vector3 elbow = origin + axis * along + pole * height;

                joints.Upper.localRotation = shoulderRest;
                joints.Upper.rotation = Quaternion.FromToRotation(joints.Lower.position - origin, elbow - origin) * joints.Upper.rotation;
                joints.Lower.localRotation = elbowRest;
                joints.Lower.rotation = Quaternion.FromToRotation(joints.End.position - joints.Lower.position,
                    origin + axis * length - joints.Lower.position) * joints.Lower.rotation;
                Quaternion alignedWrist = Quaternion.LookRotation(extension, Vector3.up) * Quaternion.Euler(-10f, 0f, Inward * 8f);
                joints.End.rotation = torso.rotation * Quaternion.Slerp(guardRotation, alignedWrist, reach);
            }

            public void Restore()
            {
                joints.Upper.localRotation = shoulderRest;
                joints.Lower.localRotation = elbowRest;
                joints.End.localRotation = wristRest;
            }
        }
    }
}
