using System.Collections.Generic;
using UnityEngine;

namespace Velum.Player
{
    [DefaultExecutionOrder(10000)]
    [RequireComponent(typeof(Animator))]
    public class SpiderVerseAnimator : MonoBehaviour
    {
        [Tooltip("Basamaklı animasyon açık mı? Kapalıyken animasyon her karede akar.")]
        [SerializeField] private bool _enableSteppedEffect = true;
        [Tooltip("Normal lokomosyon/koşuda iskeletin poz hızı (FPS). 30 = 'on twos' (60 FPS oyunda her iki karede bir poz).")]
        [SerializeField] private float _normalFps = 30f;
        [Tooltip("Animasyon geçişlerinde (iniş, vault, eylem başı/sonu) poz hızı (FPS). 12 = stop-motion vurgusu.")]
        [SerializeField] private float _transitionFps = 12f;
        [Tooltip("Geçiş bittikten sonra düşük FPS'in sürdüğü ek süre (s). Darbe pozu bir an daha 'tutulur'.")]
        [SerializeField] private float _transitionHoldTime = 0.1f;

        private Animator _animator;
        private Transform[] _bones;
        private Vector3[] _heldPositions;
        private Quaternion[] _heldRotations;
        private float _accumulator;
        private float _transitionTimer;
        private bool _hasPose;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            CollectBones();
        }

        private void CollectBones()
        {
            var unique = new HashSet<Transform>();
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                foreach (Transform bone in smr.bones)
                {
                    if (bone != null && bone != transform) unique.Add(bone);
                }
            }

            _bones = new Transform[unique.Count];
            unique.CopyTo(_bones);
            _heldPositions = new Vector3[_bones.Length];
            _heldRotations = new Quaternion[_bones.Length];
        }

        private void OnDisable() => _hasPose = false;

        private void LateUpdate()
        {
            if (!_enableSteppedEffect || _bones.Length == 0)
            {
                _hasPose = false;
                return;
            }

            float dt = Time.deltaTime;
            if (_animator.IsInTransition(0)) _transitionTimer = _transitionHoldTime;
            else if (_transitionTimer > 0f) _transitionTimer -= dt;
            bool transition = _animator.IsInTransition(0) || _transitionTimer > 0f;

            float fps = Mathf.Max(1f, transition ? _transitionFps : _normalFps);
            float frameTime = 1f / fps;

            _accumulator += dt;
            if (!_hasPose || _accumulator >= frameTime)
            {
                _accumulator = Mathf.Min(_accumulator - frameTime, frameTime);
                if (_accumulator < 0f) _accumulator = 0f;
                CapturePose();
                return;
            }

            ApplyHeldPose();
        }

        private void CapturePose()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].GetLocalPositionAndRotation(out _heldPositions[i], out _heldRotations[i]);
            }
            _hasPose = true;
        }

        private void ApplyHeldPose()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].SetLocalPositionAndRotation(_heldPositions[i], _heldRotations[i]);
            }
        }
    }
}
