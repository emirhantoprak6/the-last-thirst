using UnityEngine;
using UnityEngine.AI;

namespace Velum.World.Sentinels
{
    public sealed class SentinelMotor
    {
        private const int MaxCorners = 64;
        private const float DartAcceleration = 140f;
        private const float GroundProbeLift = 1.0f;
        private const float GroundProbeDistance = 6f;
        private const float GroundProbeRadius = 0.3f;
        private const float GroundProbeInterval = 0.1f;
        private const float GroundClamp = 1.2f;
        private const float GroundFollow = 9f;
        private const float AvoidInterval = 0.2f;
        private const float AvoidLookAhead = 3f;
        private const float AvoidIgnoreSeconds = 2f;
        private const float StuckSeconds = 2.5f;
        private const float OffMeshInterval = 1f;
        private const float OffMeshSearchRange = 8f;

        private readonly Transform _transform;
        private readonly SentinelSettings _s;
        private readonly NavMeshPath _path = new NavMeshPath();
        private readonly Vector3[] _corners = new Vector3[MaxCorners];

        private int _count;
        private int _index;
        private bool _hasPath;
        private bool _arrived = true;
        private bool _partial;
        private Vector3 _destination;

        private Vector3 _ground;
        private float _yaw;
        private float _speed;
        private float _cycle;
        private float _hover;
        private float _breath;
        private float _breathClock;
        private float _navY;
        private float _groundTimer;
        private float _probedY;
        private bool _probeHit;
        private float _avoidTimer;
        private float _avoidIgnoreUntil;
        private float _clock;
        private float _lastBlockClock = -10f;
        private float _offMeshTimer;
        private float _stuckTimer;
        private float _lastProgress = float.MaxValue;
        private bool _navAvailable;
        private bool _chaseTurning;
        private bool _direct;

        public SentinelMotor(Transform transform, SentinelSettings settings)
        {
            _transform = transform;
            _s = settings;
            _hover = settings.hoverHeight;
        }

        public Vector3 Ground => _ground;
        public float Yaw => _yaw;
        public Vector3 Forward => new Vector3(Mathf.Sin(_yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(_yaw * Mathf.Deg2Rad));
        public float Speed => _speed;
        public bool Darting { get; private set; }
        public bool Arrived => _arrived;
        public bool HasPath => _hasPath;
        public bool PartialPath => _partial;
        public bool NavMeshAvailable => _navAvailable;
        public Vector3 Destination => _destination;

        public bool NeedsRepath { get; private set; }

        public float RemainingDistance
        {
            get
            {
                if (!_hasPath || _arrived) return 0f;
                Vector3 prev = _ground;
                float total = 0f;
                for (int i = _index; i < _count; i++)
                {
                    Vector3 d = _corners[i] - prev;
                    d.y = 0f;
                    total += d.magnitude;
                    prev = _corners[i];
                }
                return total;
            }
        }

        public void Warp(Vector3 position, float yaw)
        {
            _navAvailable = NavMesh.SamplePosition(position, out NavMeshHit hit, 50f, NavMesh.AllAreas);
            _ground = _navAvailable ? hit.position : position;
            _navY = _ground.y;
            _yaw = yaw;
            _speed = 0f;
            _cycle = 0f;
            _hasPath = false;
            _arrived = true;
            _probeHit = false;
            _groundTimer = 0f;
            _direct = false;
            NeedsRepath = false;
            _hover = _s.hoverHeight;
            ApplyTransform();
        }

        public void BeginDirectMove()
        {
            _direct = true;
            _hasPath = false;
            _arrived = true;
            _count = 0;
            _speed = 0f;
            Darting = false;
            NeedsRepath = false;
        }

        public void SetDirectPose(Vector3 worldPosition, float yaw)
        {
            _ground = worldPosition;
            _yaw = yaw;
        }

        public void EndDirectMove(Vector3 worldPosition, float yaw)
        {
            _direct = false;
            _ground = worldPosition;
            _yaw = yaw;
            _navY = worldPosition.y;
            _probeHit = false;
            _groundTimer = 0f;
            _hasPath = false;
            _arrived = true;
            _count = 0;
        }

        public bool SetDestination(Vector3 target)
        {
            _destination = target;
            _hasPath = false;
            _arrived = false;
            _partial = false;
            _count = 0;
            _index = 0;
            _stuckTimer = 0f;
            _lastProgress = float.MaxValue;
            NeedsRepath = false;

            Vector3 start = _ground;
            Vector3 goal = target;
            if (_navAvailable)
            {
                if (NavMesh.SamplePosition(start, out NavMeshHit sh, _s.navSampleRange, NavMesh.AllAreas)) start = sh.position;
                if (NavMesh.SamplePosition(target, out NavMeshHit th, _s.navSampleRange, NavMesh.AllAreas)) goal = th.position;
                if (NavMesh.CalculatePath(start, goal, NavMesh.AllAreas, _path) && _path.status != NavMeshPathStatus.PathInvalid)
                {
                    _count = _path.GetCornersNonAlloc(_corners);
                    _partial = _path.status == NavMeshPathStatus.PathPartial;
                }
            }

            if (_count < 1)
            {
                _corners[0] = start;
                _corners[1] = goal;
                _count = 2;
                _partial = _navAvailable;
            }
            _index = _count > 1 ? 1 : 0;
            _hasPath = true;
            return !_partial;
        }

        public void Stop()
        {
            _hasPath = false;
            _arrived = true;
            _count = 0;
        }

        public void SetChaseTurning(bool chase) => _chaseTurning = chase;

        public void TurnTowards(float targetYaw, float dt, float turnScale = 1f)
        {
            _yaw = Mathf.MoveTowardsAngle(_yaw, targetYaw, _s.turnSpeed * turnScale * dt);
            _speed = Mathf.MoveTowards(_speed, 0f, DartAcceleration * dt);
            Darting = false;
        }

        public void Translate(Vector3 flatDelta)
        {
            flatDelta.y = 0f;
            _ground += flatDelta;
        }

        public void Tick(float dt, in SentinelSettings.MoveProfile profile, float speedScale)
        {
            _clock += dt;
            if (!_hasPath || _arrived)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, DartAcceleration * dt);
                Darting = false;
                _cycle = 0f;
                return;
            }

            AdvanceCorner();
            if (_arrived) { _speed = 0f; Darting = false; return; }

            Vector3 corner = _corners[_index];
            Vector3 toCorner = corner - _ground;
            toCorner.y = 0f;
            float distance = toCorner.magnitude;
            Vector3 aim = ComputeAim(corner, distance);
            Vector3 toAim = aim - _ground;
            toAim.y = 0f;
            if (toAim.sqrMagnitude > 0.0004f)
            {
                float desired = Mathf.Atan2(toAim.x, toAim.z) * Mathf.Rad2Deg;
                float error = Mathf.Abs(Mathf.DeltaAngle(_yaw, desired));
                float turnSpeed = _chaseTurning ? _s.chaseTurnSpeed : _s.turnSpeed;
                float slowTurn = _chaseTurning ? _s.chaseSlowTurnAngle : _s.slowTurnAngle;
                float stopTurn = _chaseTurning ? _s.chaseStopTurnAngle : _s.stopTurnAngle;
                _yaw = Mathf.MoveTowardsAngle(_yaw, desired, turnSpeed * dt);
                float turnFactor = 1f - Mathf.InverseLerp(slowTurn, stopTurn, error);

                float total = Mathf.Max(0.01f, profile.dartDuration + profile.pauseDuration);
                _cycle += dt;
                if (_cycle >= total) _cycle -= total;
                Darting = _cycle < profile.dartDuration;
                float target = (Darting ? profile.dartSpeed : profile.pauseSpeed) * speedScale * turnFactor;
                _speed = Mathf.MoveTowards(_speed, target, DartAcceleration * dt);

                float step = _speed * dt;
                if (_index == _count - 1) step = Mathf.Min(step, distance);
                _ground += Forward * step;
                _navY = Mathf.Lerp(_navY, corner.y, 1f - Mathf.Exp(-GroundFollow * dt));
            }

            TrackProgress(dt, distance);
            AvoidObstacles(dt);
            KeepOnMesh(dt);
        }

        public void ApplyTransform(float dt = 0f)
        {
            if (_direct)
            {
                _transform.SetPositionAndRotation(_ground, Quaternion.Euler(0f, _yaw, 0f));
                return;
            }
            if (dt > 0f)
            {
                _groundTimer -= dt;
                if (_groundTimer <= 0f)
                {
                    _groundTimer = GroundProbeInterval;
                    ProbeGround();
                }
                float targetY = _probeHit ? _probedY : _navY;
                _ground.y = Mathf.Lerp(_ground.y, targetY, 1f - Mathf.Exp(-GroundFollow * dt));
                _hover = Mathf.MoveTowards(_hover, _s.hoverHeight, 2f * dt);
                _breathClock += dt;
                float moving = Mathf.Clamp01(_speed / 0.5f);
                float breathTarget = (1f - moving) * Mathf.Sin(_breathClock * 2.2f) * _s.breathAmplitude;
                _breath = Mathf.Lerp(_breath, breathTarget, 1f - Mathf.Exp(-6f * dt));
            }
            _transform.SetPositionAndRotation(
                new Vector3(_ground.x, _ground.y + _hover + _breath, _ground.z),
                Quaternion.Euler(0f, _yaw, 0f));
        }

        private void ProbeGround()
        {
            Vector3 origin = new Vector3(_ground.x, _ground.y + GroundProbeLift, _ground.z);
            if (Physics.SphereCast(origin, GroundProbeRadius, Vector3.down, out RaycastHit hit, GroundProbeDistance, _s.groundMask, QueryTriggerInteraction.Ignore))
            {
                float y = hit.point.y;
                _probeHit = Mathf.Abs(y - _navY) <= GroundClamp;
                _probedY = y;
            }
            else
            {
                _probeHit = false;
            }
        }

        private void AdvanceCorner()
        {
            while (_index < _count)
            {
                Vector3 corner = _corners[_index];
                Vector3 flat = corner - _ground;
                flat.y = 0f;
                float distance = flat.magnitude;
                bool final = _index == _count - 1;
                bool passed = false;
                if (!final && _index >= 1)
                {
                    Vector3 segment = corner - _corners[_index - 1];
                    segment.y = 0f;
                    passed = Vector3.Dot(segment, flat) < 0f;
                }
                if (final ? distance <= _s.arriveDistance : (distance <= _s.arriveDistance * 1.3f || passed))
                {
                    if (final) { _arrived = true; return; }
                    _index++;
                    _lastProgress = float.MaxValue;
                    continue;
                }
                return;
            }
            _arrived = true;
        }

        private Vector3 ComputeAim(Vector3 corner, float distance)
        {
            if (_index >= _count - 1 || _s.cornerRadius <= 0.01f || distance >= _s.cornerRadius) return corner;
            Vector3 next = _corners[_index + 1] - corner;
            next.y = 0f;
            if (next.sqrMagnitude < 0.0001f) return corner;
            float t = 1f - distance / _s.cornerRadius;
            return corner + next.normalized * (_s.cornerRadius * t);
        }

        private void TrackProgress(float dt, float distance)
        {
            if (distance < _lastProgress - 0.05f)
            {
                _lastProgress = distance;
                _stuckTimer = 0f;
                return;
            }

            _stuckTimer += dt;
            if (_stuckTimer < StuckSeconds) return;
            _stuckTimer = 0f;
            _lastProgress = float.MaxValue;
            if (_index == _count - 1) { _arrived = true; NeedsRepath = true; }
            else _index = Mathf.Min(_index + 1, _count - 1);
        }

        private void AvoidObstacles(float dt)
        {
            _avoidTimer -= dt;
            if (_avoidTimer > 0f || _clock < _avoidIgnoreUntil) return;
            _avoidTimer = AvoidInterval;

            Vector3 corner = _corners[_index];
            Vector3 origin = new Vector3(_ground.x, _ground.y + _hover, _ground.z);
            Vector3 to = new Vector3(corner.x, corner.y + _hover, corner.z) - origin;
            float length = Mathf.Min(to.magnitude, AvoidLookAhead);
            if (length < 0.3f) return;
            if (!Physics.SphereCast(origin, _s.avoidRadius, to / to.magnitude, out RaycastHit hit, length, _s.groundMask, QueryTriggerInteraction.Ignore)) return;
            if (hit.distance < 0.05f) return;

            if (_clock - _lastBlockClock < 1f)
            {
                _avoidIgnoreUntil = _clock + AvoidIgnoreSeconds;
                return;
            }
            _lastBlockClock = _clock;
            SetDestination(_destination);
        }

        private void KeepOnMesh(float dt)
        {
            if (!_navAvailable) return;
            _offMeshTimer -= dt;
            if (_offMeshTimer > 0f) return;
            _offMeshTimer = OffMeshInterval;
            if (NavMesh.SamplePosition(_ground, out NavMeshHit near, _s.offMeshSnapDistance, NavMesh.AllAreas)) return;
            if (NavMesh.SamplePosition(_ground, out NavMeshHit far, OffMeshSearchRange, NavMesh.AllAreas))
            {
                _ground = new Vector3(far.position.x, _ground.y, far.position.z);
                _navY = far.position.y;
                NeedsRepath = true;
            }
        }
    }
}
