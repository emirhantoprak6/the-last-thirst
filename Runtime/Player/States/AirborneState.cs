using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    public class AirborneState : PlayerState
    {
        public override MotionMode Motion => MotionMode.Air;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Airborne;

        public override float HorizontalSpeed
            => new Vector3(Controller.Motor.AirVelocity.x, 0f, Controller.Motor.AirVelocity.z).magnitude;

        private const float LandClipFade = 0.07f;

        private float _ledgeCooldown;

        private float _climbGlideLockUntil;

        private float _launchY;
        private float _highestY;
        private bool _hasPeaked;
        private float _timeInAir;

        private bool _controlledJump;

        private float _groundedHoldTimer;

        public float TimeInAir => _timeInAir;
        public bool CanLand => IsInLandWindow && _groundedHoldTimer >= Controller.Tuning.canLandBuffer;

        private bool IsInLandWindow => _timeInAir >= Controller.Tuning.landMinAirTime
            && Controller.Motor.IsGrounded && Controller.Motor.VerticalVelocity <= 0f;

        public void BeginJump()
        {
            _controlledJump = true;
            if (Controller.BodyReaction != null) Controller.BodyReaction.Takeoff();
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            _launchY = Controller.transform.position.y;
            _highestY = _launchY;
            _hasPeaked = false;
            _timeInAir = 0f;
            _groundedHoldTimer = 0f;

            if (!_controlledJump) Controller.AnimBridge.SetRunJump(false);
            Controller.AnimBridge.ClearLandTrigger();
        }

        public override void Exit() => _controlledJump = false;

        public void SetLedgeCooldown(float seconds) => _ledgeCooldown = seconds;

        public void SetClimbCooldown(float seconds) => _climbGlideLockUntil = Time.time + seconds;

        public override void Tick()
        {
            _timeInAir += Time.deltaTime;
            Controller.AnimBridge.SetTimeInAir(FallAnimTime());
            TrackPeak();
            if (_ledgeCooldown > 0f) _ledgeCooldown -= Time.deltaTime;

            if (TryGrabLedge()) return;
            if (TryStartGlide()) return;
            CheckLanding();
        }

        private float FallAnimTime()
        {
            if (!_controlledJump) return _timeInAir;
            var tuning = Controller.Tuning;
            bool fellFar = Controller.transform.position.y < _launchY - tuning.jumpFallDropHeight;
            return fellFar || _timeInAir >= tuning.jumpFallAnimDelay ? _timeInAir : 0f;
        }

        private bool TryGrabLedge()
        {
            if (_ledgeCooldown > 0f) return false;
            var tuning = Controller.Tuning;
            if (Controller.Motor.VerticalVelocity > tuning.ledgeGrabMaxUpVelocity) return false;
            if (Controller.Probe.TryFindLedge(out LedgeInfo ledge))
            {
                Controller.LedgeHangStateInstance.Begin(ledge);
                return true;
            }

            if (!Controller.Probe.TryFindLowLedge(out ledge)) return false;
            if (Controller.Probe.GroundDistance(tuning.ledgeLowGrabMinGroundGap) < tuning.ledgeLowGrabMinGroundGap) return false;

            Controller.LedgeHangStateInstance.Begin(ledge, true);
            return true;
        }

        private bool TryStartGlide()
        {
            if (!Controller.GlideUnlocked) return false;
            if (Time.time < _climbGlideLockUntil) return false;
            var tuning = Controller.Tuning;
            var input = Controller.Input;
            if (Controller.Motor.VerticalVelocity >= tuning.glideEnterMaxVerticalVelocity) return false;
            if (_timeInAir < tuning.glideMinAirTime) return false;
            if (!input.JumpHeld && !input.IsJumpBuffered(tuning.jumpBufferTime)) return false;
            if (Controller.Probe.GroundDistance(tuning.glideMinGroundDistance) < tuning.glideMinGroundDistance) return false;

            input.ConsumeJump(tuning.jumpBufferTime);
            Controller.ChangeState(Controller.GlideStateInstance);
            return true;
        }

        private void TrackPeak()
        {
            float currentY = Controller.transform.position.y;
            if (currentY > _highestY)
            {
                _highestY = currentY;
                _hasPeaked = false;
            }
            else if (!_hasPeaked && Controller.Motor.VerticalVelocity < 0f)
            {
                _hasPeaked = true;
            }
        }

        private void CheckLanding()
        {
            if (IsInLandWindow)
                _groundedHoldTimer += Time.deltaTime;
            else
                _groundedHoldTimer = 0f;

            if (!CanLand) return;

            float fallHeight = Mathf.Max(0f, _launchY - Controller.transform.position.y);

            var tuning = Controller.Tuning;
            float impactSpeed = -Controller.Motor.VerticalVelocity;
            Vector3 airVelocity = Controller.Motor.AirVelocity;
            bool moving = Controller.Input.MoveInput.sqrMagnitude > 0.01f;
            bool runJump = _controlledJump;
            bool airClip = Controller.AnimBridge.IsInAirClip();

            Controller.AnimBridge.TriggerLand(fallHeight);

            if (Controller.BodyReaction != null) Controller.BodyReaction.Land(impactSpeed);

            if (Controller.MovementVfx != null) Controller.MovementVfx.PlayLandBurst(fallHeight);

            VelumEvents.RaiseCameraJolt(Mathf.Min(0.2f, Mathf.Max(0f, impactSpeed) * tuning.landCameraJoltPerMps));

            Controller.ChangeState(Controller.GroundedStateInstance);

            var grounded = Controller.GroundedStateInstance;
            int landState = 0;
            if (fallHeight > tuning.hardLandHeight)
            {
                landState = PlayerAnimatorBridge.StateLandHard;
                grounded.BeginLandRecovery(landState, tuning.landRecoverHard, airVelocity, false);
            }
            else if (fallHeight > tuning.softLandHeight)
            {
                landState = moving ? PlayerAnimatorBridge.StateLandNormal2Walk : PlayerAnimatorBridge.StateLandNormal;
                grounded.BeginLandRecovery(landState, tuning.landRecoverNormal, airVelocity, false);
            }
            else if (runJump && moving)
            {
                landState = PlayerAnimatorBridge.StateRunLand2Run;
                grounded.ApplyLandLock(tuning.runLandDipTime, tuning.runLandSpeedDip);
            }
            else if (runJump)
            {
                landState = PlayerAnimatorBridge.StateRunLand;
                grounded.BeginLandRecovery(landState, tuning.landRecoverRun, airVelocity, true);
            }
            else
            {
                grounded.ApplyLandLock(0f, 1f);
            }

            if (!airClip)
            {
                Controller.AnimBridge.ClearLandTrigger();
                if (landState != 0) Controller.AnimBridge.CrossFade(landState, LandClipFade);
                else
                {
                    int cur = Controller.AnimBridge.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
                    if (cur == PlayerAnimatorBridge.StateCrouch || cur == PlayerAnimatorBridge.StateCrouchEnter)
                        Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateLocomotion, LandClipFade);
                }
            }
        }
    }
}
