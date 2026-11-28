using UnityEngine;

namespace Velum.Player
{
    public class ClimbUpState : PlayerState
    {
        public override MotionMode Motion => MotionMode.RootMotion;

        private const float ExitFade = 0.2f;
        private const float MaxDuration = 6f;

        private LedgeInfo _ledge;
        private Vector3 _standPoint;
        private Quaternion _standRot;
        private bool _matchStarted;
        private float _elapsed;
        private float _blendIn;

        public void Begin(LedgeInfo ledge, float blendIn = 0f)
        {
            _ledge = ledge;
            _blendIn = blendIn;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            _standPoint = _ledge.EdgePoint - _ledge.WallNormal * tuning.climbEndInset + Vector3.up * _ledge.TopRise;
            _standRot = Quaternion.LookRotation(-_ledge.WallNormal, Vector3.up);
            _matchStarted = false;
            _elapsed = 0f;

            Controller.Motor.ResetVelocities();
            Controller.Motor.SetCollisionEnabled(false);
            Controller.Motor.SetRootMotion(true);
            if (_blendIn > 0f)
                Controller.AnimBridge.CrossFadeAt(PlayerAnimatorBridge.StateClimbUp, _blendIn, tuning.hangPoseNormalizedTime);
            else
                Controller.AnimBridge.PlayAt(PlayerAnimatorBridge.StateClimbUp, tuning.hangPoseNormalizedTime);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            _elapsed += Time.deltaTime;

            bool inState = Controller.AnimBridge.IsInState(PlayerAnimatorBridge.StateClimbUp, out float normalizedTime);

            if (inState && !_matchStarted && normalizedTime < tuning.climbMatchEnd)
            {
                Controller.AnimBridge.Animator.MatchTarget(
                    _standPoint, _standRot, AvatarTarget.Root,
                    new MatchTargetWeightMask(Vector3.one, 1f),
                    normalizedTime, tuning.climbMatchEnd);
                _matchStarted = true;
            }

            Controller.KeepBodyOutOfWall(-_ledge.WallNormal, true);

            if ((inState && normalizedTime >= tuning.climbExitNormalizedTime) || _elapsed > MaxDuration)
                Finish();
        }

        private void Finish()
        {
            Controller.Motor.Teleport(_standPoint, _standRot);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateIdle, ExitFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum();
            Controller.AirborneStateInstance.SetClimbCooldown(Controller.Tuning.postClimbGlideLock);
        }

        public override void Exit()
        {
            var animator = Controller.AnimBridge.Animator;
            if (animator.isMatchingTarget) animator.InterruptMatchTarget(false);
            Controller.Motor.SetRootMotion(false);
            Controller.Motor.SetCollisionEnabled(true);
        }
    }
}
