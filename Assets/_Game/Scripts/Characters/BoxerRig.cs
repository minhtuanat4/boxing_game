using System;
using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    public sealed class BoxerRig : MonoBehaviour
    {
        [Serializable]
        public struct Limb
        {
            [field: SerializeField] public Transform Upper { get; private set; }
            [field: SerializeField] public Transform Lower { get; private set; }
            [field: SerializeField] public Transform End { get; private set; }
        }

        [Serializable]
        public struct GloveAnchors
        {
            [field: SerializeField] public Transform Hand { get; private set; }
            [field: SerializeField] public Transform Hitbox { get; private set; }
            [field: SerializeField] public Transform Effect { get; private set; }
        }

        [field: SerializeField] public GameplayConfig Configuration { get; private set; }
        [field: SerializeField] public CapsuleCollider BodyCollider { get; private set; }
        [field: SerializeField] public Transform GameplayRoot { get; private set; }
        [field: SerializeField] public Transform VisualRoot { get; private set; }
        [field: SerializeField] public Transform Pelvis { get; private set; }
        [field: SerializeField] public Transform Spine { get; private set; }
        [field: SerializeField] public Transform Chest { get; private set; }
        [field: SerializeField] public Transform Head { get; private set; }
        [field: SerializeField] public Limb LeftArm { get; private set; }
        [field: SerializeField] public Limb RightArm { get; private set; }
        [field: SerializeField] public Limb LeftLeg { get; private set; }
        [field: SerializeField] public Limb RightLeg { get; private set; }
        [field: SerializeField] public GloveAnchors LeftGlove { get; private set; }
        [field: SerializeField] public GloveAnchors RightGlove { get; private set; }
        [field: SerializeField] public Transform HeadgearAnchor { get; private set; }
        [field: SerializeField] public Transform HeadHurtboxAnchor { get; private set; }
        [field: SerializeField] public Transform TorsoHurtboxAnchor { get; private set; }
        [field: SerializeField] public Transform StunEffectAnchor { get; private set; }
        [field: SerializeField] public Transform CameraTarget { get; private set; }
    }
}
