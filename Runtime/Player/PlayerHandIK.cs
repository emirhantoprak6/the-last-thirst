using UnityEngine;

namespace Velum.Player
{
    [RequireComponent(typeof(Animator))]
    public class PlayerHandIK : MonoBehaviour
    {
        private const int Left = 0;
        private const int Right = 1;

        [Tooltip("IK ağırlığının 0↔1 geçiş süresi (s).")]
        [SerializeField] private float _blendTime = 0.15f;
        [Tooltip("Yüzey modunda omuz–el mesafesinin kol boyuna en fazla oranı. 1'e yaklaştıkça kol düzleşir ve dirsek ters kırılabilir.")]
        [Range(0.8f, 1f)] [SerializeField] private float _maxReach = 0.94f;
        [Tooltip("Yüzey modunda dirsek ipucunun omuz–el ortasından aşağı kayması (m). Dirsek aşağı baksın, geriye kırılmasın.")]
        [SerializeField] private float _elbowHintDown = 0.25f;
        [Tooltip("Yüzey modunda dirsek ipucunun gövdeden dışa kayması (m).")]
        [SerializeField] private float _elbowHintOut = 0.15f;

        private Animator _animator;
        private Vector3 _left;
        private Vector3 _right;
        private Quaternion _rotation = Quaternion.identity;
        private float _weight;
        private float _targetWeight;
        private bool _surfaceMode;
        private bool _leftOnly;
        private Vector3 _planePoint;
        private Vector3 _planeNormal;
        private float _palmOffset;

        private readonly Transform[] _upperArm = new Transform[2];
        private readonly Transform[] _hand = new Transform[2];
        private readonly Transform[] _fingerTip = new Transform[2];
        private readonly float[] _armLength = new float[2];
        private readonly float[] _fingerReach = new float[2];

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (!_animator.isHuman) return;
            CacheArm(Left, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                     HumanBodyBones.LeftMiddleDistal, HumanBodyBones.LeftMiddleProximal);
            CacheArm(Right, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                     HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightMiddleProximal);
        }

        private void CacheArm(int i, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand,
                              HumanBodyBones tip, HumanBodyBones tipFallback)
        {
            _upperArm[i] = _animator.GetBoneTransform(upper);
            Transform lowerArm = _animator.GetBoneTransform(lower);
            _hand[i] = _animator.GetBoneTransform(hand);
            _fingerTip[i] = _animator.GetBoneTransform(tip);
            if (_fingerTip[i] == null) _fingerTip[i] = _animator.GetBoneTransform(tipFallback);

            if (_upperArm[i] != null && lowerArm != null && _hand[i] != null)
            {
                _armLength[i] = Vector3.Distance(_upperArm[i].position, lowerArm.position)
                              + Vector3.Distance(lowerArm.position, _hand[i].position);
            }
        }

        public void SetTargets(Vector3 left, Vector3 right, Quaternion handRotation)
        {
            _left = left;
            _right = right;
            _rotation = handRotation;
            _surfaceMode = false;
            _leftOnly = false;
            _targetWeight = 1f;
        }

        public void SetLeftHand(Vector3 left, Quaternion handRotation)
        {
            _left = left;
            _rotation = handRotation;
            _surfaceMode = false;
            _leftOnly = true;
            _targetWeight = 1f;
        }

        public bool IsLeftHandOnly => _leftOnly && !_surfaceMode;

        public void SetSurface(Vector3 point, Vector3 normal, float palmOffset)
        {
            _planePoint = point;
            _planeNormal = normal;
            _palmOffset = palmOffset;
            _surfaceMode = true;
            _leftOnly = false;
            _targetWeight = 1f;
        }

        public void Release() => _targetWeight = 0f;

        public bool IsFullyReleased => _weight <= 0f && _targetWeight <= 0f;

        private void OnAnimatorIK(int layerIndex)
        {
            _weight = Mathf.MoveTowards(_weight, _targetWeight, Time.deltaTime / Mathf.Max(0.01f, _blendTime));

            if (_surfaceMode)
            {
                ApplySurface(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, Left);
                ApplySurface(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, Right);
                return;
            }

            ApplyGoal(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, _left);
            if (_leftOnly)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                return;
            }
            ApplyGoal(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, _right);
        }

        private void LateUpdate()
        {
            if (!_surfaceMode || _weight <= 0f) return;
            for (int i = 0; i < 2; i++)
            {
                _fingerReach[i] = _hand[i] != null && _fingerTip[i] != null
                    ? Mathf.Max(0f, Vector3.Dot(_hand[i].position - _fingerTip[i].position, _planeNormal))
                    : 0f;
            }
        }

        private void ApplySurface(AvatarIKGoal goal, AvatarIKHint hint, int i)
        {
            _animator.SetIKRotationWeight(goal, 0f);
            _animator.SetIKPositionWeight(goal, _weight);
            _animator.SetIKHintPositionWeight(hint, _weight);
            if (_weight <= 0f) return;

            Vector3 animated = _animator.GetIKPosition(goal);
            float gap = Vector3.Dot(animated - _planePoint, _planeNormal);

            float wristGap = _palmOffset;
            Vector3 target = ClampReach(i, animated + _planeNormal * (wristGap - gap));
            _animator.SetIKPosition(goal, target);

            if (_upperArm[i] == null) return;

            Vector3 side = i == Left ? -transform.right : transform.right;
            Vector3 elbowHint = (_upperArm[i].position + target) * 0.5f
                              + Vector3.down * _elbowHintDown + side * _elbowHintOut;
            _animator.SetIKHintPosition(hint, elbowHint);
        }

        private Vector3 ClampReach(int i, Vector3 target)
        {
            if (_upperArm[i] == null || _armLength[i] <= 0f) return target;
            Vector3 shoulder = _upperArm[i].position;
            Vector3 toTarget = target - shoulder;
            float max = _armLength[i] * _maxReach;
            return toTarget.sqrMagnitude > max * max ? shoulder + toTarget.normalized * max : target;
        }

        private void ApplyGoal(AvatarIKGoal goal, AvatarIKHint hint, Vector3 position)
        {
            _animator.SetIKHintPositionWeight(hint, 0f);
            _animator.SetIKPositionWeight(goal, _weight);
            _animator.SetIKRotationWeight(goal, _weight * 0.5f);
            if (_weight <= 0f) return;
            _animator.SetIKPosition(goal, position);
            _animator.SetIKRotation(goal, _rotation);
        }
    }
}
