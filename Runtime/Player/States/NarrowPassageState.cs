using UnityEngine;
using Velum.Interaction;

namespace Velum.Player
{
    public class NarrowPassageState : PlayerState
    {
        public override MotionMode Motion => _aligning ? MotionMode.None : MotionMode.GroundVelocity;
        public override Vector3 GroundVelocity => _zone != null ? _zone.Axis * _sideSpeed : Vector3.zero;
        public override float HorizontalSpeed => Mathf.Abs(_sideSpeed);

        private const float EnterFade = 0.25f;
        private const float InputSmoothTime = 0.1f;

        private NarrowPassageZone _zone;
        private Vector3 _alignFrom;
        private Quaternion _alignFromRot;
        private Quaternion _facingRot;
        private float _alignTimer;
        private bool _aligning;
        private float _axisInput;
        private float _axisVelocity;
        private float _sideSpeed;
        private float _lastDirection = 1f;

        public void Begin(NarrowPassageZone zone)
        {
            _zone = zone;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            _alignFrom = Controller.transform.position;
            _alignFromRot = Controller.transform.rotation;
            _facingRot = Quaternion.LookRotation(_zone.Facing, Vector3.up) * Quaternion.Euler(0f, tuning.narrowYawOffset, 0f);
            _alignTimer = 0f;
            _aligning = true;
            _axisInput = 0f;
            _axisVelocity = 0f;
            _sideSpeed = 0f;

            _lastDirection = Vector3.Dot(_zone.transform.position - _alignFrom, _zone.Axis) >= 0f ? 1f : -1f;

            Controller.Motor.SetCapsuleRadius(tuning.narrowCapsuleRadius);
            Controller.AnimBridge.SetLean(0f);
            Controller.AnimBridge.SetSideStep(_lastDirection);
            Controller.AnimBridge.SetLocomotionRate(0f);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateNarrowPassage, EnterFade);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;

            if (_aligning)
            {
                _alignTimer += dt;
                float t = tuning.narrowAlignTime > 0.0001f ? Mathf.Clamp01(_alignTimer / tuning.narrowAlignTime) : 1f;
                Vector3 onLine = _zone.ProjectToCenterLine(_alignFrom);
                Controller.Motor.Teleport(Vector3.Lerp(_alignFrom, onLine, t), Quaternion.Slerp(_alignFromRot, _facingRot, t));
                _aligning = t < 1f;
                return;
            }

            float rawAxis = Vector3.Dot(Controller.CameraRelativeInput(), _zone.Axis);
            _axisInput = Mathf.SmoothDamp(_axisInput, rawAxis, ref _axisVelocity, InputSmoothTime);
            if (Mathf.Abs(_axisInput) < 0.02f) _axisInput = 0f;

            if (Mathf.Abs(rawAxis) > 0.1f) _lastDirection = Mathf.Sign(rawAxis);
            _sideSpeed = _axisInput * tuning.narrowPassageSpeed;

            Controller.transform.rotation = _facingRot;
            Controller.AnimBridge.SetSideStep(_lastDirection);
            Controller.AnimBridge.SetLocomotionRate(Mathf.Abs(_axisInput));

            if (!_zone.Contains(Controller.transform.position) || !_zone.isActiveAndEnabled)
                Leave();
        }

        private void Leave()
        {
            bool moving = Controller.Input.MoveInput.sqrMagnitude > 0.01f;
            Controller.AnimBridge.CrossFade(moving ? PlayerAnimatorBridge.StateLocomotion : PlayerAnimatorBridge.StateIdle, Controller.Tuning.actionExitFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum(true);
        }

        public override void Exit()
        {
            Controller.Motor.RestoreCapsule();
            Controller.AnimBridge.SetLocomotionRate(1f);
        }
    }
}
