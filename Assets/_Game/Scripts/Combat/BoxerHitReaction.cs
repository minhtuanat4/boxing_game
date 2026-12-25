using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    public sealed class BoxerHitReaction : MonoBehaviour
    {
        [SerializeField] private Transform headVisualPivot = null;
        [SerializeField, Min(0.05f)] private float duration = 0.24f;
        [SerializeField, Min(0f)] private float distance = 0.07f;
        [SerializeField, Min(0f)] private float tilt = 16f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector3 localDirection;
        private float remaining;

        private void Awake()
        {
            restPosition = headVisualPivot.localPosition;
            restRotation = headVisualPivot.localRotation;
        }

        public void Play(Vector3 awayFromPunch)
        {
            localDirection = headVisualPivot.parent.InverseTransformDirection(awayFromPunch).normalized;
            remaining = duration;
        }

        private void LateUpdate()
        {
            if (remaining <= 0f)
                return;

            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            float progress = 1f - remaining / duration;
            float pulse = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress / 0.22f, 1f)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 1f, progress)));
            headVisualPivot.localPosition = restPosition + localDirection * (distance * pulse);
            Vector3 axis = Vector3.Cross(Vector3.up, localDirection).normalized;
            headVisualPivot.localRotation = Quaternion.AngleAxis(tilt * pulse, axis) * restRotation;
        }

        private void OnDisable()
        {
            remaining = 0f;
            headVisualPivot.localPosition = restPosition;
            headVisualPivot.localRotation = restRotation;
        }
    }
}
