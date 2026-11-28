using UnityEngine;

namespace Velum.World.Sentinels
{
    public class SentinelEyeView : MonoBehaviour
    {
        [Tooltip("Göz mesh prefab'ı (DUMAN_GOZ).")]
        [SerializeField] private GameObject _eyePrefab;
        [Tooltip("Bağlı SentinelBrain (bakış yönü kaynağı).")]
        [SerializeField] private SentinelBrain _brain;
        [Tooltip("Gözün duman merkezine göre yerel konumu. Göz dumanın içinde yarı gömülü durur.")]
        [SerializeField] private Vector3 _localOffset = new Vector3(0f, -0.2f, 0f);
        [Tooltip("Göz prefab'ının temel ölçeğine göre çarpan (20→50 için 2.5).")]
        [SerializeField] private float _eyeScale = 2.5f;
        [Tooltip("Bakış yönüne dönüş hızı (°/s).")]
        [SerializeField] private float _turnSpeed = 180f;
        [Tooltip("Gözün bakış yönünde dumandan taşma payı (m): yarı gömülü durur, ön taraftaki duman parçacıkları gözü örtmez.")]
        [SerializeField, Min(0f)] private float _gazeForwardOffset = 0.3f;
        [Tooltip("Kamera bu mesafeden (m) uzaklaşınca göz ekranda sabit boyda kalsın diye büyümeye başlar.")]
        [SerializeField] private float _boostStartDistance = 6f;
        [Tooltip("Büyümenin en yüksek değere ulaştığı kamera mesafesi (m).")]
        [SerializeField] private float _boostEndDistance = 22f;
        [Tooltip("Uzak mesafedeki en büyük ek ölçek çarpanı (1 = büyütme yok). 20 m'de gözün okunması için.")]
        [SerializeField, Min(1f)] private float _maxDistanceBoost = 2.2f;

        private GameObject _eyeInstance;
        private Transform _eyeTransform;
        private Camera _camera;
        private float _fade = 1f;
        private float _fadeTarget = 1f;
        private float _fadeSpeed = 10f;

        private void Awake()
        {
            if (_brain == null) _brain = GetComponent<SentinelBrain>() ?? GetComponentInParent<SentinelBrain>();

            if (_brain != null && _brain.Settings != null && !_brain.Settings.hasEyeView) { enabled = false; return; }
#if UNITY_EDITOR
            if (_eyePrefab == null)
                _eyePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Velum/Prefabs/Props/PF_DUMAN_GOZ.prefab");
#endif
            if (_eyePrefab != null)
            {
                _eyeInstance = Instantiate(_eyePrefab, transform);
                _eyeInstance.transform.localPosition = _localOffset;
                _eyeInstance.transform.localScale = Vector3.one * _eyeScale;
                _eyeTransform = _eyeInstance.transform;
                _eyeInstance.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_eyeInstance != null) Destroy(_eyeInstance);
        }

        public void SetVisible(bool visible)
        {
            if (_eyeInstance == null) return;
            if (visible)
            {
                if (_camera == null) _camera = Camera.main;
                if (_fadeTarget <= 0f) { _fade = 1f; _fadeTarget = 1f; _fadeSpeed = 10f; }
                if (!_eyeInstance.activeSelf) _eyeInstance.SetActive(true);
            }
            else if (_eyeInstance.activeSelf)
            {
                _eyeInstance.SetActive(false);
            }
        }

        public void FadeOut(float duration)
        {
            _fadeTarget = 0f;
            _fadeSpeed = 1f / Mathf.Max(0.05f, duration);
        }

        public void FadeIn(float duration)
        {
            if (_eyeInstance == null) return;
            _eyeInstance.SetActive(true);
            _fade = 0f;
            _fadeTarget = 1f;
            _fadeSpeed = 1f / Mathf.Max(0.05f, duration);
        }

        private void Update()
        {
            if (_eyeInstance == null || _brain == null || !_eyeInstance.activeSelf) return;
            _fade = Mathf.MoveTowards(_fade, _fadeTarget, _fadeSpeed * Time.deltaTime);

            Vector3 dir = _brain.GazeDirection;
            if (dir.sqrMagnitude < 0.0001f) dir = _brain.transform.forward;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
            _eyeTransform.rotation = Quaternion.RotateTowards(_eyeTransform.rotation, target, _turnSpeed * Time.deltaTime);
            _eyeTransform.position = transform.TransformPoint(_localOffset) + _eyeTransform.forward * _gazeForwardOffset;

            float boost = 1f;
            if (_camera != null)
            {
                float d = Vector3.Distance(_camera.transform.position, _eyeTransform.position);
                boost = Mathf.Lerp(1f, _maxDistanceBoost, Mathf.InverseLerp(_boostStartDistance, _boostEndDistance, d));
            }
            _eyeTransform.localScale = Vector3.one * (_eyeScale * boost * _fade);
        }
    }
}
