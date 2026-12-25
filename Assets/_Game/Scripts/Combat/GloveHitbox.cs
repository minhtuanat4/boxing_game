using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class GloveHitbox : MonoBehaviour
    {
        [SerializeField] private PunchHand hand = PunchHand.Left;

        private readonly Collider[] overlaps = new Collider[8];
        private readonly RaycastHit[] sweepHits = new RaycastHit[8];
        private CharacterCombatController combat;
        private BoxerPunchPose pose;
        private SphereCollider sphere;
        private ArenaCombatSession session;
        private PunchAttack? activeAttack;
        private Vector3 previousCenter;
        private int hurtboxMask;
        private bool consumed;

        public BoxerRig Owner { get; private set; }

        private void Awake()
        {
            Owner = GetComponentInParent<BoxerRig>();
            combat = Owner.GetComponent<CharacterCombatController>();
            pose = Owner.GetComponent<BoxerPunchPose>();
            sphere = GetComponent<SphereCollider>();
            hurtboxMask = LayerMask.GetMask("BoxerHurtbox");
            sphere.enabled = false;
        }

        private void OnEnable()
        {
            combat.HitWindowChanged += OnWindowChanged;
            combat.ActivePunchSampled += OnActiveSample;
        }

        private void OnDisable()
        {
            combat.HitWindowChanged -= OnWindowChanged;
            combat.ActivePunchSampled -= OnActiveSample;
            CloseWindow();
        }

        internal void Bind(ArenaCombatSession owner)
        {
            session = owner;
            Transform anchor = combat.GetHitboxAnchor(hand);
            if (anchor && transform.parent != anchor)
                transform.SetParent(anchor, false);
        }

        internal bool IsActiveWindow(PunchAttack attack) =>
            activeAttack?.Id == attack.Id && attack.Hand == hand && sphere.enabled &&
            combat.Attack?.Id == attack.Id && combat.Phase == PunchPhase.Active;

        private void OnWindowChanged(PunchAttack attack, bool open)
        {
            if (!session || attack.Hand != hand)
                return;

            if (!open)
            {
                if (activeAttack?.Id == attack.Id)
                    CloseWindow();
                return;
            }

            if (combat.Phase != PunchPhase.Active || combat.Attack?.Id != attack.Id || !session.OpenAttack(Owner, attack))
                return;

            activeAttack = attack;
            consumed = false;
            sphere.enabled = true;
            pose.SampleCurrentPose();
            previousCenter = transform.TransformPoint(sphere.center);
            Sample(attack, previousCenter);
        }

        private void OnActiveSample(PunchAttack attack)
        {
            if (activeAttack?.Id != attack.Id || consumed)
                return;

            pose.SampleCurrentPose();
            Sample(attack, transform.TransformPoint(sphere.center));
        }

        private void Sample(PunchAttack attack, Vector3 center)
        {
            Vector3 scale = transform.lossyScale;
            float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            Physics.SyncTransforms();
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            Vector3 travel = center - previousCenter;

            if (travel.sqrMagnitude > 0.000001f)
            {
                int count = physics.SphereCast(previousCenter, radius, travel.normalized, sweepHits,
                    travel.magnitude, hurtboxMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = sweepHits[i];
                    if (!session.TryContact(this, attack, hit.collider, hit.point))
                        continue;

                    consumed = true;
                    break;
                }
            }

            // Sphere casts omit colliders containing the origin. Check overlap at both sampled endpoints.
            if (!consumed)
                consumed = TryOverlap(physics, attack, previousCenter, radius) ||
                    TryOverlap(physics, attack, center, radius);

            previousCenter = center;
        }

        private bool TryOverlap(PhysicsScene physics, PunchAttack attack, Vector3 center, float radius)
        {
            int count = physics.OverlapSphere(center, radius, overlaps, hurtboxMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (session.TryContact(this, attack, other, other.ClosestPoint(center)))
                    return true;
            }
            return false;
        }

        private void CloseWindow()
        {
            if (activeAttack is PunchAttack attack && session)
                session.CloseAttack(Owner, attack);

            sphere.enabled = false;
            activeAttack = null;
        }
    }
}
