using UnityEngine;
using Velum.Interaction;

namespace Velum.Player
{
    public class ThrowState : PlayerState
    {
        public override MotionMode Motion => MotionMode.GroundVelocity;
        public override Vector3 GroundVelocity => Controller.transform.right * _strafe;
        public override float HorizontalSpeed => Mathf.Abs(_strafe);

        private const float EnterFade = 0.15f;
        private const float InputSmoothTime = 0.1f;
        private const float MaxThrowDuration = 4f;

        private enum Phase { Aiming, Throwing }

        private Phase _phase;
        private bool _quick;
        private int _throwHash;
        private float _releaseTime;
        private bool _released;
        private bool _launchPending;
        private float _strafe;
        private float _strafeInput;
        private float _strafeVelocity;
        private float _elapsed;

        public ThrowableStone Held { get; private set; }
        public bool IsHolding => Held != null && Held.IsHeld;

        public bool IsAiming => Controller.CurrentState == this && _phase == Phase.Aiming;

        public void Hold(ThrowableStone stone, Transform hand)
        {
            Held = stone;
            stone.Attach(hand);
        }

        public void BeginAim()
        {
            _quick = false;
            Controller.ChangeState(this);
        }

        public void BeginQuickThrow()
        {
            _quick = true;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            _strafe = 0f;
            _strafeInput = 0f;
            _strafeVelocity = 0f;
            _released = false;
            _elapsed = 0f;

            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetLean(0f);
            Controller.AnimBridge.SetMove(0f, 0f);
            Controller.AnimBridge.SetActionRate(1f);

            if (_quick)
                StartThrow(PlayerAnimatorBridge.StateThrowSingle, Controller.Tuning.throwSingleReleaseNormalizedTime);
            else
            {
                _phase = Phase.Aiming;
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateThrowStart, EnterFade);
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
            if ((inState && t >= tuning.throwExitNormalizedTime) || _elapsed > MaxThrowDuration) Finish();
        }

        private void TickAim(PlayerTuning tuning)
        {
            var input = Controller.Input;
            if (input.ConsumeThrow(tuning.throwBufferTime))
            {
                StartThrow(PlayerAnimatorBridge.StateThrowFar, tuning.throwReleaseNormalizedTime);
                return;
            }

            if (!input.AimHeld)
            {
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateThrowCancel, Controller.Tuning.actionExitFade);
                Controller.ChangeState(Controller.GroundedStateInstance);
                Controller.GroundedStateInstance.ClearMomentum(true);
                return;
            }

            _strafeInput = Mathf.SmoothDamp(_strafeInput, input.MoveInput.x, ref _strafeVelocity, InputSmoothTime);
            if (Mathf.Abs(_strafeInput) < 0.02f) _strafeInput = 0f;
            _strafe = _strafeInput * tuning.strafeSpeed;
            Controller.AnimBridge.SetMove(_strafeInput, 0f);
        }

        private void StartThrow(int stateHash, float releaseTime)
        {
            _phase = Phase.Throwing;
            _throwHash = stateHash;
            _releaseTime = releaseTime;
            _strafe = 0f;
            _strafeInput = 0f;
            Controller.AnimBridge.SetMove(0f, 0f);
            Controller.AnimBridge.CrossFade(stateHash, EnterFade);
        }

        private void Release()
        {
            _released = true;
            if (!IsHolding) return;
            _launchPending = true;
        }

        public void SyncHeldVisibility()
        {
            if (Held == null || !Held.IsHeld) return;
            Held.SetHeldVisible(true);
        }

        public void FlushRelease()
        {
            if (!_launchPending) return;
            _launchPending = false;
            if (!IsHolding) return;

            var tuning = Controller.Tuning;
            Vector3 origin = Held.transform.position;
            Vector3 target = ThrowAim.AimPoint(Controller, tuning.throwMaxDistance);
            float g = -Physics.gravity.y;
            Held.Launch(LaunchVelocity(origin, target, tuning.throwSpeed, g));
            Held = null;
        }

        private static Vector3 LaunchVelocity(Vector3 from, Vector3 to, float speed, float g)
        {
            Vector3 delta = to - from;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float d = flat.magnitude;
            if (d < 0.01f || g <= 0f) return delta.normalized * speed;

            Vector3 dir = flat / d;
            float h = delta.y;
            float v2 = speed * speed;
            float disc = v2 * v2 - g * (g * d * d + 2f * h * v2);
            float angle = disc >= 0f ? Mathf.Atan((v2 - Mathf.Sqrt(disc)) / (g * d)) : Mathf.PI * 0.25f;
            return (dir * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed;
        }

        private void Finish()
        {
            bool moving = Controller.Input.MoveInput.sqrMagnitude > 0.01f;
            Controller.AnimBridge.CrossFade(moving ? PlayerAnimatorBridge.StateLocomotion : PlayerAnimatorBridge.StateIdle, Controller.Tuning.actionExitFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum(true);
        }

        public override void Exit()
        {
            _strafe = 0f;
            Controller.AnimBridge.SetMove(0f, 0f);
        }
    }
}
