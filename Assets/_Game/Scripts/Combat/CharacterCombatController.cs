using System;
using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxerRig))]
    public sealed class CharacterCombatController : MonoBehaviour
    {
        private BoxerRig rig;
        private PunchTimeline timeline;
        private BoxerStun stun;
        private bool matchAllowsCombat = true;
        private IPunchInputSource input;

        private bool presentationReplica;
        private LanFighterFrame frame;

        public PunchAttack? Attack => presentationReplica ? frame.Attack : timeline?.Attack;
        public PunchPhase Phase => presentationReplica ? frame.Phase : timeline?.Phase ?? PunchPhase.Idle;
        public float PhaseProgress => presentationReplica ? frame.Progress : (float)(timeline?.PhaseProgress ?? 0d);
        public PunchPhase LeftHandPhase => GetHandPhase(PunchHand.Left);
        public PunchPhase RightHandPhase => GetHandPhase(PunchHand.Right);

        public float GetChargeProgress(PunchHand hand) => presentationReplica
            ? (hand == PunchHand.Left ? frame.LeftCharge : frame.RightCharge)
            : (float)(timeline?.ChargeProgress(hand) ?? 0d);

        public bool IsSpecialReady(PunchHand hand) => presentationReplica
            ? GetChargeProgress(hand) >= 1f : timeline?.IsReady(hand) ?? false;

        private PunchPhase GetHandPhase(PunchHand hand)
        {
            if (!presentationReplica)
                return timeline?.GetHandPhase(hand) ?? PunchPhase.Idle;
            if (frame.Attack is PunchAttack attack && attack.Hand == hand)
                return frame.Phase;
            if (IsSpecialReady(hand))
                return PunchPhase.Ready;
            return GetChargeProgress(hand) > 0f ? PunchPhase.Held : PunchPhase.Idle;
        }

        internal void EnablePresentationReplica()
        {
            StopCombat();
            presentationReplica = true;
        }

        internal void PresentReplica(LanFighterFrame value) => frame = value;

        internal void ClearPresentationReplica() => frame = default;

        // Subscribers sample the authoritative attack window and resolve the glove anchor by hand.
        public event Action<PunchAttack, bool> HitWindowChanged;
        public event Action<PunchAttack> ActivePunchSampled;

        public Transform GetHitboxAnchor(PunchHand hand) =>
            hand == PunchHand.Left ? rig.LeftGlove.Hitbox : rig.RightGlove.Hitbox;

        private void Awake()
        {
            rig = GetComponent<BoxerRig>();
            stun = GetComponent<BoxerStun>();
            CombatConfig settings = rig.Configuration.Combat;
            timeline = new PunchTimeline(settings.NormalPunch, settings.SpecialPunch, settings.ChargeSeconds);
            timeline.HitWindowChanged += PublishHitWindow;
            timeline.ActivePunchSampled += attack => ActivePunchSampled?.Invoke(attack);
        }

        public void SetInputSource(IPunchInputSource source)
        {
            if (ReferenceEquals(input, source))
                return;

            if (input != null && isActiveAndEnabled)
                input.PunchInputChanged -= ApplyInput;

            if (source == null)
                StopCombat();
            else
                timeline.ApplyInput(PunchHand.Left, PunchInputTransition.Reset);
            input = source;

            if (input != null && isActiveAndEnabled)
                input.PunchInputChanged += ApplyInput;
        }

        public void ApplyInput(PunchHand hand, PunchInputTransition transition)
        {
            if (!presentationReplica && isActiveAndEnabled && matchAllowsCombat && (!stun || !stun.IsStunned))
                timeline.ApplyInput(hand, transition);
        }

        internal void SetMatchAllowsCombat(bool allowed)
        {
            matchAllowsCombat = allowed;
            if (!allowed)
                StopCombat();
        }

        internal void StopCombat() => timeline?.Stop();

        private void OnEnable()
        {
            if (input != null)
                input.PunchInputChanged += ApplyInput;
        }

        private void FixedUpdate()
        {
            if (!presentationReplica)
                timeline.Advance(Time.fixedDeltaTime);
        }

        private void OnDisable()
        {
            if (input != null)
                input.PunchInputChanged -= ApplyInput;

            timeline.Stop();
        }

        private void PublishHitWindow(PunchAttack attack, bool active) => HitWindowChanged?.Invoke(attack, active);
    }
}
