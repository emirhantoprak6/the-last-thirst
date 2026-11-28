using UnityEngine;

namespace Velum.Player
{
    public class CinematicWalkState : PlayerState
    {
        public override MotionMode Motion => MotionMode.GroundVelocity;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Grounded;
        public override Vector3 GroundVelocity => _velocity;
        public override float HorizontalSpeed => _velocity.magnitude;

        private const float ArriveDistance = 0.25f;
        private const float SlowDistance = 1.2f;
        private const float SpeedRampTime = 0.35f;
        private const float WalkFullAngle = 30f;
        private const float WalkStopAngle = 110f;

        private Vector3 _target;
        private float _speedFactor = 1f;
        private float _speedMps;
        private Vector3 _velocity;

        public bool Arrived { get; private set; }

        public void Begin(Vector3 target, float speedFactor)
        {
            _target = target;
            _speedFactor = Mathf.Max(0.1f, speedFactor);
            Arrived = false;
            if (Controller.CurrentState == this) return;
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            _velocity = Vector3.zero;
            _speedMps = 0f;
            Arrived = false;
            Controller.Input.ClearBufferedPresses();
            Controller.AnimBridge.SetTurnRate(0f);
            Controller.AnimBridge.SetIdleRate(1f);
            Controller.AnimBridge.SetHasMoveInput(true);
        }

        public override void Exit()
        {
            _velocity = Vector3.zero;
            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetLocomotionRate(1f);
            Controller.AnimBridge.SetHasMoveInput(false);
        }

        public override void Tick()
        {
            Controller.Input.ClearBufferedPresses();
            var tuning = Controller.Tuning;
            var bridge = Controller.AnimBridge;
            float dt = Time.deltaTime;
            Transform tr = Controller.transform;

            Vector3 to = _target - tr.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (Arrived || distance <= ArriveDistance)
            {
                Arrived = true;
                _velocity = Vector3.zero;
                _speedMps = 0f;
                bridge.SetSpeed(0f);
                bridge.SetMove(0f, 0f);
                bridge.SetHasMoveInput(false);
                return;
            }

            Vector3 dir = to / distance;
            float walk = tuning.walkSpeed * _speedFactor;
            float angle = Vector3.Angle(tr.forward, dir);
            float target = distance > SlowDistance ? walk : walk * Mathf.Clamp(distance / SlowDistance, 0.35f, 1f);
            target *= Mathf.InverseLerp(WalkStopAngle, WalkFullAngle, angle);
            _speedMps = Mathf.MoveTowards(_speedMps, target, walk / SpeedRampTime * dt);
            float step = dt > 0.0001f ? Mathf.Min(_speedMps, distance / dt) : _speedMps;
            _velocity = dir * step;

            tr.rotation = Quaternion.RotateTowards(tr.rotation, Quaternion.LookRotation(dir, Vector3.up), tuning.approachTurnSpeed * 0.5f * dt);

            bridge.SetSpeed(GroundedState.MpsToNormalized(_speedMps, tuning));
            float rate = _speedMps < tuning.walkSpeed && tuning.walkSpeed > 0.0001f
                ? Mathf.Max(tuning.minLocomotionPlayRate, _speedMps / tuning.walkSpeed)
                : 1f;
            bridge.SetLocomotionRate(rate);
            bridge.SetMove(0f, 1f);
            bridge.SetLean(0f);
            bridge.SetTurnAngle(Vector3.SignedAngle(tr.forward, dir, Vector3.up));
            bridge.SetHasMoveInput(true);
        }
    }
}
