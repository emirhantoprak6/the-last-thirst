using UnityEngine;
using Velum.Core;
using Velum.World;

namespace Velum.Audio
{
    public class OpeningAmbience : MonoBehaviour
    {
        [Header("Bağlantılar")]
        [Tooltip("Başlangıç kapısının menteşesindeki TriggeredMover (_World_Additions/BaslangicKapisi/KapiMentese). Kapı bitince (tam açık) ses girer.")]
        [SerializeField] private TriggeredMover _door;
        [Tooltip("Müzik ve rüzgâr zeminini yöneten MusicDirector (_World_Additions/Ses/MusicDirector).")]
        [SerializeField] private MusicDirector _musicDirector;

        [Header("Kapı gıcırtısı")]
        [Tooltip("Kapı açılmaya başlarken bir kez çalar (CV01). Boşsa sessiz.")]
        [SerializeField] private AudioClip _doorOpenClip;
        [Tooltip("Gıcırtı seviyesi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _doorOpenVolume = 0.9f;

        [Header("Giriş zamanı")]
        [Tooltip("Kapı tam açıldıktan sonra sesin girmesine kadar bekleme (s). Oyuncu dışarıyı görsün diye kısa bir nefes.")]
        [Min(0f)] [SerializeField] private float _startDelay = 0.4f;

        [Header("Rüzgâr")]
        [Tooltip("MusicDirector'daki rüzgâr zemininin girme süresi (s).")]
        [Min(0.05f)] [SerializeField] private float _windFadeIn = 5f;

        [Header("Kuşlar")]
        [Tooltip("Kuş ötüşü döngüsü (OR13). Boşsa yalnız tekil çağrılar çalar.")]
        [SerializeField] private AudioClip _birdLoop;
        [Tooltip("Kuş döngüsü seviyesi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _birdLoopVolume = 0.5f;
        [Tooltip("Kuş sesinin girme süresi (s).")]
        [Min(0.05f)] [SerializeField] private float _birdFadeIn = 4f;
        [Tooltip("Aralıklı tekil kuş çağrıları (OR11a-c). Rastgele biri seçilir. Boşsa çalmaz.")]
        [SerializeField] private AudioClip[] _birdCalls = new AudioClip[0];
        [Tooltip("Tekil çağrı seviyesi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _callVolume = 0.6f;
        [Tooltip("İki çağrı arası rastgele bekleme aralığı (s): x en az, y en çok.")]
        [SerializeField] private Vector2 _callInterval = new Vector2(6f, 16f);

        [Header("Uzaklaşınca sönme")]
        [Tooltip("Oyuncu kapıdan bu mesafeye (m) kadar uzaktayken kuşlar tam ses.")]
        [Min(0f)] [SerializeField] private float _birdsNearDistance = 20f;
        [Tooltip("Oyuncu kapıdan bu mesafeden (m) uzaktayken kuşlar tamamen sessiz.")]
        [Min(0.1f)] [SerializeField] private float _birdsFarDistance = 70f;

        private AudioSource _doorSource;
        private AudioSource _loopSource;
        private AudioSource _callSource;

        private bool _checked;
        private bool _sawClosed;
        private bool _creakPlayed;
        private bool _openReached;
        private bool _started;
        private float _startTimer;
        private float _birdGain;
        private float _nextCall;

        private void Awake()
        {
            _doorSource = CreateSource("KapiGicirtisi", 1f);
            _doorSource.minDistance = 2f;
            _doorSource.maxDistance = 25f;
            _loopSource = CreateSource("KusDongusu", 0f);
            _loopSource.loop = true;
            _callSource = CreateSource("KusCagrilari", 0f);

            if (_door == null || _musicDirector == null)
            {
                Debug.LogWarning("[OpeningAmbience] Kapı mover'ı ya da MusicDirector atanmamış; açılış sesi çalmaz.", this);
                if (_musicDirector != null) _musicDirector.StartAmbience(0.05f);
            }
            else
                _doorSource.transform.position = _door.transform.position;
        }

        private AudioSource CreateSource(string sourceName, float spatialBlend)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = spatialBlend;
            return s;
        }

        private void Update()
        {
            if (_door == null || _musicDirector == null) { enabled = false; return; }

            if (!_checked)
            {
                _checked = true;
                _sawClosed = !_door.IsPlayed;
            }

            float dt = Time.deltaTime;

            if (!_creakPlayed && _sawClosed && _door.IsPlayed)
            {
                _creakPlayed = true;
                if (_doorOpenClip != null)
                    _doorSource.PlayOneShot(_doorOpenClip, _doorOpenVolume * AudioVolumes.Sfx * AudioVolumes.Master);
            }

            if (!_started)
            {
                if (!_door.IsDone) return;
                if (!_openReached)
                {
                    _openReached = true;
                    _startTimer = _sawClosed ? _startDelay : 0f;
                }
                _startTimer -= dt;
                if (_startTimer > 0f) return;
                Begin();
            }

            UpdateBirds(dt);
        }

        private void Begin()
        {
            _started = true;
            _musicDirector.StartAmbience(_windFadeIn);

            _loopSource.clip = _birdLoop;
            _loopSource.volume = 0f;
            _nextCall = Time.time + Random.Range(_callInterval.x, _callInterval.y) * 0.5f;
        }

        private void UpdateBirds(float dt)
        {
            _birdGain = Mathf.MoveTowards(_birdGain, 1f, dt / Mathf.Max(0.05f, _birdFadeIn));
            float dist = Vector3.Distance(PlayerLocator.Position, _door.transform.position);
            float proximity = 1f - Mathf.InverseLerp(_birdsNearDistance, Mathf.Max(_birdsNearDistance + 0.1f, _birdsFarDistance), dist);
            float level = _birdGain * proximity * AudioVolumes.Ambience * AudioVolumes.Master;

            if (_birdLoop != null)
            {
                float vol = _birdLoopVolume * level;
                _loopSource.volume = vol;
                if (vol > 0.001f && !_loopSource.isPlaying) _loopSource.Play();
                else if (vol <= 0.001f && _loopSource.isPlaying) _loopSource.Stop();
            }

            if (_birdCalls.Length == 0 || Time.time < _nextCall) return;
            _nextCall = Time.time + Random.Range(_callInterval.x, _callInterval.y);
            if (level <= 0.001f) return;

            AudioClip clip = _birdCalls[Random.Range(0, _birdCalls.Length)];
            if (clip == null) return;
            _callSource.pitch = Random.Range(0.95f, 1.05f);
            _callSource.panStereo = Random.Range(-0.7f, 0.7f);
            _callSource.PlayOneShot(clip, _callVolume * level);
        }
    }
}
