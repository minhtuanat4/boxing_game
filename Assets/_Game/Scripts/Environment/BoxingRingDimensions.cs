using UnityEngine;

namespace BoxingGame
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class BoxingRingDimensions : MonoBehaviour
    {
        public const float AuthoredSideLength = 6f;

        [SerializeField, Range(4f, 7f)]
        [Tooltip("Distance in meters between opposite rope centerlines. Scales the ring footprint and its collision together.")]
        private float sideLength = AuthoredSideLength;

        public float SideLength => Mathf.Clamp(sideLength, 4f, 7f);

        private void OnEnable() => ApplyDimensions();

#if UNITY_EDITOR
        // Inspector changes are applied from the editor update, outside serialization.
        private void Update()
        {
            if (!Application.IsPlaying(gameObject))
                ApplyDimensions();
        }
#endif

        private void ApplyDimensions()
        {
            float factor = SideLength / AuthoredSideLength;
            var scale = new Vector3(factor, 1f, factor);
            if (transform.localScale != scale)
                transform.localScale = scale;
        }
    }
}
