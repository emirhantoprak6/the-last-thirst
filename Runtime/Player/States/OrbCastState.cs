using UnityEngine;

namespace Velum.Player
{
    public class OrbCastState : PlayerState
    {
        public override MotionMode Motion => MotionMode.GroundVelocity;
        public override Vector3 GroundVelocity => Controller.transform.right * _strafe;
        public override float HorizontalSpeed => Mathf.Abs(_strafe);

        private const float InputSmoothTime = 0.1f;
        private const float MaxThrowDuration = 4f;
        private const float QuickFadeNormalized = 0.08f;
        private const float ChainAimFade = 0.1f;

        private enum Phase { Aiming, Throwing }

        private Phase _phase;
        private bool _quick;
        private int _throwHash;
        private float _releaseTime;
        private bool _released;
        private float _strafe;
        private float _strafeInput;
        private float _strafeVelocity;
        private float _elapsed;

        public bool IsAiming => Controller.CurrentState == this && _phase == Phase.Aiming;

        public void BeginAim()
        {
            _quick = false;
            Controller.ChangeState(this);
        }

        public void BeginQuickCast()
        {
            _quick = true;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            _strafe = 0f;
            _strafeInput = 0f;
            _strafeVelocity = 0f;
            _released = false;
            _elapsed = 0f;

            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetLean(0f);
            Controller.AnimBridge.SetMove(0f, 0f);
            Controller.AnimBridge.SetActionRate(tuning.orbThrowRate);
            if (Controller.Orb != null) Controller.Orb.BeginPalm();

            if (_quick)
                StartQuickThrow(tuning);
            else
            {
                _phase = Phase.Aiming;
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateThrowStart, tuning.orbEnterFade);
            }
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;
            ThrowAim.FaceCamera(Controller, tuning.throwAimTurnSpeed, dt);

            if (_phase == Phase.Aiming)
            {
                TickAim(tuning);
                return;
            }

            _elapsed += dt;
            bool inState = Controller.AnimBridge.IsInState(_throwHash, out float t);
            if (inState && !_released && t >= _releaseTime) Release();

            if (inState && _released && t >= _releaseTime + tuning.orbRecoverAfterRelease && TryRecover(tuning)) return;

            if ((inState && _released && t >= tuning.orbExitNormalizedTime) || _elapsed > MaxThrowDuration) AfterThrow(tuning);
        }

        private void TickAim(PlayerTuning tuning)
        {
            var input = Controller.Input;
            OrbCaster orb = Controller.Orb;
            if (orb != null && orb.Ready && input.ConsumeThrow(tuning.throwBufferTime))
            {
                StartFarThrow(tuning, tuning.orbEnterFade);
                return;
            }

            if (orb != null && !orb.HasSpark) input.ConsumeThrow(tuning.throwBufferTime);

            if (!input.AimHeld)
            {
                if (orb != null) orb.CancelPalm();
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateThrowCancel, tuning.orbExitFade);
                Controller.ChangeState(Controller.GroundedStateInstance);
                Controller.GroundedStateInstance.ClearMomentum(true);
                return;
            }

            _strafeInput = Mathf.SmoothDamp(_strafeInput, input.MoveInput.x, ref _strafeVelocity, InputSmoothTime);
            if (Mathf.Abs(_strafeInput) < 0.02f) _strafeInput = 0f;
            _strafe = _strafeInput * tuning.strafeSpeed;
            Controller.AnimBridge.SetMove(_strafeInput, 0f);
        }

        private void StartFarThrow(PlayerTuning tuning, float fade)
        {
            BeginThrowPhase(PlayerAnimatorBridge.StateThrowFar, tuning.throwReleaseNormalizedTime);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateThrowFar, fade);
        }

        private void StartQuickThrow(PlayerTuning tuning)
        {
            BeginThrowPhase(PlayerAnimatorBridge.StateThrowSingle, tuning.throwSingleReleaseNormalizedTime);
            float start = Mathf.Clamp(tuning.throwSingleWindupEndNormalizedTime * tuning.orbQuickSkip, 0f, tuning.throwSingleReleaseNormalizedTime * 0.9f);
            Controller.AnimBridge.CrossFadeAt(PlayerAnimatorBridge.StateThrowSingle, QuickFadeNormalized, start);
        }

        private void BeginThrowPhase(int stateHash, float releaseTime)
        {
            _phase = Phase.Throwing;
            _throwHash = stateHash;
            _releaseTime = releaseTime;
            _released = false;
            _elapsed = 0f;
            _strafe = 0f;
            _strafeInput = 0f;
            Controller.AnimBridge.SetMove(0f, 0f);
        }

        private void Release()
        {
            _released = true;

            if (Controller.Orb != null) Controller.Orb.QueueLaunch();
        }

        private bool TryRecover(PlayerTuning tuning)
        {
            var input = Controller.Input;
            OrbCaster orb = Controller.Orb;

            if (orb != null && orb.Ready && input.ConsumeThrow(tuning.throwBufferTime))
            {
                if (input.AimHeld) StartFarThrow(tuning, ChainAimFade);
                else StartQuickThrow(tuning);
                orb.BeginPalm();
                return true;
            }

            bool aimBack = input.AimHeld && orb != null && orb.HasSpark;
            if (!aimBack && input.MoveInput.sqrMagnitude > 0.01f)
            {
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateLocomotion, tuning.orbCancelFade);
                Controller.ChangeState(Controller.GroundedStateInstance);
                Controller.GroundedStateInstance.ClearMomentum(true);
                return true;
            }
            return false;
        }

        private void AfterThrow(PlayerTuning tuning)
        {
            var input = Controller.Input;

            if (input.AimHeld && Controller.Orb != null && Controller.Orb.HasSpark)
            {
                _phase = Phase.Aiming;
                _released = false;
                _elapsed = 0f;
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateThrowAim, tuning.orbEnterFade);
                Controller.Orb.BeginPalm();
                return;
            }
            bool moving = input.MoveInput.sqrMagnitude > 0.01f;
            Controller.AnimBridge.CrossFade(moving ? PlayerAnimatorBridge.StateLocomotion : PlayerAnimatorBridge.StateIdle, tuning.orbExitFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum(true);
        }

        public override void Exit()
        {
            _strafe = 0f;
            Controller.AnimBridge.SetMove(0f, 0f);
            if (!_released && Controller.Orb != null) Controller.Orb.CancelPalm();
        }
    }
}
