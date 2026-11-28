using UnityEngine;
using Velum.Core;
using Velum.Interaction;
using Velum.Player;

namespace Velum.Audio
{
    public class ActionAudio : MonoBehaviour
    {
        [Tooltip("Aksiyon sesi ayarları.")]
        [SerializeField] private ActionAudioSettings _settings;

        private AudioSource[] _pool;
        private int _cursor;

        private AudioSource _scrapeSource;
        private float _scrapeVolume;
        private bool _hearthInit;
        private bool _prevHearth;

        private void Awake()
        {
            _pool = new AudioSource[8];
            for (int i = 0; i < _pool.Length; i++)
            {
                var go = new GameObject("ActionSource_" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.spatialBlend = 0f;
                s.playOnAwake = false;
                s.loop = false;
                _pool[i] = s;
            }

            var scrapeGo = new GameObject("ScrapeSource");
            scrapeGo.transform.SetParent(transform, false);
            _scrapeSource = scrapeGo.AddComponent<AudioSource>();
            _scrapeSource.spatialBlend = 0f;
            _scrapeSource.playOnAwake = false;
            _scrapeSource.loop = true;
        }

        private void OnEnable()
        {
            VelumEvents.OrbCast += OnOrbCast;
            VelumEvents.OrbImpact += OnOrbImpact;
            VelumEvents.ChaseBanished += OnChaseBanished;
        }

        private void OnDisable()
        {
            VelumEvents.OrbCast -= OnOrbCast;
            VelumEvents.OrbImpact -= OnOrbImpact;
            VelumEvents.ChaseBanished -= OnChaseBanished;
        }

        private void Update()
        {
            if (_settings != null)
            {
                bool cur = HearthController.Raising;
                if (!_hearthInit)
                {
                    _prevHearth = cur;
                    _hearthInit = true;
                }
                else if (cur != _prevHearth)
                {
                    _prevHearth = cur;
                    Play(cur ? _settings.lanternOpen : _settings.lanternClose);
                }
            }

            UpdatePushScrape();
        }

        private void UpdatePushScrape()
        {
            if (_scrapeSource == null) return;
            AudioClip clip = _settings != null ? _settings.pushScrape : null;
            if (clip == null)
            {
                if (_scrapeSource.isPlaying) _scrapeSource.Stop();
                _scrapeVolume = 0f;
                return;
            }

            PushableBlock fastest = null;
            float bestLevel = 0f;
            foreach (var b in PushableBlock.All)
            {
                if (b == null) continue;
                float ss = b.SlideSpeed;
                if (ss <= 0.0001f) ss = 1f;
                float level = Mathf.Clamp01(b.CurrentSpeed / ss);
                if (level > bestLevel)
                {
                    bestLevel = level;
                    fastest = b;
                }
            }

            float baseVol = (_settings != null ? _settings.volume : 0.8f) * AudioVolumes.Sfx * AudioVolumes.Master;
            float target = bestLevel * baseVol;

            if (target > 0.001f && fastest != null)
            {
                if (!_scrapeSource.isPlaying)
                {
                    _scrapeSource.clip = clip;
                    _scrapeSource.loop = true;
                    _scrapeSource.Play();
                }
                _scrapeSource.transform.position = fastest.transform.position;
                _scrapeVolume = Mathf.MoveTowards(_scrapeVolume, target, Time.deltaTime * 20f * Mathf.Max(0.01f, baseVol));
                _scrapeSource.volume = _scrapeVolume;
            }
            else
            {
                _scrapeVolume = Mathf.MoveTowards(_scrapeVolume, 0f, Time.deltaTime * (baseVol / 0.15f));
                _scrapeSource.volume = _scrapeVolume;
                if (_scrapeVolume <= 0.001f && _scrapeSource.isPlaying) _scrapeSource.Stop();
            }
        }

        private void OnOrbCast(Vector3 pos) { Play(_settings != null ? _settings.orbCast : null); }
        private void OnOrbImpact(Vector3 pos) { Play(_settings != null ? _settings.orbImpact : null); }
        private void OnChaseBanished(Vector3 pos) { Play(_settings != null ? _settings.chaseBanished : null); }

        public void Play(AudioClip clip)
        {
            if (clip == null || _pool == null || _pool.Length == 0) return;
            var src = _pool[_cursor];
            _cursor = (_cursor + 1) % _pool.Length;
            src.clip = clip;
            src.pitch = _settings != null ? UnityEngine.Random.Range(_settings.pitchRange.x, _settings.pitchRange.y) : 1f;
            src.volume = (_settings != null ? _settings.volume : 0.8f) * AudioVolumes.Sfx * AudioVolumes.Master;
            src.Play();
        }
    }
}
