using UnityEngine;
using Velum.Interaction;

namespace Velum.Player
{
    public class LadderState : PlayerState
    {
        public override MotionMode Motion => MotionMode.None;
        public override float HorizontalSpeed => 0f;

        private const float EnterFade = 0.2f;
        private const float InputSmoothTime = 0.1f;
        private const float ClimbUpBlend = 0.05f;
        private const float DropPushSpeed = 1.5f;

        private LadderZone _zone;
        private Vector3 _alignFrom;
        private Quaternion _alignFromRot;
        private Vector3 _alignTo;
        private Quaternion _faceRot;
        private float _alignTimer;
        private bool _aligning;
        private float _climbInput;
        private float _climbVelocity;

        public void Begin(LadderZone zone)
        {
            _zone = zone;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            Controller.Motor.ResetVelocities();

            _alignFrom = Controller.transform.position;
            _alignFromRot = Controller.transform.rotation;
            _faceRot = Quaternion.LookRotation(_zone.Facing, Vector3.up);
            _alignTo = _zone.SurfaceBase - _zone.Facing * tuning.ladderWallOffset;
            _alignTo.y = Mathf.Max(_alignFrom.y, _zone.BottomY);
            _alignTimer = 0f;
            _aligning = true;
            _climbInput = 0f;
            _climbVelocity = 0f;

            Controller.AnimBridge.SetLean(0f);
            Controller.AnimBridge.SetLocomotionRate(0f);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateLadder, EnterFade);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;

            if (_aligning)
            {
                _alignTimer += dt;
                float duration = tuning.ladderAlignTime;
                float t = duration > 0.0001f ? Mathf.Clamp01(_alignTimer / duration) : 1f;
                float s = t * t * (3f - 2f * t);
                Controller.Motor.Teleport(Vector3.Lerp(_alignFrom, _alignTo, s),Quaternion.Slerp(_alignFromRot, _faceRot, s));
                _aligning = t < 1f;

                if (!_aligning && Controller.HandIK != null)
                    Controller.HandIK.SetSurface(_zone.SurfaceBase, -_zone.Facing, tuning.pushPalmOffset);
                return;
            }

            var input = Controller.Input;
            if (input.ConsumeJump(tuning.jumpBufferTime))
            {
                Drop();
                return;
            }

            float climb = Mathf.Max(0f, input.MoveInput.y);
            _climbInput = Mathf.SmoothDamp(_climbInput, climb, ref _climbVelocity, InputSmoothTime);
            if (_climbInput < 0.02f) _climbInput = 0f;

            Vector3 pos = Controller.transform.position;
            pos.y += _climbInput * tuning.ladderClimbSpeed * dt;

            float exitY = _zone.TopY - tuning.hangDropBelowLedge;
            if (pos.y >= exitY)
            {
                ClimbOut(tuning);
                return;
            }

            Controller.Motor.Teleport(pos, _faceRot);
            Controller.AnimBridge.SetLocomotionRate(_climbInput);
        }

        private void ClimbOut(PlayerTuning tuning)
        {
            var ledge = new LedgeInfo
            {
                EdgePoint = _zone.TopEdge,
                WallNormal = -_zone.Facing,
                Height = _zone.TopY - Controller.transform.position.y
            };
            Vector3 hang = ledge.EdgePoint + ledge.WallNormal * tuning.hangWallOffset - Vector3.up * tuning.hangDropBelowLedge;
            Controller.Motor.Teleport(hang, _faceRot);
            Controller.ClimbUpStateInstance.Begin(ledge, ClimbUpBlend);
        }

        private void Drop()
        {
            Controller.AirborneStateInstance.SetLedgeCooldown(Controller.Tuning.ledgeRegrabCooldown);
            Controller.Motor.AirVelocity = -_zone.Facing * DropPushSpeed;
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateFall, Controller.Tuning.actionExitFade);
            Controller.ChangeState(Controller.AirborneStateInstance);
        }

        public override void Exit()
        {
            Controller.AnimBridge.SetLocomotionRate(1f);
            if (Controller.HandIK != null) Controller.HandIK.Release();
        }
    }
}
