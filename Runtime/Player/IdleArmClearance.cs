using UnityEngine;

namespace Velum.Player
{
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(Animator))]
    public class IdleArmClearance : MonoBehaviour
    {
        [Tooltip("Idle'da sol üst kolun gövdeden dışa açılması (°). Sol el hâlâ kıyafete giriyorsa artır.")]
        [Range(0f, 20f)] [SerializeField] private float _leftOutward = 7f;
        [Tooltip("Idle'da sağ üst kolun gövdeden dışa açılması (°). Sağ el temizse 0 bırak.")]
        [Range(0f, 20f)] [SerializeField] private float _rightOutward = 0f;
        [Tooltip("Idle'a girip çıkarken açılmanın oturma süresi (s).")]
        [SerializeField] private float _blendTime = 0.25f;

        private Animator _animator;
        private Transform _leftUpperArm;
        private Transform _rightUpperArm;
        private float _weight;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (!_animator.isHuman)
            {
                enabled = false;
                return;
            }
            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }

        private void LateUpdate()
        {
            bool idle = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash == PlayerAnimatorBridge.StateIdle
                        && !_animator.IsInTransition(0);
            _weight = Mathf.MoveTowards(_weight, idle ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, _blendTime));
            if (_weight <= 0.001f) return;

            Vector3 forward = transform.forward;
            Rotate(_leftUpperArm, forward, -_leftOutward * _weight);
            Rotate(_rightUpperArm, forward, _rightOutward * _weight);
        }

        private static void Rotate(Transform bone, Vector3 worldAxis, float degrees)
        {
            if (bone == null || degrees == 0f) return;
            bone.rotation = Quaternion.AngleAxis(degrees, worldAxis) * bone.rotation;
        }
    }
}
