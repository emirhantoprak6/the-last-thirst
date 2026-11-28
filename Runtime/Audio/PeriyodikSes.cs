using UnityEngine;
using Velum.Core;
using Velum.World;

namespace Velum.Audio
{
    [RequireComponent(typeof(BoxCollider))]
    public class PeriyodikSes : MonoBehaviour
    {
        [Tooltip("Çalınacak ses.")]
        [SerializeField] private AudioClip _clip;
        [Tooltip("İki çalış arası süre (s).")]
        [Min(1f)] [SerializeField] private float _aralik = 10f;
        [Tooltip("Ses seviyesi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _seviye = 0.8f;
        [Tooltip("Sesin duyulduğu en büyük mesafe (m).")]
        [Min(5f)] [SerializeField] private float _menzil = 80f;
        [Tooltip("Sesin yavaşça yükseldiği süre (s).")]
        [Min(0f)] [SerializeField] private float _fadeIn = 1.5f;
        [Tooltip("Sesin yavaşça söndüğü süre (s); klibin sonuna denk gelir.")]
        [Min(0f)] [SerializeField] private float _fadeOut = 2f;
        [Tooltip("Oyuncu etiketi.")]
        [SerializeField] private string _playerTag = "Player";

        private AudioSource _src;
        private bool _inside;
        private float _next;
        private float _playStart;
        private float _playLen;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            var go = new GameObject("PeriyodikSes_Kaynak");
            go.transform.SetParent(transform, false);
            _src = go.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0.85f;
            _src.rolloffMode = AudioRolloffMode.Linear;
            _src.minDistance = 8f;
            _src.maxDistance = _menzil;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;
            _inside = true;
            _next = Time.time + 1.5f;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(_playerTag)) _inside = false;
        }

        private void Update()
        {
            if (!_inside || _clip == null || Time.time < _next) return;
            _next = Time.time + _aralik;
            _src.transform.position = SourcePosition();
            _src.pitch = Random.Range(0.96f, 1.04f);
            _src.clip = _clip;
            _src.volume = 0f;
            _src.Play();
            _playStart = Time.time;
            _playLen = _clip.length / Mathf.Max(0.1f, _src.pitch);
        }

        private void LateUpdate()
        {
            if (_src == null || !_src.isPlaying) return;
            float t = Time.time - _playStart;
            float a = _fadeIn > 0f ? Mathf.Clamp01(t / _fadeIn) : 1f;
            float b = _fadeOut > 0f ? Mathf.Clamp01((_playLen - t) / _fadeOut) : 1f;
            _src.volume = _seviye * Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b)) * AudioVolumes.Sfx * AudioVolumes.Master;
        }

        private Vector3 SourcePosition()
        {
            Vector3 best = transform.position;
            float bestD = float.MaxValue;
            Vector3 p = PlayerLocator.Exists ? PlayerLocator.Position : transform.position;
            var masters = SmokeMaster.ActiveMasterList;
            for (int i = 0; i < masters.Count; i++)
            {
                SmokeMaster m = masters[i];
                if (m == null) continue;
                float d = (m.transform.position - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = m.transform.position; }
            }
            return best;
        }
    }
}
