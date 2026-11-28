using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class WindVolume : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        [Header("Güç (Bölüm 11.8.2)")]
        [Tooltip("Rüzgâr gücünün alt sınırı (0–1). Kanon: 0.7.")]
        [Range(0f, 1f)] [SerializeField] private float _minStrength = 0.7f;
        [Tooltip("Rüzgâr gücünün üst sınırı (0–1). Kanon: 1.0.")]
        [Range(0f, 1f)] [SerializeField] private float _maxStrength = 1f;
        [Tooltip("Güç dalgasının periyodu (s). Kanon: 3–5.")]
        [SerializeField] private float _gustPeriod = 4f;

        [Header("Oyuncu etkisi")]
        [Tooltip("Tam güçte zemin hız çarpanı. Kanon: 0.72. Ayak kayması görünürse 0.8.")]
        [Range(0.3f, 1f)] [SerializeField] private float _speedMultiplier = 0.72f;
        [Tooltip("Alana girip çıkarken rüzgârın açılıp kapanma süresi (s). Kanon: 0.5.")]
        [SerializeField] private float _blendTime = 0.5f;

        [Header("Darbe ritmi (K-20 S9) — boşsa eski sürekli rüzgâr")]
        [Tooltip("Sakin → telgraf → darbe döngüsü. Atanmamışsa Perlin dalgası (Bölüm 11.8.2).")]
        [SerializeField] private GustPattern _gustPattern;

        private bool _playerInside;
        private float _weight;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;
            _playerInside = true;
#if UNITY_EDITOR
            Debug.Log($"[WindVolume] Oyuncu girdi: {name}", this);
#endif
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;
            _playerInside = false;
#if UNITY_EDITOR
            Debug.Log($"[WindVolume] Oyuncu çıktı: {name}", this);
#endif
        }

        private void OnDisable()
        {
            _playerInside = false;
            _weight = 0f;
            WindState.Clear();
        }

        private void Update()
        {
            float target = _playerInside ? 1f : 0f;
            if (Mathf.Approximately(_weight, target) && target == 0f) return;

            _weight = Mathf.MoveTowards(_weight, target, Time.deltaTime / Mathf.Max(0.01f, _blendTime));

            float gust = Mathf.PerlinNoise(Time.time / Mathf.Max(0.1f, _gustPeriod), 0.37f);
            float strength = Mathf.Lerp(_minStrength, _maxStrength, gust) * _weight;
            float speedMul = Mathf.Lerp(1f, _speedMultiplier, strength);

            Vector3 dir = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (_gustPattern != null && RegenerationSettings.Active.gustsEnabled)
            {
                ApplyGust(dir);
                return;
            }
            WindState.Set(dir, strength, speedMul);
        }

        private void ApplyGust(Vector3 dir)
        {
            var g = RegenerationSettings.Active.gust;
            WindState.GustPhase phase = _gustPattern.Evaluate(Time.time, out float p);
            float strength;
            switch (phase)
            {
                case WindState.GustPhase.Telegraph: strength = Mathf.Lerp(_minStrength, _maxStrength, p * 0.5f); break;
                case WindState.GustPhase.Gust: strength = _maxStrength; break;
                default: strength = _minStrength; break;
            }
            strength *= _weight;

            bool sheltered = WindState.IsSheltered;
            if (sheltered) strength *= g.shelterStrength;
            bool gusting = phase == WindState.GustPhase.Gust && !sheltered;
            float speedMul = gusting ? Mathf.Lerp(1f, g.gustSpeedMultiplier, _weight) : Mathf.Lerp(1f, _speedMultiplier, strength);
            Vector3 push = gusting ? dir * (g.pushbackSpeed * _weight) : Vector3.zero;

            WindState.Set(dir, strength, speedMul);
            WindState.SetGust(_weight > 0f ? phase : WindState.GustPhase.None, push);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.6f, 0.75f, 0.9f, 0.2f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.DrawLine(box.center, box.center + Vector3.forward * 2f);
        }
#endif
    }
}
