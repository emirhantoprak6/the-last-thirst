using UnityEngine;

namespace Velum.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    public class PlayerMotor : MonoBehaviour
    {
        private const float ProbeLift = 0.15f;

        private const float AxisLift = 0.3f;

        private const float MinSlideDirSqr = 0.0001f;

        private struct GroundSample
        {
            public float Gap;
            public float Offset;
            public Vector3 SlideDir;
            public bool Stable;
            public bool StepBelow;
        }

        private CharacterController _cc;
        private Animator _animator;
        private PlayerTuning _tuning;
        private PlayerController _controller;

        private float _verticalVelocity;

        private bool _sticking;
        private Vector3 _slideVelocity;
        private Vector3 _lastHorizontal;
        private int _lastMoveFrame = -1;

        public Vector3 AirVelocity { get; set; }

        public float VerticalVelocity => _verticalVelocity;

        public float HorizontalSpeed => _cc != null ? new Vector3(_cc.velocity.x, 0f, _cc.velocity.z).magnitude : 0f;

        public void SetVerticalVelocity(float v)
        {
            _verticalVelocity = v;
            _sticking = false;
        }

        public float Radius => _cc.radius;

        public float StandHeight { get; private set; }
        public float StandRadius { get; private set; }
        private Vector3 _standCenter;
        private float _groundStepOffset;

        public bool IsGrounded { get; private set; }

        public bool IsPerched { get; private set; }

        public float GroundOffset { get; private set; }

        private bool _supported;
        private bool _wedged;
        private Vector3 _slideDir;

        private Vector3[] _recentRootMotion = new Vector3[3];
        private int _recentIndex;

        private float _wedgeTimer;

        private float _edgeAssistTimer;
        private bool _edgeAssist;

        private float _groundedGrace = 0.05f;

        public void Initialize(PlayerController controller, PlayerTuning tuning)
        {
            _controller = controller;
            _tuning = tuning;
            _cc = GetComponent<CharacterController>();
            _animator = GetComponent<Animator>();

            _cc.skinWidth = Mathf.Max(0.001f, tuning.skinWidth);

            _cc.center = new Vector3(_cc.center.x, _cc.height * 0.5f, _cc.center.z);
            if (tuning.liftCapsuleBySkin) _cc.center += Vector3.up * _cc.skinWidth;

            _cc.minMoveDistance = 0f;
            _cc.slopeLimit = tuning.slopeLimit;
            _groundStepOffset = Mathf.Min(tuning.stepOffset, _cc.height * 0.5f);
            _cc.stepOffset = _groundStepOffset;
            StandHeight = _cc.height;
            StandRadius = _cc.radius;
            _standCenter = _cc.center;

            _animator.applyRootMotion = false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD

        public Collider LastBlockerCollider { get; private set; }
        public int LastBlockerFrame { get; private set; } = -1;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_tuning == null || hit.normal.y >= Mathf.Cos(_tuning.slopeLimit * Mathf.Deg2Rad)) return;
            LastBlockerCollider = hit.collider;
            LastBlockerFrame = Time.frameCount;
        }
#endif

        public void UpdateGroundState()
        {
            bool contact = ProbeGround(transform.position, _tuning.groundContactTolerance, _tuning.groundLayer, out GroundSample g);

            bool below = _lastMoveFrame >= Time.frameCount - 1 && (_cc.collisionFlags & CollisionFlags.Below) != 0;

            if (contact)
            {
                _supported = g.Stable || g.StepBelow;
                IsPerched = !_supported;
                GroundOffset = g.Offset;
                if (IsPerched) _slideDir = g.SlideDir;
            }
            else if (below)
            {
                _supported = false;
                IsPerched = true;
                GroundOffset = _cc.radius;
                if (ContactSlideDir(out Vector3 away)) _slideDir = away;
                else if (_slideDir.sqrMagnitude < MinSlideDirSqr) _slideDir = FallbackSlideDir();
            }
            else
            {
                _supported = false;
                IsPerched = false;
                GroundOffset = 0f;
            }

            _wedged = Velum.Core.RegenerationSettings.Active.safetyEnabled
                && _wedgeTimer >= Velum.Core.RegenerationSettings.Active.safety.wedgeTime;
            bool rawGrounded = _supported || _wedged;
            if (rawGrounded) _groundedGrace = 0.1f;
            else if (_groundedGrace > 0f) { _groundedGrace -= Time.deltaTime; if (_groundedGrace > 0f) rawGrounded = true; }
            IsGrounded = rawGrounded;
            UpdateEdgeAssist();
            if (!IsPerched && _slideVelocity.sqrMagnitude < MinSlideDirSqr) _slideDir = Vector3.zero;
        }

        private void UpdateEdgeAssist()
        {
            bool inAir = _controller != null && _controller.CurrentState != null && _controller.CurrentState.Motion == MotionMode.Air;
            Vector3 travel = new Vector3(AirVelocity.x, 0f, AirVelocity.z);
            bool candidate = inAir && IsPerched && !_wedged && _verticalVelocity <= 0f
                && _edgeAssistTimer < _tuning.airLandEdgeAssistTime
                && Vector3.Dot(travel, _slideDir) < -0.1f;
            _edgeAssistTimer = IsPerched && inAir ? _edgeAssistTimer + Time.deltaTime : 0f;
            _edgeAssist = candidate;
        }

        private bool ContactSlideDir(out Vector3 dir)
        {
            dir = Vector3.zero;
            float r = _cc.radius + _cc.skinWidth;
            Vector3 lowCenter = transform.position + Vector3.up * (_cc.center.y - _cc.height * 0.5f + _cc.radius);
            int mask = (_tuning.groundLayer | _tuning.ledgeLayers) & ~(1 << gameObject.layer);
            if (!Physics.SphereCast(lowCenter + Vector3.up * r, r, Vector3.down, out RaycastHit hit, r + _tuning.groundContactTolerance, mask, QueryTriggerInteraction.Ignore))
                return false;
            Vector3 n = new Vector3(hit.normal.x, 0f, hit.normal.z);
            if (n.sqrMagnitude < MinSlideDirSqr) return false;
            dir = n.normalized;
            return true;
        }

        private bool ProbeGround(Vector3 position, float reach, int mask, out GroundSample s)
        {
            s = default;
            float radius = _cc.radius;
            float skin = _cc.skinWidth;

            Vector3 bottom = position + Vector3.up * (_cc.center.y - _cc.height * 0.5f - skin);

            Vector3 origin = bottom + Vector3.up * (radius + ProbeLift);
            if (!Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, ProbeLift + reach, mask, QueryTriggerInteraction.Ignore))
                return false;

            s.Gap = hit.distance - ProbeLift;
            Vector3 fromContact = bottom - hit.point;
            fromContact.y = 0f;
            s.Offset = fromContact.magnitude;

            float minWalkableY = Mathf.Cos(_tuning.slopeLimit * Mathf.Deg2Rad) - 0.001f;
            bool sphereWalkable = hit.normal.y >= minWalkableY;

            float stepRange = Mathf.Max(0f, _tuning.groundSnapDistance);
            float inflated = radius + skin;
            bool axisWalkable = false;
            float axisDrop = float.MaxValue;
            float slopeAllowance = 0f;
            if (Physics.Raycast(bottom + Vector3.up * AxisLift, Vector3.down, out RaycastHit axis,
                    AxisLift + Mathf.Max(0f, s.Gap) + stepRange + inflated, mask, QueryTriggerInteraction.Ignore))
            {
                axisWalkable = axis.normal.y >= minWalkableY;
                axisDrop = axis.distance - AxisLift - Mathf.Max(0f, s.Gap);

                slopeAllowance = inflated * (1f / Mathf.Max(0.1f, axis.normal.y) - 1f);
            }

            bool axisSupported = axisWalkable && axisDrop <= slopeAllowance + _tuning.groundContactTolerance;
            s.Stable = axisSupported || (sphereWalkable && s.Offset <= _tuning.edgeStableDistance);
            s.StepBelow = !s.Stable && axisWalkable && axisDrop <= stepRange;

            Vector3 dir = new Vector3(hit.normal.x, 0f, hit.normal.z);
            if (dir.sqrMagnitude < MinSlideDirSqr) dir = fromContact;
            s.SlideDir = dir.sqrMagnitude > MinSlideDirSqr ? dir.normalized : FallbackSlideDir();
            return true;
        }

        private Vector3 FallbackSlideDir()
        {
            Vector3 h = _lastHorizontal;
            h.y = 0f;
            if (h.sqrMagnitude > MinSlideDirSqr) return h.normalized;
            Vector3 f = transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > MinSlideDirSqr ? f.normalized : Vector3.forward;
        }

        private Vector3 UpdateSlide(float dt)
        {
            Vector3 dir = _edgeAssist ? -_slideDir : _slideDir;
            Vector3 target = IsPerched && !_wedged ? dir * _tuning.edgeSlideSpeed : Vector3.zero;
            _slideVelocity = Vector3.MoveTowards(_slideVelocity, target, _tuning.edgeSlideAcceleration * dt);
            return _slideVelocity;
        }

        private void SnapToGround()
        {
            if (_tuning.groundSnapDistance <= 0f || (_cc.collisionFlags & CollisionFlags.Below) != 0) return;
            if (!ProbeGround(transform.position, _tuning.groundSnapDistance, _tuning.groundLayer, out GroundSample g)) return;
            if (!g.Stable || g.Gap <= 0f) return;
            _cc.Move(Vector3.down * g.Gap);
        }

        private void ApplyStepOffset(bool airborne)
        {
            float target = airborne ? 0f : _groundStepOffset;
            if (_cc.stepOffset != target) _cc.stepOffset = target;
        }

        private void TrackWedge(float verticalIntent, float verticalMoved, float dt)
        {
            bool touching = (_cc.collisionFlags & (CollisionFlags.Sides | CollisionFlags.Below)) != 0;
            bool stuck = !_supported && touching && verticalIntent < -0.01f && verticalMoved > verticalIntent * 0.1f;
            _wedgeTimer = stuck ? _wedgeTimer + dt : 0f;
        }

        public Vector3 GetAverageHorizontalRootVelocity()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < _recentRootMotion.Length; i++) sum += _recentRootMotion[i];
            Vector3 avg = sum / _recentRootMotion.Length;
            if (avg.sqrMagnitude < 0.1f && _controller != null && _controller.CurrentState != null)
                return _controller.CurrentState.GroundVelocity;
            return avg;
        }

        public void ResetVelocities()
        {
            _verticalVelocity = 0f;
            _sticking = false;
            _wedgeTimer = 0f;
            _edgeAssistTimer = 0f;
            _edgeAssist = false;
            _slideVelocity = Vector3.zero;
            _slideDir = Vector3.zero;
            _lastHorizontal = Vector3.zero;
            AirVelocity = Vector3.zero;
            for (int i = 0; i < _recentRootMotion.Length; i++) _recentRootMotion[i] = Vector3.zero;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = _cc.enabled;
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _cc.enabled = wasEnabled;
            Physics.SyncTransforms();
        }

        public void MoveCollide(Vector3 delta)
        {
            if (_cc.enabled) _cc.Move(delta);
        }

        public void SetCollisionEnabled(bool enabled)
        {
            _cc.enabled = enabled;
            if (enabled) Physics.SyncTransforms();
        }

        public void SetCapsuleHeight(float height)
        {
            float h = Mathf.Max(height, _cc.radius * 2f + 0.01f);
            _cc.height = h;
            _cc.center = new Vector3(_standCenter.x, _standCenter.y - (StandHeight - h) * 0.5f, _standCenter.z);
            _groundStepOffset = Mathf.Min(_tuning.stepOffset, h * 0.5f);
            _cc.stepOffset = _groundStepOffset;
        }

        public void SetCapsuleRadius(float radius) => _cc.radius = Mathf.Clamp(radius, 0.05f, StandRadius);

        public void RestoreCapsule()
        {
            _cc.radius = StandRadius;
            _cc.height = StandHeight;
            _cc.center = _standCenter;
            _groundStepOffset = Mathf.Min(_tuning.stepOffset, StandHeight * 0.5f);
            _cc.stepOffset = _groundStepOffset;
        }

        public void SetRootMotion(bool enabled) => _animator.applyRootMotion = enabled;

        private void OnAnimatorMove()
        {
            if (_controller == null || _tuning == null) return;
            PlayerState state = _controller.CurrentState;
            if (state == null) return;

            float dt = Time.deltaTime;

            switch (state.Motion)
            {
                case MotionMode.GroundVelocity:
                {
                    ApplyStepOffset(!IsGrounded);
                    Vector3 horizontal = state.GroundVelocity;
                    if (dt > 0f)
                    {
                        _recentRootMotion[_recentIndex % _recentRootMotion.Length] = horizontal;
                        _recentIndex++;
                    }

                    if (IsGrounded)
                    {
                        _verticalVelocity = _tuning.groundStickVelocity;
                        _sticking = true;
                    }
                    else
                    {
                        if (_sticking && _verticalVelocity < 0f) _verticalVelocity = 0f;
                        _sticking = false;
                        _verticalVelocity += _tuning.gravity * dt;
                    }

                    Vector3 slide = UpdateSlide(dt);
                    float y0 = transform.position.y;
                    _cc.Move((horizontal + slide + Vector3.up * _verticalVelocity) * dt);
                    if (_supported && !IsPerched && _verticalVelocity <= 0f) SnapToGround();
                    TrackWedge(_verticalVelocity * dt, transform.position.y - y0, dt);
                    _lastHorizontal = horizontal + slide;
                    _lastMoveFrame = Time.frameCount;
                    break;
                }
                case MotionMode.Air:
                {
                    ApplyStepOffset(true);
                    _sticking = false;
                    if (state.UsesGravity) _verticalVelocity += _tuning.gravity * dt;
                    if (_edgeAssist && _verticalVelocity < 0f) _verticalVelocity = 0f;
                    Vector3 slide = UpdateSlide(dt);
                    float y0 = transform.position.y;
                    _cc.Move((AirVelocity + slide + Vector3.up * _verticalVelocity) * dt);
                    TrackWedge(_verticalVelocity * dt, transform.position.y - y0, dt);
                    _lastHorizontal = AirVelocity + slide;
                    _lastMoveFrame = Time.frameCount;
                    break;
                }
                case MotionMode.RootMotion:
                {
                    transform.SetPositionAndRotation(
                        transform.position + _animator.deltaPosition,
                        _animator.deltaRotation * transform.rotation);
                    break;
                }
            }
        }

#if UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            CharacterController cc = _cc != null ? _cc : GetComponent<CharacterController>();
            if (cc == null) return;
            Vector3 bottom = transform.position + Vector3.up * (cc.center.y - cc.height * 0.5f - cc.skinWidth);
            Gizmos.color = !Application.isPlaying || IsGrounded ? Color.green : (IsPerched ? Color.yellow : Color.red);
            Gizmos.DrawWireSphere(bottom + Vector3.up * cc.radius, cc.radius);
            if (_tuning == null) return;
            Gizmos.DrawLine(bottom, bottom + Vector3.down * _tuning.groundSnapDistance);
            if (Application.isPlaying && IsPerched) Gizmos.DrawLine(bottom, bottom + _slideDir * 0.5f);
        }
#endif
    }
}
