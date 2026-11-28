using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    public class GlideState : PlayerState
    {
        public override MotionMode Motion => MotionMode.Air;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Glide;
        public override bool UsesGravity => false;

        public override float HorizontalSpeed => _forwardSpeed;

        private const float AnimFade = 0.25f;

        private float _forwardSpeed;
        private float _verticalVelocity;
        private float _verticalDampVelocity;
        private float _bank;

        public override void Enter()
        {
            var motor = Controller.Motor;
            Vector3 air = motor.AirVelocity;
            _forwardSpeed = Vector3.Dot(new Vector3(air.x, 0f, air.z), Controller.transform.forward);
            if (_forwardSpeed < 0f) _forwardSpeed = 0f;
            _verticalVelocity = motor.VerticalVelocity;
            _verticalDampVelocity = 0f;
            _bank = 0f;

            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateGlide, AnimFade);
            if (Controller.Cloak != null) Controller.Cloak.SetGlideOpen(true);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            var motor = Controller.Motor;
            float dt = Time.deltaTime;

            if (!Controller.Input.JumpHeld)
            {
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateFall, AnimFade);
                Controller.ChangeState(Controller.AirborneStateInstance);
                return;
            }

            if (Controller.Motor.IsGrounded && _verticalVelocity <= 0f)
            {
                Land();
                return;
            }

            if (Controller.Probe.TryFindLedge(out LedgeInfo ledge))
            {
                Controller.LedgeHangStateInstance.Begin(ledge);
                return;
            }

            Vector3 wish = Controller.CameraRelativeInput();
            float turn = 0f;
            if (wish.sqrMagnitude > 0.01f)
            {
                float angle = Vector3.SignedAngle(Controller.transform.forward, wish, Vector3.up);
                turn = Mathf.Clamp(angle, -tuning.glideTurnRate * dt, tuning.glideTurnRate * dt);
                Controller.transform.rotation = Quaternion.AngleAxis(turn, Vector3.up) * Controller.transform.rotation;
            }

            float turnRate01 = dt > 0f ? turn / (tuning.glideTurnRate * dt) : 0f;
            _bank = Mathf.MoveTowards(_bank, turnRate01 * tuning.glideBankResponse, dt * 2f);
            Controller.AnimBridge.SetGlideBank(_bank);

            _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, tuning.glideForwardSpeed, tuning.glideAcceleration * dt);
            if (UpdraftState.Active)
            {
                float target = UpdraftState.TargetVerticalSpeed(Controller.transform.position.y, tuning.glideFallSpeed);
                _verticalVelocity = Mathf.MoveTowards(_verticalVelocity, target, UpdraftState.LiftAcceleration * dt);
                _verticalDampVelocity = 0f;
            }
            else
            {
                _verticalVelocity = Mathf.SmoothDamp(_verticalVelocity, tuning.glideFallSpeed, ref _verticalDampVelocity, tuning.glideEnterDamping);
            }

            motor.AirVelocity = Controller.transform.forward * _forwardSpeed;
            motor.SetVerticalVelocity(_verticalVelocity);
        }

        private void Land()
        {
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateLocomotion, AnimFade);
            if (Controller.MovementVfx != null) Controller.MovementVfx.PlayLandBurst(0f);
            Controller.ChangeState(Controller.GroundedStateInstance);
        }

        public override void Exit()
        {
            if (Controller.Cloak != null) Controller.Cloak.SetGlideOpen(false);
            Controller.AnimBridge.SetGlideBank(0f);
        }
    }
}
