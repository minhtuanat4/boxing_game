using UnityEngine;

namespace BoxingGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(KeyboardBoxerInput))]
    public sealed class ArenaMovementSession : MonoBehaviour
    {
        [SerializeField] private Transform localBoxer = null;
        [SerializeField] private Transform otherBoxer = null;
        [SerializeField] private BoxingCombatCamera combatCamera = null;

        public SinglePlayerDifficulty? SelectedDifficulty { get; private set; }
        internal LanArenaBridge LanBridge { get; private set; }
        internal bool LocalIsBlue { get; private set; }

        private void Start()
        {
            BoxerMovement localMovement = localBoxer.GetComponentInChildren<BoxerMovement>();
            BoxerMovement otherMovement = otherBoxer.GetComponentInChildren<BoxerMovement>();
            localMovement.SetOpponent(otherMovement.transform);
            otherMovement.SetOpponent(localMovement.transform);
            KeyboardBoxerInput keyboard = GetComponent<KeyboardBoxerInput>();
            var connection = LanSession.Current;
            LocalIsBlue = connection && !connection.IsHost;
            var localRig = (LocalIsBlue ? otherMovement : localMovement).GetComponent<BoxerRig>();
            var opponentRig = (LocalIsBlue ? localMovement : otherMovement).GetComponent<BoxerRig>();
            var localCombat = localRig.GetComponent<CharacterCombatController>();
            if (connection)
            {
                SinglePlayerSession.TryConsume(out _);
                LanBridge = gameObject.AddComponent<LanArenaBridge>();
                LanBridge.Bind(connection, localMovement, otherMovement, keyboard);
            }
            else
            {
                localMovement.SetInputSource(keyboard);
                localCombat.SetInputSource(keyboard);
            }
            if (TryGetComponent(out ChargeStatusHud chargeHud))
                chargeHud.BindLocalFighter(localCombat);
            combatCamera.SetLocalTargets(localRig.CameraTarget, opponentRig.CameraTarget);

            if (!connection && SinglePlayerSession.TryConsume(out SinglePlayerDifficulty difficulty))
            {
                SelectedDifficulty = difficulty;
                GameplayConfig settings = GetComponent<ArenaContext>().Configuration;
                AIDifficultyConfig opponentSettings = difficulty switch
                {
                    SinglePlayerDifficulty.Easy => settings.Easy,
                    SinglePlayerDifficulty.Hard => settings.Hard,
                    _ => settings.Normal
                };
                var authority = GetComponent<MatchManager>();
                if (authority.OwnsMatchSimulation)
                    GetComponent<AIBoxerController>().Configure(authority, otherMovement, localMovement.transform,
                        GetComponentInChildren<BoxingRingDimensions>(), opponentSettings);
            }
        }
    }
}
