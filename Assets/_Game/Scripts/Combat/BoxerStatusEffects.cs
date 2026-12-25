using UnityEngine;
using UnityEngine.Rendering;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig), typeof(BoxerStun), typeof(CharacterCombatController))]
    public sealed class BoxerStatusEffects : MonoBehaviour
    {
        [SerializeField] private Material energyMaterial = null;
        [SerializeField] private Material starMaterial = null;
        private CharacterCombatController combat;
        private BoxerStun stun;
        private Transform starAnchor;
        private ParticleSystem left;
        private ParticleSystem right;
        private Transform[] stars;
        private Mesh starMesh;
        private float leftRemainder;
        private float rightRemainder;

        private void Awake()
        {
            BoxerRig rig = GetComponent<BoxerRig>();
            combat = GetComponent<CharacterCombatController>();
            stun = GetComponent<BoxerStun>();
            starAnchor = rig.StunEffectAnchor;
            left = CreateEnergy(rig.LeftGlove.Effect, "Left Glove Energy");
            right = CreateEnergy(rig.RightGlove.Effect, "Right Glove Energy");
            starMesh = CreateStar();
            stars = new Transform[3];
            for (int i = 0; i < stars.Length; i++)
            {
                var star = new GameObject("Stun Star");
                star.transform.SetParent(starAnchor, false);
                star.AddComponent<MeshFilter>().sharedMesh = starMesh;
                MeshRenderer renderer = star.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = starMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                star.SetActive(false);
                stars[i] = star.transform;
            }
        }

        private ParticleSystem CreateEnergy(Transform anchor, string label)
        {
            var effect = new GameObject(label);
            effect.transform.SetParent(anchor, false);
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 45;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var sizing = particles.sizeOverLifetime;
            sizing.enabled = true;
            sizing.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = energyMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        private void LateUpdate()
        {
            UpdateEnergy(left, combat.GetChargeProgress(PunchHand.Left), ref leftRemainder);
            UpdateEnergy(right, combat.GetChargeProgress(PunchHand.Right), ref rightRemainder);

            Camera camera = Camera.main;
            for (int i = 0; i < stars.Length; i++)
            {
                Transform star = stars[i];
                if (star.gameObject.activeSelf != stun.IsStunned)
                    star.gameObject.SetActive(stun.IsStunned);
                if (!stun.IsStunned)
                    continue;

                float angle = Time.time * 5.6f + i * (2f * Mathf.PI / stars.Length);
                star.position = starAnchor.position + new Vector3(Mathf.Cos(angle) * 0.29f,
                    0.09f + Mathf.Sin(angle * 1.8f) * 0.065f, Mathf.Sin(angle) * 0.29f);
                Quaternion billboard = camera ? camera.transform.rotation : starAnchor.rotation;
                star.rotation = billboard * Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            }
        }

        private static void UpdateEnergy(ParticleSystem particles, float charge, ref float remainder)
        {
            if (charge <= 0f)
            {
                if (particles.isPlaying)
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                remainder = 0f;
                return;
            }

            if (!particles.isPlaying)
                particles.Play();

            remainder += Time.deltaTime * Mathf.Lerp(10f, 58f, charge * charge);
            int count = Mathf.Min(8, (int)remainder);
            remainder -= count;
            Color tint = charge >= 1f ? new Color32(255, 246, 128, 255) :
                Color.Lerp(new Color32(124, 190, 255, 155), new Color32(111, 250, 255, 255), charge);
            for (int i = 0; i < count; i++)
            {
                Vector3 spread = Random.insideUnitSphere * Mathf.Lerp(0.08f, 0.19f, charge);
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = spread,
                    velocity = spread * 2.3f + Vector3.up * 0.22f,
                    startColor = tint,
                    startLifetime = Mathf.Lerp(0.15f, 0.25f, charge),
                    startSize = Mathf.Lerp(0.045f, 0.125f, charge),
                    rotation = Random.Range(0f, 360f)
                }, 1);
            }
        }

        private static Mesh CreateStar()
        {
            var vertices = new Vector3[11];
            var indices = new int[30];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? 0.11f : 0.048f;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                indices[i * 3 + 1] = i + 1;
                indices[i * 3 + 2] = ((i + 1) % 10) + 1;
            }

            return new Mesh { name = "Yellow Stun Star", vertices = vertices, triangles = indices };
        }

        private void OnDisable()
        {
            if (left)
                left.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (right)
                right.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (Transform star in stars)
                if (star)
                    star.gameObject.SetActive(false);
        }

        private void OnDestroy() => Destroy(starMesh);
    }
}
