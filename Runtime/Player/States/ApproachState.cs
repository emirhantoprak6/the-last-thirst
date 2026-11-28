using UnityEngine;
using Velum.Interaction;

namespace Velum.Player
{
    public class ApproachState : PlayerState
    {
        public override MotionMode Motion => MotionMode.GroundVelocity;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Grounded;
        public override Vector3 GroundVelocity => _velocity;
        public override float HorizontalSpeed => _velocity.magnitude;

        private const float DirectDistance = 0.15f;
        private const float DirectAngle = 10f;
        private const float SpeedRampTime = 0.25f;
        private const float WalkFullAngle = 30f;
        private const float WalkStopAngle = 100f;
        private const float ProgressEpsilon = 0.02f;
        private const float StuckArriveDistance = 0.3f;
        private const float StuckFallbackDistance = 1f;
        private const float AheadDistance = 0.35f;
        private const float ClipTurnMinAngle = 45f;
        private const float TurnDoneAngle = 3f;
        private const float TurnMaxTime = 1.5f;
        private const float Turn180Fade = 0.12f;
        private const float CancelFade = 0.15f;
        private const float IdleResetFade = 0.05f;

        private enum Phase { Walk, Turn }

        private InteractionCandidate _target;
        private Phase _phase;
        private Vector3 _velocity;
        private float _speedMps;
        private float _elapsed;
        private float _bestDistance;
        private float _stuckTimer;
        private float _turnTimer;
        private float _turnRate;
        private bool _turnUsesClip;
        private bool _turn180;

        public void Begin(in InteractionCandidate candidate)
        {
            _target = candidate;
            Vector3 flat = candidate.ApproachPos - Controller.transform.position;
            flat.y = 0f;
            Vector3 face = candidate.ApproachRot * Vector3.forward;
            if (flat.magnitude <= DirectDistance && Vector3.Angle(Controller.transform.forward, face) <= DirectAngle)
            {
                Handoff();
                return;
            }
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            _phase = Phase.Walk;
            _elapsed = 0f;
            _stuckTimer = 0f;
            _turnTimer = 0f;
            _velocity = Vector3.zero;
            _bestDistance = float.MaxValue;
            _turnUsesClip = false;
            _turn180 = false;

            var tuning = Controller.Tuning;
            _speedMps = Mathf.Min(Controller.GroundedStateInstance.CurrentSpeedMps, tuning.walkSpeed);
            Controller.AnimBridge.SetTurnRate(0f);
            Controller.AnimBridge.SetIdleRate(1f);
            Controller.AnimBridge.SetMove(0f, 1f);
            Controller.AnimBridge.SetHasMoveInput(true);
            Controller.Input.ClearBufferedPresses();

            if (_speedMps < 0.3f) Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateIdle, IdleResetFade);
        }

        public override void Tick()
        {
            Controller.Input.ClearBufferedPresses();
            _elapsed += Time.deltaTime;
            if (_phase == Phase.Walk) TickWalk();
            else TickTurn();
        }

        private void TickWalk()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;
            Transform tr = Controller.transform;

            Vector3 toTarget = _target.ApproachPos - tr.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance <= tuning.approachArriveDistance)
            {
                BeginTurn();
                return;
            }

            if (_elapsed > tuning.approachTimeout)
            {
                FallBackOrCancel(distance);
                return;
            }

            Vector3 dir = toTarget / distance;
            if (IsLedgeNear(dir, tuning))
            {
                Cancel();
                return;
            }

            float angle = Vector3.Angle(tr.forward, dir);
            float slow = Mathf.Max(0.01f, tuning.approachSlowDistance);
            float target = distance > slow ? tuning.walkSpeed : tuning.walkSpeed * Mathf.Clamp(distance / slow, tuning.approachMinSpeedFactor, 1f);
            target *= Mathf.InverseLerp(WalkStopAngle, WalkFullAngle, angle);

            float ramp = tuning.walkSpeed / SpeedRampTime;
            _speedMps = Mathf.MoveTowards(_speedMps, target, ramp * dt);
            float step = dt > 0.0001f ? Mathf.Min(_speedMps, distance / dt) : _speedMps;
            _velocity = dir * step;

            tr.rotation = Quaternion.RotateTowards(tr.rotation, Quaternion.LookRotation(dir, Vector3.up), tuning.approachTurnSpeed * dt);

            var bridge = Controller.AnimBridge;
            bridge.SetSpeed(GroundedState.MpsToNormalized(_speedMps, tuning));
            float playRate = _speedMps < tuning.walkSpeed && tuning.walkSpeed > 0.0001f
                ? Mathf.Max(tuning.minLocomotionPlayRate, _speedMps / tuning.walkSpeed)
                : 1f;
            bridge.SetLocomotionRate(playRate);
            bridge.SetMove(0f, 1f);
            bridge.SetLean(0f);
            bridge.SetTurnAngle(Vector3.SignedAngle(tr.forward, dir, Vector3.up));
            bridge.SetHasMoveInput(true);

            if (_speedMps > 0.2f)
            {
                if (distance < _bestDistance - ProgressEpsilon)
                {
                    _bestDistance = distance;
                    _stuckTimer = 0f;
                }
                else
                {
                    _stuckTimer += dt;
                    if (_stuckTimer > tuning.approachStuckTime)
                    {
                        if (distance <= StuckArriveDistance) BeginTurn();
                        else FallBackOrCancel(distance);
                    }
                }
            }
        }

        private bool IsLedgeNear(Vector3 dir, PlayerTuning tuning)
        {
            if (Controller.Probe.GroundDistance(tuning.approachLedgeDrop + 0.4f) > tuning.approachLedgeDrop) return true;

            int mask = (int)(tuning.ledgeLayers | tuning.groundLayer) & ~(1 << Controller.gameObject.layer);
            Vector3 ahead = Controller.transform.position + dir * AheadDistance + Vector3.up * 0.3f;
            return !Physics.Raycast(ahead, Vector3.down, 0.3f + tuning.approachLedgeDrop, mask, QueryTriggerInteraction.Ignore);
        }

        private void BeginTurn()
        {
            var tuning = Controller.Tuning;
            var bridge = Controller.AnimBridge;
            _phase = Phase.Turn;
            _turnTimer = 0f;
            _velocity = Vector3.zero;
            _speedMps = 0f;
            _turnUsesClip = false;
            _turn180 = false;
            _turnRate = tuning.approachTurnSpeed;

            bridge.SetSpeed(0f);
            bridge.SetLocomotionRate(1f);
            bridge.SetMove(0f, 0f);

            Vector3 face = _target.ApproachRot * Vector3.forward;
            float signed = Vector3.SignedAngle(Controller.transform.forward, face, Vector3.up);
            float abs = Mathf.Abs(signed);
            if (abs > ClipTurnMinAngle)
            {
                _turnUsesClip = true;
                if (abs >= tuning.inPlaceTurn180MinAngle)
                {
                    _turn180 = true;
                    _turnRate = 180f / Mathf.Max(0.05f, tuning.turn180Duration);
                    bridge.PlayTurn180(Mathf.Sign(signed), Turn180Fade);
                }
                else
                {
                    _turnRate = tuning.inPlaceTurnSpeed;
                    bridge.SetIdleRate(Mathf.Max(1f, _turnRate / Mathf.Max(1f, tuning.idleTurnClipRate)));
                }
            }
            bridge.SetHasMoveInput(_turnUsesClip);
        }

        private void TickTurn()
        {
            float dt = Time.deltaTime;
            Transform tr = Controller.transform;
            var bridge = Controller.AnimBridge;
            _turnTimer += dt;

            Vector3 face = _target.ApproachRot * Vector3.forward;
            float signed = Vector3.SignedAngle(tr.forward, face, Vector3.up);
            if (Mathf.Abs(signed) <= TurnDoneAngle || _turnTimer > TurnMaxTime)
            {
                Handoff();
                return;
            }

            tr.rotation = Quaternion.RotateTowards(tr.rotation, _target.ApproachRot, _turnRate * dt);
            if (_turnUsesClip)
            {
                if (!_turn180) bridge.SetTurnRate(Mathf.Sign(signed));
                bridge.SetTurnAngle(signed);
            }
        }

        private void FallBackOrCancel(float distance)
        {
            if (distance <= StuckFallbackDistance) Handoff();
            else Cancel();
        }

        private void Handoff()
        {
            InteractionCandidate c = _target;
            switch (c.Kind)
            {
                case InteractionKind.Mechanism when c.Mechanism != null && c.Mechanism.IsAvailable:
                    Controller.InteractStateInstance.Begin(c.Mechanism);
                    return;
                case InteractionKind.Stone when c.Stone != null && c.Stone.CanBePickedUp:
                    Controller.InteractStateInstance.BeginPickUp(c.Stone);
                    return;
                case InteractionKind.Block when c.Block != null && !c.Block.IsSolved && c.Block.enabled:
                    Controller.PushStateInstance.Begin(c.Block);
                    return;
            }
            Cancel();
        }

        private void Cancel()
        {
            if (Controller.CurrentState == this)
            {
                Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateIdle, CancelFade);
                Controller.ChangeState(Controller.GroundedStateInstance);
            }
            Controller.GroundedStateInstance.ClearMomentum();
        }

        public override void Exit()
        {
            var bridge = Controller.AnimBridge;
            bridge.SetTurnRate(0f);
            bridge.SetIdleRate(1f);
            bridge.SetLocomotionRate(1f);
            _velocity = Vector3.zero;
            Controller.Input.ClearBufferedPresses();
        }
    }
}
