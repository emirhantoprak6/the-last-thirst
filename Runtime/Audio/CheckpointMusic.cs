using UnityEngine;

namespace Velum.Audio
{
    public class CheckpointMusic : MonoBehaviour
    {
        [Tooltip("Kullanılmıyor (müzik MusicCue ile). Boş bırak.")]
        [SerializeField] private AudioClip _clip;
        [Tooltip("Seviye (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _volume = 0.6f;
        [Tooltip("Giriş süresi (s).")]
        [Min(0f)] [SerializeField] private float _fadeIn = 1.5f;
        [Tooltip("Çıkış süresi (s).")]
        [Min(0f)] [SerializeField] private float _fadeOut = 1.5f;
        [Tooltip("Aynı klipse baştan başlatma.")]
        [SerializeField] private bool _keepIfSame = true;
        [Tooltip("Döngü.")]
        [SerializeField] private bool _loop = true;
        [Tooltip("Bu bölgenin ortam zemini (rüzgâr, mağara uğultusu). Boşsa mevcut zemin sürer.")]
        [SerializeField] private AudioClip _ambience;
        [Tooltip("Bu checkpoint'te başlayan müzik en az bu kadar saniye duyulmadıysa yeniden doğuşta bir kez baştan çalar (sn). 0 = kapalı.")]
        [Min(0f)] [SerializeField] private float _minHeardSeconds = 3f;

        public AudioClip Clip => _clip;
        public AudioClip Ambience => _ambience;
        public float Volume => _volume;
        public float FadeIn => _fadeIn;
        public float FadeOut => _fadeOut;
        public bool KeepIfSame => _keepIfSame;
        public bool Loop => _loop;
        public float MinHeardSeconds => _minHeardSeconds;
    }
}
