using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Animator))]
    public class WindLeanRig : MonoBehaviour
    {
        [Tooltip("Tam rüzgâr gücünde toplam gövde eğimi (°). Kanon: 12–18.")]
        [Range(0f, 25f)] [SerializeField] private float _maxLean = 15f;
        [Tooltip("Eğimin Spine'a düşen payı; kalan Chest'e (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _spineShare = 0.4f;
        [Tooltip("Tam rüzgârda başın aşağı eğimi (°). Kanon: 8.")]
        [Range(0f, 20f)] [SerializeField] private float _headDown = 8f;
        [Tooltip("Rüzgâr ağırlığının oturma süresi (s). Kanon: 0.5.")]
        [SerializeField] private float _blendTime = 0.5f;

        private Transform _spine;
        private Transform _chest;
        private Transform _head;
        private float _weight;

        private void Awake()
        {
            var animator = GetComponent<Animator>();
            if (!animator.isHuman)
            {
                enabled = false;
                return;
            }
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        private void LateUpdate()
        {
            _weight = Mathf.MoveTowards(_weight, WindState.Strength, Time.deltaTime / Mathf.Max(0.01f, _blendTime));
            if (_weight <= 0.001f) return;

            Vector3 axis = Vector3.Cross(Vector3.up, -WindState.Direction);
            if (axis.sqrMagnitude < 0.0001f) return;
            axis.Normalize();

            float lean = _maxLean * _weight;
            Rotate(_spine, axis, lean * _spineShare);
            Rotate(_chest, axis, lean * (1f - _spineShare));
            Rotate(_head, transform.right, _headDown * _weight);
        }

        private static void Rotate(Transform bone, Vector3 worldAxis, float degrees)
        {
            if (bone == null) return;
            bone.rotation = Quaternion.AngleAxis(degrees, worldAxis) * bone.rotation;
        }
    }
}
