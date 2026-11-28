using UnityEngine;
using UnityEngine.InputSystem;
using Velum.Core;
using Velum.Cutscene;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputReader : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }

        public bool LookFromGamepad { get; private set; }

        private static bool Kilitli => CutsceneState.IsPlaying;

        public static bool NisanKilidi { get; set; }

        private static bool HareketKilitli => Kilitli || NisanKilidi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StatikSifirla() => NisanKilidi = false;

        public bool SprintHeld => !HareketKilitli && IsHeld(_sprintAction, _sprintMessage);
        public bool JumpHeld => !HareketKilitli && IsHeld(_jumpAction, _jumpMessage);
        public bool InteractHeld => !HareketKilitli && IsHeld(_interactAction, _interactMessage);
        public bool CrouchHeld => !HareketKilitli && IsHeld(_crouchAction, _crouchMessage);
        public bool AimHeld => !Kilitli && IsHeld(_aimAction, _aimMessage);
        public bool ThrowHeld => !Kilitli && IsHeld(_throwAction, _throwMessage);

        public bool HearthHeld => !HareketKilitli && IsHeld(_hearthAction, _hearthMessage);

        public bool ListenHeld => !HareketKilitli && IsHeld(_listenAction, _listenMessage);

        private InputAction _moveAction, _lookAction, _sprintAction, _jumpAction, _interactAction, _crouchAction, _aimAction, _throwAction, _hearthAction, _listenAction;
        private bool _wasKilitli;
        private bool _sprintMessage, _jumpMessage, _interactMessage, _crouchMessage, _aimMessage, _throwMessage, _hearthMessage, _listenMessage;

        public float LastJumpPressTime { get; private set; } = -99f;

        public float LastInteractPressTime { get; private set; } = -99f;
        public float LastCrouchPressTime { get; private set; } = -99f;
        public float LastThrowPressTime { get; private set; } = -99f;

        public float IgnoreThrowUntil { get; set; } = -999f;

        private void Start()
        {
            InputActionAsset actions = GetComponent<PlayerInput>().actions;
            if (actions == null) return;
            _moveAction = actions.FindAction("Move");
            _lookAction = actions.FindAction("Look");
            _sprintAction = actions.FindAction("Sprint");
            _jumpAction = actions.FindAction("Jump");
            _interactAction = actions.FindAction("Interact");
            _crouchAction = actions.FindAction("Crouch");
            _aimAction = actions.FindAction("Aim");
            _throwAction = actions.FindAction("Throw");
            _hearthAction = actions.FindAction("Hearth");
            _listenAction = actions.FindAction("Listen");
        }

        private void Update()
        {
            if (Kilitli)
            {
                _wasKilitli = true;
                MoveInput = Vector2.zero;
                LookInput = Vector2.zero;
                LookFromGamepad = false;
                _sprintMessage = _jumpMessage = _interactMessage = _crouchMessage = false;
                _aimMessage = _throwMessage = _hearthMessage = _listenMessage = false;
                ClearBufferedPresses();
                return;
            }

            if (NisanKilidi)
            {
                _wasKilitli = true;
                MoveInput = Vector2.zero;
                _sprintMessage = _jumpMessage = _interactMessage = _crouchMessage = false;
                _hearthMessage = _listenMessage = false;
                LastJumpPressTime = LastInteractPressTime = LastCrouchPressTime = -99f;
            }
            else if (_wasKilitli)
            {
                _wasKilitli = false;
                if (_moveAction != null) MoveInput = _moveAction.ReadValue<Vector2>();
                if (_lookAction != null) LookInput = _lookAction.ReadValue<Vector2>();
            }

            var control = _lookAction != null ? _lookAction.activeControl : null;
            LookFromGamepad = control != null && control.device is Gamepad;
        }

        private static bool IsHeld(InputAction action, bool fallback)
            => action != null ? action.IsPressed() : fallback;

        private void OnMove(InputValue value) => MoveInput = HareketKilitli ? Vector2.zero : value.Get<Vector2>();

        private void OnLook(InputValue value) => LookInput = Kilitli ? Vector2.zero : value.Get<Vector2>();

        private void OnSprint(InputValue value) => _sprintMessage = !HareketKilitli && value.isPressed;

        private void OnJump(InputValue value)
        {
            _jumpMessage = !HareketKilitli && value.isPressed;
            if (value.isPressed && !HareketKilitli) LastJumpPressTime = Time.time;
        }

        private void OnInteract(InputValue value)
        {
            _interactMessage = !HareketKilitli && value.isPressed;
            if (value.isPressed && !HareketKilitli) LastInteractPressTime = Time.time;
        }

        private void OnCrouch(InputValue value)
        {
            _crouchMessage = !HareketKilitli && value.isPressed;
            if (value.isPressed && !HareketKilitli) LastCrouchPressTime = Time.time;
        }

        private void OnAim(InputValue value) => _aimMessage = !Kilitli && value.isPressed;

        private void OnThrow(InputValue value)
        {
            if (Time.unscaledTime < IgnoreThrowUntil) return;
            if (GamePause._waitThrowRelease && value.isPressed) return;
            _throwMessage = !Kilitli && value.isPressed;
            if (value.isPressed && !Kilitli) LastThrowPressTime = Time.time;
            if (!value.isPressed && GamePause._waitThrowRelease) GamePause._waitThrowRelease = false;
        }

        private void OnHearth(InputValue value) => _hearthMessage = !HareketKilitli && value.isPressed;

        private void OnListen(InputValue value) => _listenMessage = !HareketKilitli && value.isPressed;

        private void OnPause(InputValue _)
        {
        }

        public bool ConsumeJump(float bufferTime)
        {
            if (HareketKilitli || !IsJumpBuffered(bufferTime)) return false;
            LastJumpPressTime = -99f;
            return true;
        }

        public bool ConsumeInteract(float bufferTime)
        {
            if (HareketKilitli || (Time.time - LastInteractPressTime) > bufferTime) return false;
            LastInteractPressTime = -99f;
            return true;
        }

        public bool ConsumeCrouch(float bufferTime)
        {
            if (HareketKilitli || (Time.time - LastCrouchPressTime) > bufferTime) return false;
            LastCrouchPressTime = -99f;
            return true;
        }

        public bool ConsumeThrow(float bufferTime)
        {
            if (Kilitli || (Time.time - LastThrowPressTime) > bufferTime) return false;
            LastThrowPressTime = -99f;
            return true;
        }

        public void ClearBufferedPresses()
        {
            LastJumpPressTime = -99f;
            LastInteractPressTime = -99f;
            LastCrouchPressTime = -99f;
            LastThrowPressTime = -99f;
        }

        public bool IsJumpBuffered(float bufferTime)
            => (Time.time - LastJumpPressTime) <= bufferTime;
    }
}
