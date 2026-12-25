using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BoxingGame
{
    [RequireComponent(typeof(ArenaContext))]
    public sealed class KeyboardBoxerInput : MonoBehaviour, IBoxerInputSource, IPunchInputSource
    {
        private InputActionMap gameplay;
        private InputAction move;
        private InputAction leftPunch;
        private InputAction rightPunch;

        public event Action<PunchHand, PunchInputTransition> PunchInputChanged;

        private void Awake()
        {
            gameplay = GetComponent<ArenaContext>().InputActions.FindActionMap("Gameplay", true).Clone();
            move = gameplay.FindAction("Move", true);
            leftPunch = gameplay.FindAction("LeftPunch", true);
            rightPunch = gameplay.FindAction("RightPunch", true);
            leftPunch.performed += LeftPressed;
            leftPunch.canceled += LeftReleased;
            rightPunch.performed += RightPressed;
            rightPunch.canceled += RightReleased;
        }

        private void OnEnable() => gameplay.Enable();
        private void OnDisable()
        {
            gameplay.Disable();
            ResetPunches();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ResetPunches();
        }

        private void LeftPressed(InputAction.CallbackContext context) => Publish(PunchHand.Left, PunchInputTransition.Down);
        private void LeftReleased(InputAction.CallbackContext context) => Publish(PunchHand.Left, PunchInputTransition.Up);
        private void RightPressed(InputAction.CallbackContext context) => Publish(PunchHand.Right, PunchInputTransition.Down);
        private void RightReleased(InputAction.CallbackContext context) => Publish(PunchHand.Right, PunchInputTransition.Up);

        private void Publish(PunchHand hand, PunchInputTransition transition)
        {
            if (isActiveAndEnabled && Application.isFocused)
                PunchInputChanged?.Invoke(hand, transition);
        }

        private void ResetPunches() => PunchInputChanged?.Invoke(PunchHand.Left, PunchInputTransition.Reset);
        private void OnDestroy() => gameplay.Dispose();

        public BoxerInput ReadInput()
        {
            var punches = HeldPunches.None;
            if (leftPunch.IsPressed())
                punches |= HeldPunches.Left;
            if (rightPunch.IsPressed())
                punches |= HeldPunches.Right;
            return new BoxerInput(move.ReadValue<Vector2>(), punches);
        }
    }
}
