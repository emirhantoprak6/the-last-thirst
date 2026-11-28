using UnityEngine;
using Velum.Core;
using Velum.Interaction;

namespace Velum.Player
{
    public class CrouchState : PlayerState
    {
        public override MotionMode Motion => MotionMode.GroundVelocity;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Crouch;
        public override Vector3 GroundVelocity => Controller.transform.forward * _speed;
        public override float HorizontalSpeed => _speed;

        private const float EnterFade = 0.15f;
        private const float StandFade = 0.2f;
        private const float StandingIdleSpeed = 0.05f;
        private const float TurnClipMaxSpeed = 0.2f;
        private const float TurnParamBlendTime = 0.4f;
        private const float SpeedParamDampTime = 0.12f;

        private Vector2 _smoothedInput;
        private Vector2 _inputVelocity;
        private float _speed;
        private float _coyoteTimer;
        private float _entrySpeed;
        private float _turnParam;

        public void Begin()
        {
            _entrySpeed = Controller.CurrentHorizontalSpeed;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            Controller.Motor.SetCapsuleHeight(tuning.crouchCapsuleHeight);
            Controller.AnimBridge.SetCrouched(true);
            Controller.AnimBridge.SetLocomotionRate(1f);
            Controller.AnimBridge.SetLean(0f);

            bool moving = _entrySpeed > StandingIdleSpeed;
            int curState = Controller.AnimBridge.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            bool alreadyCrouched = curState == PlayerAnimatorBridge.StateCrouch || curState == PlayerAnimatorBridge.StateCrouchEnter;
            int targetState = (moving || alreadyCrouched) ? PlayerAnimatorBridge.StateCrouch : PlayerAnimatorBridge.StateCrouchEnter;
            Controller.AnimBridge.CrossFade(targetState, moving ? StandFade : EnterFade);

            _smoothedInput = moving ? Controller.Input.MoveInput : Vector2.zero;
            _inputVelocity = Vector2.zero;
            _turnParam = 0f;
            _speed = moving ? Mathf.Min(_entrySpeed, tuning.crouchWalkSpeed) : 0f;
            _coyoteTimer = tuning.coyoteTime;
            _entrySpeed = 0f;
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;

            Vector2 raw = Controller.Input.MoveInput;
            _smoothedInput = Vector2.SmoothDamp(_smoothedInput, raw, ref _inputVelocity, tuning.inputSmoothTime);
            Vector3 wish = WorldMove(_smoothedInput);
            float magnitude = Mathf.Clamp01(wish.magnitude);

            float yawBefore = Controller.transform.eulerAngles.y;
            if (magnitude > 0.05f)
            {
                float alignment = Mathf.Clamp01(Vector3.Dot(Controller.transform.forward, wish / magnitude));
                Quaternion target = Quaternion.LookRotation(wish, Vector3.up);
                Controller.transform.rotation = Quaternion.RotateTowards(Controller.transform.rotation, target, tuning.crouchTurnSpeed * dt);
                _speed = tuning.crouchWalkSpeed * magnitude * Mathf.Lerp(tuning.pivotMinSpeedFactor, 1f, alignment);
            }
            else
            {
                _speed = 0f;
            }

            float animSpeed = _speed;
            float playRate = 1f;
            if (PlayerSense.HearthOn && _speed > tuning.hearthCreepSpeed)
            {
                playRate = tuning.hearthCreepSpeed / _speed;
                _speed = tuning.hearthCreepSpeed;
            }
            Controller.AnimBridge.SetLocomotionRate(playRate);

            float yawRate = dt > 0f ? Mathf.DeltaAngle(yawBefore, Controller.transform.eulerAngles.y) / dt : 0f;
            float normalized = tuning.crouchWalkSpeed > 0.0001f ? animSpeed / tuning.crouchWalkSpeed : 0f;

            Controller.AnimBridge.SetSpeed(normalized, SpeedParamDampTime);

            float turnTarget = tuning.crouchTurnClipRate > 0.0001f
                ? Mathf.Clamp(yawRate / tuning.crouchTurnClipRate, -1f, 1f) * Mathf.Clamp01(1f - normalized / TurnClipMaxSpeed)
                : 0f;
            _turnParam = Mathf.MoveTowards(_turnParam, turnTarget, dt / TurnParamBlendTime);
            Controller.AnimBridge.SetTurnRate(_turnParam);
            Controller.AnimBridge.SetHasMoveInput(raw.sqrMagnitude > 0.01f);

            if (TryStand(tuning)) return;
            CheckGrounded(tuning);
        }

        private Vector3 WorldMove(Vector2 input)
        {
            Transform cam = Controller.CameraTransform;
            Vector3 forward = cam != null ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Controller.transform.forward;
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : Controller.transform.right;
            return forward * input.y + right * input.x;
        }

        private bool TryStand(PlayerTuning tuning)
        {
            var input = Controller.Input;
            bool crouchPressed = input.ConsumeCrouch(tuning.crouchBufferTime);
            bool jumpPressed = input.ConsumeJump(tuning.jumpBufferTime);
            bool sprintMove = input.SprintHeld && input.MoveInput.sqrMagnitude > 0.01f;
            if (!crouchPressed && !jumpPressed && !sprintMove) return false;

            if (CrouchZone.Find(Controller.transform.position) != null) return false;
            if (!Controller.Probe.HasHeadroom(Controller.Motor.StandHeight, Controller.Motor.StandRadius)) return false;

            bool moving = _speed > StandingIdleSpeed;
            Controller.AnimBridge.SetCrouched(false);
            Controller.AnimBridge.CrossFade(moving ? PlayerAnimatorBridge.StateLocomotion : PlayerAnimatorBridge.StateCrouchExit, StandFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum();
            return true;
        }

        private void CheckGrounded(PlayerTuning tuning)
        {
            if (Controller.Motor.IsGrounded || Controller.Motor.IsPerched)
            {
                _coyoteTimer = tuning.coyoteTime;
                return;
            }

            _coyoteTimer -= Time.deltaTime;
            if (_coyoteTimer > 0f) return;
            Controller.Motor.AirVelocity = GroundVelocity;
            Controller.ChangeState(Controller.AirborneStateInstance);
        }

        public override void Exit()
        {
            Controller.Motor.RestoreCapsule();
            Controller.AnimBridge.SetCrouched(false);
            Controller.AnimBridge.SetTurnRate(0f);
            Controller.AnimBridge.SetLocomotionRate(1f);
        }
    }
}
