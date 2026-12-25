using System;
using UnityEngine;

namespace BoxingGame
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaContext), typeof(ArenaCombatSession))]
    public sealed class MatchManager : MonoBehaviour
    {
        [SerializeField] private Transform redCorner = null;
        [SerializeField] private Transform blueCorner = null;
        [SerializeField] private bool autoStart = true;
        [SerializeField] private bool ownsMatchSimulation = true;

        private ArenaCombatSession arena;
        private MatchStateMachine clock;
        private BoxerMovement redMovement;
        private BoxerMovement blueMovement;
        private bool lanMatch;
        private LanMatchFrame replica;
        private double replicaReceivedAt;

        private bool DisplaysReplica => lanMatch && !ownsMatchSimulation;

        public MatchState State => DisplaysReplica ? replica.State : clock?.State ?? MatchState.Waiting;
        public double TimeRemaining => DisplaysReplica
            ? Math.Max(0d, replica.Remaining - (Time.unscaledTimeAsDouble - replicaReceivedAt))
            : clock?.TimeRemaining ?? 0d;
        public int RoundNumber => DisplaysReplica ? replica.Round : clock?.RoundNumber ?? 0;
        public int RoundCount => DisplaysReplica ? replica.RoundCount : clock?.RoundCount ?? 0;
        public MatchResult? RoundResult => DisplaysReplica ? replica.RoundResult : clock?.RoundResult;
        public MatchResult? Result => DisplaysReplica ? replica.Result : clock?.Result;
        public MatchResult Scores => DisplaysReplica ? replica.Scores :
            new MatchResult(arena?.Scores?.GetScore(1) ?? 0, arena?.Scores?.GetScore(2) ?? 0);
        public bool OwnsMatchSimulation => ownsMatchSimulation;

        public event Action<MatchState> StateChanged;

        private void Start()
        {
            LanSession connection = LanSession.Current;
            lanMatch = connection;
            if (lanMatch)
                ownsMatchSimulation = connection.IsHost;

            arena = GetComponent<ArenaCombatSession>();
            arena.Initialize(this);
            redMovement = arena.FirstFighter.GetComponent<BoxerMovement>();
            blueMovement = arena.SecondFighter.GetComponent<BoxerMovement>();
            MatchRulesConfig rules = GetComponent<ArenaContext>().Configuration.MatchRules;
            clock = new MatchStateMachine(rules.CountdownSeconds, rules.RoundSeconds, rules.RoundCount, rules.RoundBreakSeconds);
            ApplyState(MatchState.Waiting);

            if (ownsMatchSimulation && autoStart && !lanMatch)
                TryStartMatch();
        }

        public bool TryStartMatch()
        {
            if (!ownsMatchSimulation || !isActiveAndEnabled || clock == null ||
                (lanMatch && (!LanSession.Current || !LanSession.Current.BothReady)) || !clock.TryStartMatch())
                return false;

            arena.Scores.Reset();
            ApplyState(State);
            return true;
        }

        public void ResetForDisconnect()
        {
            if (!ownsMatchSimulation || clock == null)
                return;

            clock.Reset();
            ApplyState(State);
            arena.Scores.Reset();
        }

        internal void PresentReplica(LanMatchFrame frame)
        {
            if (!DisplaysReplica)
                return;

            MatchState previous = State;
            replica = frame;
            replicaReceivedAt = Time.unscaledTimeAsDouble;
            if (State != previous)
                StateChanged?.Invoke(State);
        }

        private void FixedUpdate()
        {
            if (!ownsMatchSimulation || clock == null)
                return;

            MatchState previous = State;
            clock.Advance(Time.fixedDeltaTime, Scores);
            if (State != previous)
                ApplyState(State);
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.Reset();
                if (arena && redMovement && blueMovement)
                    ApplyState(State);
            }
        }

        private void ApplyState(MatchState state)
        {
            bool playing = state == MatchState.Playing;
            arena.SetMatchState(state);
            redMovement.SetMatchMovement(playing);
            blueMovement.SetMatchMovement(playing);

            if (state == MatchState.Countdown && ownsMatchSimulation)
            {
                redMovement.ResetAt(redCorner.position, redCorner.rotation);
                blueMovement.ResetAt(blueCorner.position, blueCorner.rotation);
                Physics.SyncTransforms();
            }

            StateChanged?.Invoke(state);
        }
    }
}
