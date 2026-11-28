using UnityEngine;

namespace Velum.Player
{
    public class LedgeHangState : PlayerState
    {
        public override MotionMode Motion => MotionMode.None;

        private const float AnimFade = 0.15f;
        private const float ForwardInputDot = 0.5f;

        private LedgeInfo _ledge;
        private Vector3 _fromPos;
        private Quaternion _fromRot;
        private Vector3 _hangPos;
        private Quaternion _hangRot;
        private float _timer;
        private bool _aligned;
        private bool _calibrated;
        private float _inputTimer;
        private float _alignTime;

        private float _learnedDrop;
        private float _learnedWallOffset;
        private bool _hasLearned;

        public void Begin(LedgeInfo ledge, bool fromGround = false)
        {
            _ledge = ledge;
            var tuning = Controller.Tuning;
            _alignTime = fromGround ? tuning.hangFromGroundAlignTime : tuning.hangAlignTime;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            Controller.Motor.ResetVelocities();

            _fromPos = Controller.transform.position;
            _fromRot = Controller.transform.rotation;
            _hangRot = Quaternion.LookRotation(-_ledge.WallNormal, Vector3.up);
            float drop = _hasLearned ? _learnedDrop : tuning.hangDropBelowLedge;
            float wallOffset = _hasLearned ? _learnedWallOffset : tuning.hangWallOffset;
            _hangPos = _ledge.EdgePoint + _ledge.WallNormal * wallOffset - Vector3.up * drop;

            _timer = 0f;
            _inputTimer = 0f;
            _aligned = false;
            _calibrated = false;

            Controller.AnimBridge.SetHangPoseTime(tuning.hangPoseNormalizedTime);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateLedgeHang, AnimFade);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            _timer += Time.deltaTime;

            if (!_aligned)
            {
                float t = _alignTime > 0.0001f ? Mathf.Clamp01(_timer / _alignTime) : 1f;
                t = t * t * (3f - 2f * t);
                Controller.Motor.Teleport(Vector3.Lerp(_fromPos, _hangPos, t), Quaternion.Slerp(_fromRot, _hangRot, t));
                _aligned = t >= 1f;
                return;
            }

            if (!_calibrated)
            {
                if (!_hasLearned && !PoseSettled()) return;
                Calibrate();
                return;
            }

            Controller.KeepBodyOutOfWall(-_ledge.WallNormal);

            _inputTimer += Time.deltaTime;
            if (_inputTimer < tuning.hangInputDelay) return;

            var input = Controller.Input;
            Vector3 wish = Controller.CameraRelativeInput();
            float intoWall = Vector3.Dot(wish, -_ledge.WallNormal);
            bool jump = input.IsJumpBuffered(tuning.jumpBufferTime);

            if (jump && intoWall < -ForwardInputDot)
            {
                input.ConsumeJump(tuning.jumpBufferTime);
                Drop();
                return;
            }

            bool jumpAlone = jump && Time.time - input.LastJumpPressTime >= tuning.hangDropGraceTime;
            if (jumpAlone || intoWall > ForwardInputDot)
            {
                input.ConsumeJump(tuning.jumpBufferTime);
                Controller.ClimbUpStateInstance.Begin(_ledge);
            }
        }

        private bool PoseSettled()
        {
            bool inPose = Controller.AnimBridge.IsInState(PlayerAnimatorBridge.StateLedgeHang, out _);
            bool ikFree = Controller.HandIK == null || Controller.HandIK.IsFullyReleased;
            return inPose && ikFree;
        }

        private void Calibrate()
        {
            _calibrated = true;
            var bridge = Controller.AnimBridge;

            if (!_hasLearned && bridge.LeftHand != null && bridge.RightHand != null)
            {
                Vector3 root = Controller.transform.position;
                Vector3 hands = (bridge.LeftHand.position + bridge.RightHand.position) * 0.5f;
                _learnedDrop = hands.y - root.y;
                _learnedWallOffset = Vector3.Dot(hands - root, -_ledge.WallNormal);
                _hasLearned = true;

                _hangPos = _ledge.EdgePoint + _ledge.WallNormal * _learnedWallOffset - Vector3.up * _learnedDrop;
                Controller.Motor.Teleport(_hangPos, _hangRot);
#if UNITY_EDITOR
                Debug.Log($"[LedgeHangState] Asılma pozu ölçüldü: hangDropBelowLedge={_learnedDrop:F2}, hangWallOffset={_learnedWallOffset:F2}");
#endif
            }

            Vector3 side = Vector3.Cross(Vector3.up, _ledge.WallNormal) * Controller.Tuning.hangHandSpacing;
            if (Controller.HandIK != null)
                Controller.HandIK.SetTargets(_ledge.EdgePoint + side, _ledge.EdgePoint - side, _hangRot);
        }

        private void Drop()
        {
            Controller.AirborneStateInstance.SetLedgeCooldown(Controller.Tuning.ledgeRegrabCooldown);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateFall, AnimFade);
            Controller.ChangeState(Controller.AirborneStateInstance);
        }

        public override void Exit()
        {
            if (Controller.HandIK != null) Controller.HandIK.Release();
        }
    }
}
