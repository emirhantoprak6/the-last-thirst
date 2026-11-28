using UnityEngine;
using Velum.Core;
using Velum.Interaction;

namespace Velum.Player
{
    public class GroundedState : PlayerState
    {
        public override MotionMode Motion => MotionMode.GroundVelocity;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Grounded;

        public override Vector3 GroundVelocity
            => CurrentWorldMove * (CurrentSpeedMps * SpeedMultiplier * WindState.SpeedMultiplier) + WindPushback();

        private Vector3 WindPushback()
        {
            Vector3 push = WindState.PushVelocity;
            if (push.sqrMagnitude < 0.0001f || WindState.IsSheltered) return Vector3.zero;
            var gust = RegenerationSettings.Active.gust;
            Vector3 probe = Controller.transform.position + push.normalized * gust.edgeProbeDistance + Vector3.up;
            bool ground = Physics.Raycast(probe, Vector3.down, 2.5f, Controller.Tuning.groundLayer, QueryTriggerInteraction.Ignore);
            return ground ? push : Vector3.zero;
        }

        public override float HorizontalSpeed => CurrentSpeedMps * SpeedMultiplier * WindState.SpeedMultiplier;

        public Vector3 CurrentWorldMove { get; private set; }

        private const float Turn180Fade = 0.12f;
        private const float RestSpeed = 0.05f;

        private Vector2 _smoothedInput;
        private Vector2 _inputVelocity;

        private float _coyoteTimer;
        private bool _coyoteActive;

        private float _lastSpeed;

        private float _moveHoldTimer;
        private float _runMomentum;
        private float _sprintMomentum;
        private bool _wasSharpTurn;
        private bool _hadInput;

        private float _shiftHoldTimer;
        private bool _autoRunLatched;

        private float _walkLockTimer;

        private float _stopTimer;
        private float _stopStartSpeed;
        private float _speedBeforeRelease;

        private float _pivotTimer;

        private float _lean;
        private float _leanVelocity;

        private bool _turningInPlace;
        private bool _turn180;
        private float _turnInPlaceRate;

        private float _idleTimer;
        private float _nextFidgetDelay;
        private int _lastFidget = -1;

        public bool IsSharpTurning => _wasSharpTurn;

        public float CurrentSpeedMps { get; private set; }

        private float _intendedSpeedMps;

        private float _controlLockTimer;

        public float SpeedMultiplier { get; private set; } = 1f;

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            Vector2 rawInput = Controller.Input != null ? Controller.Input.MoveInput : Vector2.zero;

            if (rawInput.sqrMagnitude <= 0.01f) ResetAutoRun();
            bool sprintHeld = Controller.Input != null && (Controller.Input.SprintHeld || _autoRunLatched) && _walkLockTimer <= 0f;
            if (rawInput.sqrMagnitude > 0.01f)
            {
                _smoothedInput = rawInput;
                _lastSpeed = 1f;
                _moveHoldTimer = tuning != null ? tuning.startupTime : 0f;
                _runMomentum = sprintHeld ? 1f : 0f;
            }
            else
            {
                _smoothedInput = Vector2.zero;
                _lastSpeed = 0f;
                _moveHoldTimer = 0f;
                _runMomentum = 0f;
            }

            if (!sprintHeld || rawInput.sqrMagnitude <= 0.01f) _sprintMomentum = 0f;
            _inputVelocity = Vector2.zero;
            _coyoteTimer = 0f;
            _coyoteActive = false;
            _controlLockTimer = 0f;
            SpeedMultiplier = 1f;
            _stopTimer = 0f;
            _pivotTimer = 0f;
            _hadInput = rawInput.sqrMagnitude > 0.01f;
            _lean = 0f;
            _leanVelocity = 0f;
            EndTurnInPlace();
            ResetFidgetTimer();

            Controller.Motor.AirVelocity = Vector3.zero;
            Controller.AnimBridge.SetTimeInAir(0f);
            Controller.AnimBridge.SetLean(0f);
        }

        public void ClearMomentum(bool keepDirection = false)
        {
            _smoothedInput = keepDirection && Controller.Input != null ? Controller.Input.MoveInput : Vector2.zero;
            _inputVelocity = Vector2.zero;
            _moveHoldTimer = 0f;
            _runMomentum = 0f;
            _sprintMomentum = 0f;
            _lastSpeed = 0f;
            _hadInput = false;
            CurrentSpeedMps = 0f;
            _intendedSpeedMps = 0f;
            if (!keepDirection) ResetAutoRun();
        }

        public void LockToWalk(float duration)
        {
            _walkLockTimer = Mathf.Max(_walkLockTimer, duration);
            ResetAutoRun();
        }

        private void ResetAutoRun()
        {
            _shiftHoldTimer = 0f;
            _autoRunLatched = false;
        }

        public override void Tick()
        {
            if (_recovering && TickLandRecovery()) return;

            if (_controlLockTimer > 0f)
            {
                _controlLockTimer -= Time.deltaTime;
                if (_controlLockTimer <= 0f) SpeedMultiplier = 1f;

                if (SpeedMultiplier <= 0f)
                {
                    Controller.AnimBridge.SetSpeed(0f);
                    Controller.AnimBridge.SetMove(0f, 0f);

                    CheckGrounded();
                    return;
                }
            }

            HandleMovement();
            if (TryInteract()) return;
            if (TryThrow()) return;
            if (TryCrouchOrSlide()) return;
            if (TryEnterZone()) return;
            HandleJumpInput();
            if (Controller.CurrentState != this) return;
            CheckGrounded();
            if (Controller.CurrentState != this) return;
            UpdateFidget();
        }

        private void HandleMovement()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;
            Vector2 rawInput = Controller.Input.MoveInput;
            bool hasInput = rawInput.sqrMagnitude > 0.01f;
            bool sprintHeld = PlayerSense.ListenHeld ? false : UpdateAutoRun(hasInput, tuning, dt);

            if (hasInput)
            {
                _moveHoldTimer += dt;
                _stopTimer = 0f;
            }
            else
            {
                _moveHoldTimer = 0f;
            }

            float rise = tuning.accelerationTime > 0.0001f ? dt / tuning.accelerationTime : 1f;
            float fall = tuning.runToWalkTime > 0.0001f ? dt / tuning.runToWalkTime : 1f;
            _runMomentum = Mathf.MoveTowards(_runMomentum, sprintHeld ? 1f : 0f, sprintHeld ? rise : fall);

            bool sprinting = sprintHeld && _runMomentum >= 1f && tuning.sprintAccelerationTime > 0.0001f;
            float sprintRise = tuning.sprintAccelerationTime > 0.0001f ? dt / tuning.sprintAccelerationTime : 1f;
            _sprintMomentum = Mathf.MoveTowards(_sprintMomentum, sprinting ? 1f : 0f, sprinting ? sprintRise : fall);

            _smoothedInput = Vector2.SmoothDamp(
                _smoothedInput,
                rawInput,
                ref _inputVelocity,
                tuning.inputSmoothTime
            );

            if (!hasInput && _smoothedInput.sqrMagnitude < 0.02f)
            {
                _smoothedInput = Vector2.zero;
                _runMomentum = 0f;
                _sprintMomentum = 0f;
            }

            Transform camT = Controller.CameraTransform;
            Vector3 camForward = camT != null
                ? Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized
                : Controller.transform.forward;
            Vector3 camRight = camT != null
                ? Vector3.ProjectOnPlane(camT.right, Vector3.up).normalized
                : Controller.transform.right;

            Vector3 inputWorldMove = camForward * _smoothedInput.y + camRight * _smoothedInput.x;
            Vector3 rawWorldMove = camForward * rawInput.y + camRight * rawInput.x;
            float inputMagnitude = Mathf.Clamp01(inputWorldMove.magnitude);

            Vector3 localMove = Controller.transform.InverseTransformDirection(inputWorldMove);
            Controller.AnimBridge.SetMove(localMove.x, localMove.z);

            float yawBefore = Controller.transform.eulerAngles.y;

            if (HandleTurnInPlace(hasInput, rawWorldMove, tuning, dt))
            {
                CurrentSpeedMps = 0f;
                _intendedSpeedMps = 0f;
                _wasSharpTurn = false;
                _stopTimer = 0f;
                _speedBeforeRelease = 0f;
                FinishMovementFrame(hasInput, 0f, tuning, yawBefore, dt);
                return;
            }

            float startupWeight = tuning.startupTime > 0.0001f
                ? Mathf.Clamp01(_moveHoldTimer / tuning.startupTime)
                : 1f;
            float walkRunBlend = Mathf.Lerp(tuning.walkBlendThreshold, 1f, _runMomentum)
                                 + (tuning.sprintBlendThreshold - 1f) * _sprintMomentum;
            walkRunBlend *= hasInput ? startupWeight : 1f;
            float normalizedSpeed = inputMagnitude > 0.001f ? inputMagnitude * walkRunBlend : 0f;

            if (inputMagnitude > 0.05f)
            {
                float alignment = Mathf.Clamp01(Vector3.Dot(Controller.transform.forward, inputWorldMove / inputMagnitude));
                float turnBrake = Mathf.Lerp(tuning.pivotMinSpeedFactor, 1f, alignment);

                float turnSpeed = normalizedSpeed > 0.6f ? tuning.turnSpeedRun
                    : normalizedSpeed > 0.15f ? tuning.turnSpeedWalk
                    : tuning.turnSpeedIdle;

                float angle = Vector3.SignedAngle(
                    Controller.transform.forward,
                    inputWorldMove,
                    Vector3.up
                );
                Controller.AnimBridge.SetTurnAngle(angle);

                bool sharpTurn = Mathf.Abs(angle) > tuning.sharpTurnAngleThreshold;
                if (sharpTurn)
                {
                    turnSpeed *= tuning.sharpTurnSpeedMultiplier;
                    if (!_wasSharpTurn && CurrentSpeedMps >= tuning.pivotAnimMinSpeed)
                    {
                        Controller.AnimBridge.TriggerPivot(Mathf.Sign(angle));
                        _pivotTimer = tuning.pivotTurnDuration;
                        if (Controller.MovementVfx != null) Controller.MovementVfx.PlaySkidBurst();
                    }
                }
                _wasSharpTurn = sharpTurn;

                if (_pivotTimer > 0f)
                {
                    _pivotTimer -= dt;
                    turnSpeed = Mathf.Max(turnSpeed, 180f / Mathf.Max(0.05f, tuning.pivotTurnDuration));
                }

                Quaternion target = Quaternion.LookRotation(inputWorldMove, Vector3.up);
                Controller.transform.rotation = Quaternion.RotateTowards(
                    Controller.transform.rotation,
                    target,
                    turnSpeed * dt
                );

                _intendedSpeedMps = NormalizedToMps(normalizedSpeed, tuning);
                CurrentSpeedMps = _intendedSpeedMps * turnBrake;
            }
            else
            {
                CurrentSpeedMps = 0f;
                _intendedSpeedMps = 0f;
                _wasSharpTurn = false;
            }

            HandleStop(hasInput, tuning);
            FinishMovementFrame(hasInput, inputMagnitude, tuning, yawBefore, dt);
        }

        private bool UpdateAutoRun(bool hasInput, PlayerTuning tuning, float dt)
        {
            if (_walkLockTimer > 0f) _walkLockTimer -= dt;

            if (!hasInput)
            {
                ResetAutoRun();
                return false;
            }

            bool shift = Controller.Input.SprintHeld;
            if (shift && tuning.autoRunHoldTime > 0f)
            {
                _shiftHoldTimer += dt;
                if (_shiftHoldTimer >= tuning.autoRunHoldTime) _autoRunLatched = true;
            }
            else
            {
                _shiftHoldTimer = 0f;
            }

            return _walkLockTimer <= 0f && (shift || _autoRunLatched);
        }

        private void FinishMovementFrame(bool hasInput, float inputMagnitude, PlayerTuning tuning, float yawBefore, float dt)
        {
            Controller.AnimBridge.SetSpeed(MpsToNormalized(CurrentSpeedMps, tuning));

            float playRate = CurrentSpeedMps < tuning.walkSpeed && tuning.walkSpeed > 0.0001f
                ? Mathf.Max(tuning.minLocomotionPlayRate, CurrentSpeedMps / tuning.walkSpeed)
                : 1f;
            Controller.AnimBridge.SetLocomotionRate(playRate);

            UpdateLean(tuning, yawBefore, dt);

            Controller.AnimBridge.SetHasMoveInput(hasInput);
            _hadInput = hasInput;
            _lastSpeed = inputMagnitude;

            CurrentWorldMove = Controller.transform.forward;
        }

        private static float NormalizedToMps(float n, PlayerTuning t)
        {
            float w = Mathf.Max(0.0001f, t.walkBlendThreshold);
            if (n <= w) return (n / w) * t.walkSpeed;
            if (n <= 1f) return Mathf.Lerp(t.walkSpeed, t.runSpeed, (n - w) / (1f - w));
            float s = Mathf.Max(1.0001f, t.sprintBlendThreshold);
            return Mathf.Lerp(t.runSpeed, t.sprintSpeed, (n - 1f) / (s - 1f));
        }

        internal static float MpsToNormalized(float mps, PlayerTuning t)
        {
            float w = t.walkBlendThreshold;
            if (mps <= t.walkSpeed) return t.walkSpeed > 0.0001f ? (mps / t.walkSpeed) * w : 0f;
            if (mps <= t.runSpeed)
            {
                float range = Mathf.Max(0.0001f, t.runSpeed - t.walkSpeed);
                return Mathf.Lerp(w, 1f, (mps - t.walkSpeed) / range);
            }
            float sprintRange = Mathf.Max(0.0001f, t.sprintSpeed - t.runSpeed);
            return Mathf.Lerp(1f, t.sprintBlendThreshold, (mps - t.runSpeed) / sprintRange);
        }

        private void UpdateLean(PlayerTuning tuning, float yawBefore, float dt)
        {
            float target = 0f;
            if (dt > 0f && _pivotTimer <= 0f && !_wasSharpTurn && CurrentSpeedMps > tuning.walkSpeed * 0.5f)
            {
                float yawRate = Mathf.DeltaAngle(yawBefore, Controller.transform.eulerAngles.y) / dt;
                float speedT = Mathf.InverseLerp(tuning.walkSpeed, tuning.runSpeed, CurrentSpeedMps);
                float archRate = Mathf.Max(1f, Mathf.Lerp(tuning.walkArchTurnRate, tuning.runArchTurnRate, speedT));
                target = Mathf.Clamp(yawRate / archRate, -1f, 1f) * tuning.leanAmount;
            }
            _lean = Mathf.SmoothDamp(_lean, target, ref _leanVelocity, tuning.leanSmoothTime);
            Controller.AnimBridge.SetLean(_lean);
        }

        private bool HandleTurnInPlace(bool hasInput, Vector3 rawWorldMove, PlayerTuning tuning, float dt)
        {
            Transform t = Controller.transform;
            if (!_turningInPlace)
            {
                bool freshPress = hasInput && !_hadInput && CurrentSpeedMps < RestSpeed;
                if (!freshPress || rawWorldMove.sqrMagnitude < 0.01f) return false;

                float startAngle = Vector3.SignedAngle(t.forward, rawWorldMove, Vector3.up);
                if (Mathf.Abs(startAngle) < tuning.inPlaceTurnMinAngle) return false;

                _turningInPlace = true;
                _turn180 = Mathf.Abs(startAngle) >= tuning.inPlaceTurn180MinAngle;
                if (_turn180)
                {
                    _turnInPlaceRate = 180f / Mathf.Max(0.05f, tuning.turn180Duration);
                    Controller.AnimBridge.PlayTurn180(Mathf.Sign(startAngle), Turn180Fade);
                }
                else
                {
                    _turnInPlaceRate = tuning.inPlaceTurnSpeed;
                    float clipRate = Mathf.Max(1f, tuning.idleTurnClipRate);
                    Controller.AnimBridge.SetIdleRate(Mathf.Max(1f, _turnInPlaceRate / clipRate));
                }
            }

            if (!hasInput || rawWorldMove.sqrMagnitude < 0.01f)
            {
                EndTurnInPlace();
                return false;
            }

            float angle = Vector3.SignedAngle(t.forward, rawWorldMove, Vector3.up);
            if (Mathf.Abs(angle) <= tuning.inPlaceTurnEndAngle)
            {
                EndTurnInPlace();
                return false;
            }

            Quaternion target = Quaternion.LookRotation(rawWorldMove, Vector3.up);
            t.rotation = Quaternion.RotateTowards(t.rotation, target, _turnInPlaceRate * dt);
            if (!_turn180) Controller.AnimBridge.SetTurnRate(Mathf.Sign(angle));
            Controller.AnimBridge.SetTurnAngle(angle);

            _moveHoldTimer = 0f;
            return true;
        }

        private void EndTurnInPlace()
        {
            _turningInPlace = false;
            _turn180 = false;
            Controller.AnimBridge.SetTurnRate(0f);
            Controller.AnimBridge.SetIdleRate(1f);
        }

        private void HandleStop(bool hasInput, PlayerTuning tuning)
        {
            if (!hasInput && _hadInput && _stopTimer <= 0f
                && MpsToNormalized(_speedBeforeRelease, tuning) >= tuning.stopSpeedThreshold)
            {
                _stopTimer = tuning.stopSlideDuration;
                _stopStartSpeed = _speedBeforeRelease;
                Controller.AnimBridge.TriggerStop();
            }

            if (_stopTimer > 0f)
            {
                _stopTimer -= Time.deltaTime;
                float t = tuning.stopSlideDuration > 0.0001f ? Mathf.Clamp01(_stopTimer / tuning.stopSlideDuration) : 0f;
                CurrentSpeedMps = _stopStartSpeed * t;
            }

            _speedBeforeRelease = CurrentSpeedMps;
        }

        private bool TryInteract()
        {
            if (!Controller.Input.ConsumeInteract(Controller.Tuning.interactBufferTime)) return false;
            if (!InteractionFinder.TryFindBest(Controller, out InteractionCandidate candidate)) return false;

            Controller.ApproachStateInstance.Begin(candidate);
            return true;
        }

        private bool TryThrow()
        {
            if (PlayerSense.ListenHeld) return false;
            var throwState = Controller.ThrowStateInstance;
            if (throwState.IsHolding)
            {
                if (Controller.Input.AimHeld)
                {
                    throwState.BeginAim();
                    return true;
                }
                if (Controller.Input.ConsumeThrow(Controller.Tuning.throwBufferTime))
                {
                    throwState.BeginQuickThrow();
                    return true;
                }
                return false;
            }
            return TryOrbCast();
        }

        private bool TryOrbCast()
        {
            OrbCaster orb = Controller.Orb;
            if (orb == null || !orb.isActiveAndEnabled) return false;
            if (Controller.Input.AimHeld)
            {
                if (!orb.HasSpark) return false;
                Controller.OrbCastStateInstance.BeginAim();
                return true;
            }
            if (orb.Ready && Controller.Input.ConsumeThrow(Controller.Tuning.throwBufferTime))
            {
                Controller.OrbCastStateInstance.BeginQuickCast();
                return true;
            }
            return false;
        }

        private bool TryCrouchOrSlide()
        {
            var tuning = Controller.Tuning;
            if (!Controller.Input.ConsumeCrouch(tuning.crouchBufferTime)) return false;
            StartCrouchOrSlide(tuning);
            return true;
        }

        private void StartCrouchOrSlide(PlayerTuning tuning)
        {
            Controller.CrouchStateInstance.Begin();
        }

        private bool TryEnterZone()
        {
            var tuning = Controller.Tuning;
            Transform t = Controller.transform;
            Vector3 pos = t.position;

            if (CrouchZone.Find(pos) != null)
            {
                StartCrouchOrSlide(tuning);
                return true;
            }

            NarrowPassageZone narrow = NarrowPassageZone.Find(pos);
            if (narrow != null)
            {
                Controller.NarrowPassageStateInstance.Begin(narrow);
                return true;
            }

            LadderZone ladder = LadderZone.Find(pos);
            if (ladder == null) return false;
            if (pos.y > ladder.BottomY + 1.2f) return false;

            Vector3 wish = Controller.CameraRelativeInput();
            float forwardDot = Vector3.Dot(t.forward, ladder.Facing);
            float wishDot = wish.sqrMagnitude > 0.01f ? Vector3.Dot(wish, ladder.Facing) : forwardDot;
            if (wishDot < tuning.ladderEnterDot * 0.5f && forwardDot < 0.25f) return false;

            Controller.LadderStateInstance.Begin(ladder);
            return true;
        }

        private void UpdateFidget()
        {
            var tuning = Controller.Tuning;
            bool active = _hadInput || CurrentSpeedMps > 0.01f || _turningInPlace;
            if (active)
            {
                ResetFidgetTimer();
                return;
            }
            if (tuning.idleFidgetCount <= 0 || !Controller.AnimBridge.IsInState(PlayerAnimatorBridge.StateIdle, out _)) return;

            _idleTimer += Time.deltaTime;
            if (_idleTimer < _nextFidgetDelay) return;

            int count = tuning.idleFidgetCount;
            int index = Random.Range(0, count);
            if (count > 1 && index == _lastFidget) index = (index + 1) % count;
            _lastFidget = index;
            Controller.AnimBridge.TriggerFidget(index);
            ResetFidgetTimer();
        }

        private void ResetFidgetTimer()
        {
            var tuning = Controller.Tuning;
            _idleTimer = 0f;
            _nextFidgetDelay = tuning != null ? Random.Range(tuning.idleFidgetMinDelay, tuning.idleFidgetMaxDelay) : 10f;
        }

        private void HandleJumpInput()
        {
            var tuning = Controller.Tuning;
            if (!Controller.Input.IsJumpBuffered(tuning.jumpBufferTime)) return;

            if (Controller.Probe.TryFindLedge(out LedgeInfo ledge))
            {
                Controller.Input.ConsumeJump(tuning.jumpBufferTime);
                Controller.LedgeHangStateInstance.Begin(ledge, true);
                return;
            }

            LadderZone nearbyLadder = LadderZone.Find(Controller.transform.position);
            if (nearbyLadder != null)
            {
                Vector3 p = Controller.transform.position;
                if (p.y <= nearbyLadder.BottomY + 1.2f && Vector3.Dot(Controller.transform.forward, nearbyLadder.Facing) > 0.2f)
                {
                    Controller.Input.ConsumeJump(tuning.jumpBufferTime);
                    Controller.LadderStateInstance.Begin(nearbyLadder);
                    return;
                }
            }

            bool isRunning = _runMomentum > 0.35f && _intendedSpeedMps > (tuning.walkSpeed + 0.3f) && Controller.Input.MoveInput.sqrMagnitude > 0.1f;
            if (!isRunning)
            {
                Controller.Input.ConsumeJump(tuning.jumpBufferTime);
                return;
            }

            Controller.Input.ConsumeJump(tuning.jumpBufferTime);

            float jumpHeight = tuning.jumpHeightRun;
            float jumpVelocity = Mathf.Sqrt(2f * jumpHeight * -tuning.gravity);

            Controller.Motor.SetVerticalVelocity(jumpVelocity);

            Vector3 rootVel = Controller.Motor.GetAverageHorizontalRootVelocity();
            if (rootVel.sqrMagnitude < 4.0f)
                rootVel = Controller.transform.forward * Mathf.Max(_intendedSpeedMps, tuning.runSpeed * 0.9f);
            else
                rootVel = rootVel.normalized * Mathf.Max(rootVel.magnitude, _intendedSpeedMps);
            Controller.Motor.AirVelocity = rootVel;

            Controller.AnimBridge.TriggerJump();
            Controller.AirborneStateInstance.BeginJump();
        }

        private void CheckGrounded()
        {
            if (!Controller.Motor.IsGrounded)
            {
                if (!_coyoteActive)
                {
                    _coyoteActive = true;
                    _coyoteTimer = Controller.Tuning.coyoteTime;
                }

                _coyoteTimer -= Time.deltaTime;
                if (_coyoteTimer <= 0f)
                {
                    Controller.Motor.AirVelocity = Controller.Motor.GetAverageHorizontalRootVelocity();
                    Controller.ChangeState(Controller.AirborneStateInstance);
                }
            }
            else
            {
                _coyoteActive = false;
                _coyoteTimer = 0f;
            }
        }

        public void ApplyLandLock(float duration, float speedMultiplier)
        {
            _controlLockTimer = duration;
            SpeedMultiplier = duration > 0f ? speedMultiplier : 1f;
        }

        private bool _recovering;
        private int _recoverHash;
        private float _recoverNormalized;
        private float _recoverElapsed;
        private bool _recoverEntered;
        private bool _recoverSlides;
        private float _recoverStartSpeed;
        private bool _recoverWarned;

        public void BeginLandRecovery(int stateHash, float recoverNormalized, Vector3 airVelocity, bool slide)
        {
            _recovering = true;
            _recoverHash = stateHash;
            _recoverNormalized = recoverNormalized;
            _recoverElapsed = 0f;
            _recoverEntered = false;
            _recoverSlides = slide;
            _recoverWarned = false;

            Vector3 flat = new Vector3(airVelocity.x, 0f, airVelocity.z);
            _recoverStartSpeed = slide ? flat.magnitude : 0f;
            if (flat.sqrMagnitude > 0.01f) CurrentWorldMove = flat.normalized;
            CurrentSpeedMps = _recoverStartSpeed;
            _intendedSpeedMps = 0f;
            _controlLockTimer = 0f;
            SpeedMultiplier = 1f;
            _smoothedInput = Vector2.zero;
            _inputVelocity = Vector2.zero;
            EndTurnInPlace();
        }

        private bool TickLandRecovery()
        {
            var tuning = Controller.Tuning;
            _recoverElapsed += Time.deltaTime;
            Controller.Input.ClearBufferedPresses();

            bool inState = Controller.AnimBridge.IsInState(_recoverHash, out float normalized);
            if (inState) _recoverEntered = true;

            bool release;
            if (_recoverElapsed > tuning.landRecoverMaxTime)
            {
                release = true;
                if (!_recoverWarned)
                {
                    _recoverWarned = true;
                    Debug.LogWarning("[GroundedState] İniş kilidi 2 sn'yi aştı; bırakıldı (klip bekleniyordu).", Controller);
                }
            }
            else if (!_recoverEntered) release = _recoverElapsed > tuning.landRecoverEnterTimeout;
            else if (inState) release = normalized >= _recoverNormalized;
            else release = true;

            if (release)
            {
                _recovering = false;
                SpeedMultiplier = 1f;

                ClearMomentum(true);
                return false;
            }

            if (_recoverSlides)
            {
                float slide = tuning.stopSlideDuration > 0.0001f ? Mathf.Clamp01(_recoverElapsed / tuning.stopSlideDuration) : 1f;
                CurrentSpeedMps = _recoverStartSpeed * (1f - slide);
                SpeedMultiplier = 1f;
            }
            else
            {
                CurrentSpeedMps = 0f;
                SpeedMultiplier = 0f;
            }

            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetMove(0f, 0f);

            CheckGrounded();
            return true;
        }

        public override void Exit()
        {
            _recovering = false;
            SpeedMultiplier = 1f;
            EndTurnInPlace();
            Controller.AnimBridge.SetLean(0f);
        }
    }
}
