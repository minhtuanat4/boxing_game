using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig))]
    public sealed class BoxerIdlePose : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float breathingCyclesPerSecond = 0.75f;
        [SerializeField, Min(0f)] private float shiftCyclesPerSecond = 0.27f;
        [SerializeField, Min(0f)] private float breathingHeight = 0.009f;
        [SerializeField, Min(0f)] private float shiftDistance = 0.015f;
        [SerializeField, Min(0f)] private float swayDegrees = 2f;
        [SerializeField] private float phaseOffset = 0f;

        private BoxerRig rig;
        private BoxerStun stun;
        private Vector3 spinePosition;
        private Quaternion spineRotation;
        private Quaternion headRotation;
        private float elapsed;

        private void Awake()
        {
            rig = GetComponent<BoxerRig>();
            stun = GetComponent<BoxerStun>();
        }

        private void OnEnable()
        {
            spinePosition = rig.Spine.localPosition;
            spineRotation = rig.Spine.localRotation;
            headRotation = rig.Head.localRotation;
            elapsed = 0f;
        }

        private void LateUpdate()
        {
            elapsed += Time.deltaTime;
            if (stun && stun.IsStunned)
            {
                float wobble = Mathf.Sin(elapsed * 13f);
                float sway = Mathf.Sin(elapsed * 5.5f);
                rig.Spine.localPosition = spinePosition + new Vector3(0.045f * sway, -0.033f, 0f);
                rig.Spine.localRotation = spineRotation * Quaternion.Euler(-7f, 4f * sway, -9f * sway);
                rig.Head.localRotation = headRotation * Quaternion.Euler(13f + 4f * wobble, 8f * wobble, 9f * sway);
                return;
            }

            const float fullCycle = 2f * Mathf.PI;
            float breath = Mathf.Sin(elapsed * fullCycle * breathingCyclesPerSecond + phaseOffset);
            float shift = Mathf.Sin(elapsed * fullCycle * shiftCyclesPerSecond + phaseOffset);
            rig.Spine.localPosition = spinePosition + new Vector3(shift * shiftDistance, breath * breathingHeight, 0f);
            rig.Spine.localRotation = spineRotation * Quaternion.Euler(breath * 0.7f, shift * swayDegrees, -shift * swayDegrees);
            rig.Head.localRotation = headRotation * Quaternion.Euler(-breath * 0.5f, -shift * swayDegrees * 0.5f, shift);
        }

        private void OnDisable()
        {
            rig.Spine.localPosition = spinePosition;
            rig.Spine.localRotation = spineRotation;
            rig.Head.localRotation = headRotation;
        }
    }
}
