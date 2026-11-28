using UnityEngine;

namespace Velum.World.Ambient
{
    public class BirdFlock : MonoBehaviour
    {
        [Tooltip("Kuş prefab'ı (Vulture).")]
        [SerializeField] private GameObject _prefab;
        [Tooltip("Sürüdeki kuş sayısı.")]
        [SerializeField] private int _count = 8;
        [Tooltip("Dönüş yarıçapı (m).")]
        [SerializeField] private float _radius = 40f;
        [Tooltip("Yükseklik (m).")]
        [SerializeField] private float _height = 60f;
        [Tooltip("Dönüş hızı (derece/s).")]
        [SerializeField] private float _orbitSpeed = 12f;
        [Tooltip("Kuşlar arasındaki faz farkı.")]
        [SerializeField] private float _phaseSpread = 1f;

        private Transform[] _birds;
        private float[] _phase;

        private void Awake()
        {
            if (_prefab == null) return;
            _birds = new Transform[_count];
            _phase = new float[_count];
            for (int i = 0; i < _count; i++)
            {
                var go = Instantiate(_prefab, transform);
                go.name = "Bird_" + i;
                _birds[i] = go.transform;
                _phase[i] = (float)i / Mathf.Max(1, _count) * Mathf.PI * 2f;
            }
        }

        private void Update()
        {
            if (_birds == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _birds.Length; i++)
            {
                _phase[i] += _orbitSpeed * Mathf.Deg2Rad * dt * (1f + (i % 3) * 0.05f);
                float a = _phase[i];
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(a) * _radius, _height + Mathf.Sin(a * 2f) * 3f, Mathf.Sin(a) * _radius);
                _birds[i].position = pos;
                Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                if (tangent.sqrMagnitude > 0.0001f)
                    _birds[i].rotation = Quaternion.LookRotation(tangent, Vector3.up);
            }
        }
    }
}
