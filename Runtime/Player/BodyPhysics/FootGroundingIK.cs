using UnityEngine;

namespace Velum.Player
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerController))]
    public class FootGroundingIK : MonoBehaviour
    {
        private const int Left = 0;
        private const int Right = 1;

        [Tooltip("Fizik tepki ayarları (Assets/_Velum/Settings/BodyPhysicsTuning). Boşsa BodyInertiaRig'inki, o da yoksa varsayılanlar.")]
        [SerializeField] private BodyPhysicsTuning _tuning;

        private Animator _animator;
        private PlayerController _controller;
        private float _weight;
        private float _pelvis;
        private float _pelvisVel;
        private readonly float[] _offset = new float[2];
        private readonly float[] _offsetVel = new float[2];
        private readonly Vector3[] _normal = { Vector3.up, Vector3.up };

#if UNITY_EDITOR
        private readonly Vector3[] _debugHit = new Vector3[2];
#endif

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _controller = GetComponent<PlayerController>();
            if (_tuning == null)
            {
                var rig = GetComponent<BodyInertiaRig>();
                if (rig != null) _tuning = rig.Tuning;
            }
            if (_tuning == null)
            {
                Debug.LogWarning("[FootGroundingIK] BodyPhysicsTuning atanmadı, varsayılanlar kullanılıyor.", this);
                _tuning = ScriptableObject.CreateInstance<BodyPhysicsTuning>();
            }
            if (!_animator.isHuman) enabled = false;
        }

        private void OnDisable() => ResetFeet();

        private void ResetFeet()
        {
            _weight = 0f;
            _pelvis = _pelvisVel = 0f;
            for (int i = 0; i < 2; i++)
            {
                _offset[i] = _offsetVel[i] = 0f;
                _normal[i] = Vector3.up;
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;
            BodyPhysicsTuning t = _tuning;
            PlayerState state = _controller.CurrentState;
            float stateWeight = t.footIKEnabled && state != null ? t.FootWeightFor(state.ReactionProfile) : 0f;

            if (stateWeight <= 0f || _controller.Tuning == null)
            {
                if (_weight > 0f) ResetFeet();
                SetFootWeights(AvatarIKGoal.LeftFoot, 0f, 0f);
                SetFootWeights(AvatarIKGoal.RightFoot, 0f, 0f);
                return;
            }

            float dt = Time.deltaTime;
            float speedFade = 1f - Mathf.InverseLerp(t.footFullWeightSpeed, Mathf.Max(t.footFullWeightSpeed + 0.01f, t.footZeroWeightSpeed),
                _controller.CurrentHorizontalSpeed);
            float target = _controller.Motor.IsGrounded ? stateWeight * speedFade : 0f;
            _weight = Mathf.MoveTowards(_weight, target, dt / Mathf.Max(0.01f, t.footBlendTime));
            if (_weight <= 0f)
            {
                _pelvis = _pelvisVel = 0f;
                SetFootWeights(AvatarIKGoal.LeftFoot, 0f, 0f);
                SetFootWeights(AvatarIKGoal.RightFoot, 0f, 0f);
                return;
            }

            float rootY = transform.position.y;
            int mask = _controller.Tuning.groundLayer;

            Vector3 leftAnim = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Vector3 rightAnim = _animator.GetIKPosition(AvatarIKGoal.RightFoot);
            Quaternion leftRot = _animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Quaternion rightRot = _animator.GetIKRotation(AvatarIKGoal.RightFoot);

            float leftPlant = Plant(leftAnim.y - _animator.leftFeetBottomHeight - rootY);
            float rightPlant = Plant(rightAnim.y - _animator.rightFeetBottomHeight - rootY);
            Sample(Left, leftAnim, rootY, mask, dt);
            Sample(Right, rightAnim, rootY, mask, dt);

            float lowest = Mathf.Min(0f, Mathf.Min(_offset[Left] * leftPlant, _offset[Right] * rightPlant));
            _pelvis = Mathf.SmoothDamp(_pelvis, lowest * _weight, ref _pelvisVel, t.pelvisSmoothTime, Mathf.Infinity, dt);
            _animator.bodyPosition += Vector3.up * _pelvis;

            Place(AvatarIKGoal.LeftFoot, Left, leftAnim, leftRot, leftPlant);
            Place(AvatarIKGoal.RightFoot, Right, rightAnim, rightRot, rightPlant);
        }

        private float Plant(float soleLift)
            => 1f - Mathf.Clamp01((soleLift - _tuning.plantHeight) / Mathf.Max(0.001f, _tuning.plantFade));

        private void Sample(int i, Vector3 animFoot, float rootY, int mask, float dt)
        {
            BodyPhysicsTuning t = _tuning;
            float offset = 0f;
            Vector3 normal = Vector3.up;
            Vector3 origin = new Vector3(animFoot.x, rootY + t.footRayUp, animFoot.z);
            float minNormalY = Mathf.Cos(t.maxFootAngle * Mathf.Deg2Rad);

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, t.footRayUp + t.footRayDown, mask, QueryTriggerInteraction.Ignore)
                && hit.normal.y >= minNormalY)
            {
                offset = Mathf.Clamp(hit.point.y - rootY, -t.maxStepDown, t.maxStepUp);
                normal = hit.normal;
#if UNITY_EDITOR
                _debugHit[i] = hit.point;
#endif
            }

            _offset[i] = Mathf.SmoothDamp(_offset[i], offset, ref _offsetVel[i], t.footSmoothTime, Mathf.Infinity, dt);
            _normal[i] = Vector3.Slerp(_normal[i], normal, 1f - Mathf.Exp(-dt / Mathf.Max(0.001f, t.footSmoothTime)));
        }

        private void Place(AvatarIKGoal goal, int i, Vector3 animPos, Quaternion animRot, float plant)
        {
            Vector3 target = animPos + Vector3.up * (_offset[i] * plant);
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, _normal[i]);
            SetFootWeights(goal, _weight, _weight * plant);
            _animator.SetIKPosition(goal, target);
            _animator.SetIKRotation(goal, tilt * animRot);
        }

        private void SetFootWeights(AvatarIKGoal goal, float position, float rotation)
        {
            _animator.SetIKPositionWeight(goal, position);
            _animator.SetIKRotationWeight(goal, rotation);
        }

#if UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || _weight <= 0f) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(_debugHit[Left], 0.03f);
            Gizmos.DrawWireSphere(_debugHit[Right], 0.03f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * _pelvis);
        }
#endif
    }
}
