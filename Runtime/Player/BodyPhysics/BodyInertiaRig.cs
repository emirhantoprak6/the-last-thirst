using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerController))]
    public class BodyInertiaRig : MonoBehaviour
    {
        [Tooltip("Fizik tepki ayarları (Assets/_Velum/Settings/BodyPhysicsTuning). Boşsa varsayılanlar kullanılır.")]
        [SerializeField] private BodyPhysicsTuning _tuning;

        private PlayerController _controller;
        private Transform _spine;
        private Transform _chest;
        private Transform _upperChest;
        private Transform _head;
        private Transform _leftUpperArm;
        private Transform _rightUpperArm;

        private BodySpring _pitch;
        private BodySpring _roll;
        private BodySpring _flex;
        private float _weight;

        private bool _hasHistory;
        private Vector3 _prevPos;
        private Vector3 _velocity;
        private Vector3 _prevVelocity;

        public BodyPhysicsTuning Tuning => _tuning;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            var animator = GetComponent<Animator>();
            if (_tuning == null)
            {
                Debug.LogWarning("[BodyInertiaRig] BodyPhysicsTuning atanmadı, varsayılanlar kullanılıyor.", this);
                _tuning = ScriptableObject.CreateInstance<BodyPhysicsTuning>();
            }
            if (!animator.isHuman)
            {
                enabled = false;
                return;
            }
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            _upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
            _leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }

        private void OnEnable()
        {
            ResetMotion();
            VelumEvents.PlayerWarped += OnPlayerWarped;
        }

        private void OnDisable() => VelumEvents.PlayerWarped -= OnPlayerWarped;

        private void OnPlayerWarped(Vector3 delta, Quaternion rotation) => ResetMotion();

        public void Land(float impactSpeed)
        {
            float over = impactSpeed - _tuning.landMinSpeed;
            if (over <= 0f) return;
            float peak = Mathf.Min(_tuning.maxLandFlex, over * _tuning.landFlexPerSpeed);
            _flex.Kick(peak, _tuning.landFrequency, _tuning.landDamping);
        }

        public void Takeoff()
        {
            if (_tuning.takeoffStretch <= 0f) return;
            _flex.Kick(-_tuning.takeoffStretch, _tuning.landFrequency, _tuning.landDamping);
        }

        private void ResetMotion()
        {
            _hasHistory = false;
            _pitch.Reset();
            _roll.Reset();
            _flex.Reset();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            BodyPhysicsTuning t = _tuning;
            PlayerState state = _controller.CurrentState;
            float target = t.inertiaEnabled && state != null ? t.WeightFor(state.ReactionProfile) : 0f;

            if (target <= 0f)
            {
                if (_weight > 0f) ResetMotion();
                _weight = 0f;
                return;
            }
            _weight = Mathf.MoveTowards(_weight, target, dt / Mathf.Max(0.01f, t.stateBlendInTime));

            Vector3 accel = MeasureAcceleration(dt);

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-6f) return;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            float accelForward = Vector3.Dot(accel, forward);
            float pitchTarget = Mathf.Clamp(-accelForward * (accelForward < 0f ? t.brakeGain : t.launchGain), -t.maxPitch, t.maxPitch);
            float rollTarget = Mathf.Clamp(-Vector3.Dot(accel, right) * t.sideGain, -t.maxRoll, t.maxRoll);

            _pitch.Step(pitchTarget, t.inertiaFrequency, t.inertiaDamping, dt);
            _roll.Step(rollTarget, t.inertiaFrequency, t.inertiaDamping, dt);
            _flex.Step(0f, t.landFrequency, t.landDamping, dt);
            _pitch.Clamp(-t.maxPitch, t.maxPitch);
            _roll.Clamp(-t.maxRoll, t.maxRoll);
            _flex.Clamp(-t.maxLandFlex, t.maxLandFlex);

            Apply(forward, right);
        }

        private Vector3 MeasureAcceleration(float dt)
        {
            Vector3 pos = transform.position;
            if (_hasHistory && (pos - _prevPos).sqrMagnitude > _tuning.teleportSpeed * _tuning.teleportSpeed * dt * dt)
                _hasHistory = false;

            if (!_hasHistory)
            {
                _prevPos = pos;
                _velocity = _prevVelocity = Vector3.zero;
                _hasHistory = true;
                return Vector3.zero;
            }

            Vector3 raw = (pos - _prevPos) / dt;
            raw.y = 0f;
            _prevPos = pos;

            float blend = 1f - Mathf.Exp(-dt / Mathf.Max(0.001f, _tuning.velocitySmoothTime));
            _prevVelocity = _velocity;
            _velocity = Vector3.Lerp(_velocity, raw, blend);
            return Vector3.ClampMagnitude((_velocity - _prevVelocity) / dt, _tuning.maxAcceleration);
        }

        private void Apply(Vector3 forward, Vector3 right)
        {
            BodyPhysicsTuning t = _tuning;
            float pitch = (_pitch.Value + _flex.Value) * _weight;
            float roll = _roll.Value * _weight;
            if (Mathf.Abs(pitch) < 0.01f && Mathf.Abs(roll) < 0.01f) return;

            float spinePart = t.spineShare;
            float chestPart = 1f - spinePart;
            Rotate(_spine, right, pitch * spinePart);
            Rotate(_spine, forward, -roll * spinePart);
            if (_upperChest != null)
            {
                chestPart *= 0.5f;
                Rotate(_upperChest, right, pitch * chestPart);
                Rotate(_upperChest, forward, -roll * chestPart);
            }
            Rotate(_chest, right, pitch * chestPart);
            Rotate(_chest, forward, -roll * chestPart);

            Rotate(_head, right, -pitch * t.headStabilize);
            Rotate(_head, forward, roll * t.headStabilize);

            PlayerHandIK hands = _controller.HandIK;
            if (hands != null && !hands.IsFullyReleased) return;

            float swing = -_pitch.Value * _weight * t.armSwingGain;
            float flare = Mathf.Max(0f, _flex.Value) * _weight * t.landArmFlare;
            Rotate(_leftUpperArm, right, swing);
            Rotate(_rightUpperArm, right, swing);
            Rotate(_leftUpperArm, forward, -flare);
            Rotate(_rightUpperArm, forward, flare);
        }

        private static void Rotate(Transform bone, Vector3 worldAxis, float degrees)
        {
            if (bone == null || degrees == 0f) return;
            bone.rotation = Quaternion.AngleAxis(degrees, worldAxis) * bone.rotation;
        }
    }
}
