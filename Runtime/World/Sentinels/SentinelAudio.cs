using UnityEngine;
using Velum.Audio;
using Velum.Core;

namespace Velum.World.Sentinels
{
    [RequireComponent(typeof(SentinelBrain))]
    public sealed class SentinelAudio : MonoBehaviour
    {
        private const float FadeSeconds = 0.4f;

        [Tooltip("Ses ayarları (Settings/Tuning/VelumAudioSettings.asset).")]
        [SerializeField] private VelumAudioSettings _settings;

        private SentinelBrain _brain;
        private AudioSource _loop;
        private AudioSource _shot;
        private float _fade;
        private AudioClip _boundClip;
        private bool _prevStrike;

        public void Configure(VelumAudioSettings settings) => _settings = settings;

        private void Awake()
        {
            _brain = GetComponent<SentinelBrain>();
            _loop = CreateSource(true);

            _loop.rolloffMode = AudioRolloffMode.Custom;
            _loop.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f)));
            _shot = CreateSource(false);

            _loop.rolloffMode = AudioRolloffMode.Custom;
            _loop.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f)));
        }

        private void OnEnable() => SentinelBrain.StateChanged += OnStateChanged;

        private void OnDisable() => SentinelBrain.StateChanged -= OnStateChanged;

        private AudioSource CreateSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        private void Update()
        {
            if (_settings == null || _brain == null) return;
            AudioClip clip = _settings.smokeBreathLoop;
            if (clip != _boundClip)
            {
                _boundClip = clip;
                _loop.clip = clip;
                if (clip == null) _loop.Stop();
            }
            _loop.minDistance = 0.5f;
            _loop.maxDistance = Mathf.Max(0.5f, _settings.smokeBreathFar);

            bool audible = _brain.Present && _brain.State != SentinelState.Banished && clip != null;
            _fade = Mathf.MoveTowards(_fade, audible ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            if (clip == null) return;
            if (_fade > 0.001f && !_loop.isPlaying) _loop.Play();
            if (_fade <= 0.001f && _loop.isPlaying) _loop.Stop();
            if (!_loop.isPlaying) return;

            _loop.pitch = Mathf.Lerp(1f, _brain.Settings.idlePitchMax, Mathf.Clamp01(_brain.Awareness));

            float distance = Vector3.Distance(transform.position, PlayerSense.FeetPos);
            float t = Mathf.InverseLerp(_settings.smokeBreathFar, _settings.smokeBreathNear, distance);
            float proximity = _settings.smokeBreathCurve != null ? _settings.smokeBreathCurve.Evaluate(t) : t;
            _loop.volume = _fade * Mathf.Clamp01(proximity) * _settings.smokeBreathVolume * AudioVolumes.Sfx * AudioVolumes.Master;

            bool strike = _brain.State == SentinelState.Lunge && _brain.LungeStage == LungePhase.Strike;
            if (strike && !_prevStrike && _settings.sentinelStrike != null)
                _shot.PlayOneShot(_settings.sentinelStrike, _settings.sentinelVolume * AudioVolumes.Sfx * AudioVolumes.Master);
            _prevStrike = strike;
        }

        private void OnStateChanged(SentinelBrain brain, SentinelState from, SentinelState to)
        {
            if (brain != _brain || _settings == null) return;
            if (to == SentinelState.Alert && _settings.sentinelAlert != null)
                _shot.PlayOneShot(_settings.sentinelAlert, _settings.sentinelVolume * AudioVolumes.Sfx * AudioVolumes.Master);
            else if (to == SentinelState.Lunge && _settings.sentinelLunge != null)
                _shot.PlayOneShot(_settings.sentinelLunge, _settings.sentinelVolume * AudioVolumes.Sfx * AudioVolumes.Master);
        }
    }
}
