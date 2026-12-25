using System;
using UnityEngine;

namespace BoxingGame
{
    public readonly struct ConfirmedBoxingHit
    {
        public BoxerRig Attacker { get; }
        public BoxerRig Target { get; }
        public PunchAttack Attack { get; }
        public Vector3 Point { get; }
        public int AttackerScore { get; }

        public ConfirmedBoxingHit(BoxerRig attacker, BoxerRig target, PunchAttack attack, Vector3 point, int attackerScore)
        {
            Attacker = attacker;
            Target = target;
            Attack = attack;
            Point = point;
            AttackerScore = attackerScore;
        }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaContext))]
    public sealed class ArenaCombatSession : MonoBehaviour
    {
        [SerializeField] private Transform firstBoxer = null;
        [SerializeField] private Transform secondBoxer = null;
        private MatchManager match;

        private BoxerRig first;
        private BoxerRig second;
        private HitValidationService validation;

        public MatchState State { get; private set; }
        public ScoreManager Scores { get; private set; }
        internal BoxerRig FirstFighter => first;
        internal BoxerRig SecondFighter => second;
        private bool OwnsHitSimulation => match && match.OwnsMatchSimulation;

        // Presentation and local audio may consume this, or receive it from the host in a future session.
        public event Action<ConfirmedBoxingHit> HitConfirmed;

        internal void Initialize(MatchManager owner)
        {
            match = owner;
            first = firstBoxer.GetComponentInChildren<BoxerRig>();
            second = secondBoxer.GetComponentInChildren<BoxerRig>();
            ScoringConfig scoring = GetComponent<ArenaContext>().Configuration.Scoring;
            Scores = new ScoreManager(1, 2, scoring.NormalPoints, scoring.SpecialPoints);
            validation = new HitValidationService(1, 2);

            foreach (GloveHitbox glove in first.GetComponentsInChildren<GloveHitbox>())
                glove.Bind(this);
            foreach (GloveHitbox glove in second.GetComponentsInChildren<GloveHitbox>())
                glove.Bind(this);

        }

        internal bool OpenAttack(BoxerRig boxer, PunchAttack attack) =>
            OwnsHitSimulation && isActiveAndEnabled && validation.OpenAttack(State, FighterId(boxer), attack);

        internal void CloseAttack(BoxerRig boxer, PunchAttack attack) =>
            validation.CloseAttack(FighterId(boxer), attack);

        internal bool TryContact(GloveHitbox glove, PunchAttack attack, Collider contact, Vector3 point)
        {
            if (!OwnsHitSimulation || !isActiveAndEnabled || !contact ||
                !contact.TryGetComponent(out BoxerHurtbox hurtbox) || !hurtbox.isActiveAndEnabled)
                return false;

            int attacker = FighterId(glove.Owner);
            if (!validation.TryAccept(State, attacker, FighterId(hurtbox.Boxer), attack, glove.IsActiveWindow(attack)))
                return false;

            int score = Scores.AwardPunch(attacker, attack.Kind);
            if (attack.Kind == PunchKind.Special && hurtbox.Boxer.TryGetComponent(out BoxerStun stun))
                stun.TryApply();
            HitConfirmed?.Invoke(new ConfirmedBoxingHit(glove.Owner, hurtbox.Boxer, attack, point, score));
            return true;
        }

        // MatchManager and the future connection lifecycle can call these on the simulation owner.
        internal void SetMatchState(MatchState state)
        {
            State = state;
            SetFighterState(first, state == MatchState.Playing);
            SetFighterState(second, state == MatchState.Playing);
        }

        public void ResetForDisconnect()
        {
            if (match)
                match.ResetForDisconnect();
        }

        private void OnDisable() => SetMatchState(MatchState.Waiting);

        private static void SetFighterState(BoxerRig boxer, bool playing)
        {
            if (!boxer)
                return;

            if (boxer.TryGetComponent(out CharacterCombatController combat))
                combat.SetMatchAllowsCombat(playing);
            if (!playing && boxer.TryGetComponent(out BoxerStun stun))
                stun.Clear();
        }

        internal void PresentReplicaHit(ConfirmedBoxingHit hit) => HitConfirmed?.Invoke(hit);

        public int GetScore(BoxerRig boxer) => Scores?.GetScore(FighterId(boxer)) ?? 0;

        private int FighterId(BoxerRig boxer)
        {
            if (!boxer)
                return 0;
            if (boxer == first)
                return 1;
            return boxer == second ? 2 : 0;
        }
    }
}
