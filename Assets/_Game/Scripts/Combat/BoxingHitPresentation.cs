using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaCombatSession))]
    public sealed class BoxingHitPresentation : MonoBehaviour
    {
        [SerializeField] private Material impactMaterial = null;
        [SerializeField] private UnityEvent<Vector3> normalImpactAudio = new UnityEvent<Vector3>();

        [SerializeField] private UnityEvent<Vector3> specialImpactAudio = new UnityEvent<Vector3>();

        private ArenaCombatSession session;
        private ParticleSystem burst;

        private void Awake()
        {
            session = GetComponent<ArenaCombatSession>();
            var effect = new GameObject("Normal Punch Impact Particles");
            effect.transform.SetParent(transform, false);
            burst = effect.AddComponent<ParticleSystem>();
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            main.gravityModifier = 0f;
            var emission = burst.emission;
            emission.enabled = false;
            var shape = burst.shape;
            shape.enabled = false;
            var sizing = burst.sizeOverLifetime;
            sizing.enabled = true;
            sizing.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.82f), new Keyframe(1f, 0f)));
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = impactMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void OnEnable() => session.HitConfirmed += OnHit;

        private void OnDisable() => session.HitConfirmed -= OnHit;

        private void OnHit(ConfirmedBoxingHit hit)
        {
            Vector3 away = hit.Target.transform.position - hit.Attacker.transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : hit.Attacker.transform.forward;
            if (hit.Target.TryGetComponent(out BoxerHitReaction reaction))
                reaction.Play(away);

            bool special = hit.Attack.Kind == PunchKind.Special;
            float strength = special ? 1.55f : 1f;
            Vector3 point = hit.Point - away * 0.08f;
            Vector3 right = Vector3.Cross(Vector3.up, away).normalized;
            burst.Play();
            burst.Emit(new ParticleSystem.EmitParams
            {
                position = point,
                velocity = -away * 0.26f,
                startSize = 0.32f * strength,
                startLifetime = 0.13f,
                startColor = special ? new Color32(151, 245, 255, 255) : new Color32(255, 248, 169, 255),
                rotation = 20f
            }, 1);

            int sparks = special ? 13 : 9;
            for (int i = 0; i < sparks; i++)
            {
                float angle = i * (2f * Mathf.PI / sparks);
                Vector3 ray = right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                burst.Emit(new ParticleSystem.EmitParams
                {
                    position = point + ray * 0.07f,
                    velocity = ray * (1.45f + (i % 3) * 0.42f) * strength - away * 0.32f,
                    startSize = (i % 2 == 0 ? 0.13f : 0.085f) * strength,
                    startLifetime = 0.23f + (i % 3) * 0.035f,
                    startColor = i % 2 == 0 ? (special ? new Color32(66, 206, 255, 255) : new Color32(255, 178, 45, 255))
                        : new Color32(255, 255, 215, 255),
                    rotation = angle * Mathf.Rad2Deg
                }, 1);
            }

            (special ? specialImpactAudio : normalImpactAudio).Invoke(hit.Point);
        }
    }
}
