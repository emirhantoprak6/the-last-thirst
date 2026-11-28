using System;
using UnityEngine;
using Velum.Core;
using Velum.World;

namespace Velum.Audio
{
    public class SmokeAudio : MonoBehaviour
    {
        [Tooltip("Ses ayarları (Settings/Tuning/VelumAudioSettings.asset).")]
        [SerializeField] private VelumAudioSettings _settings;

        private AudioSource _source;
        private SmokeChaser _chaser;
        private SmokeMaster _master;
        private float _fade;
        private float _targetFade;

        public void Configure(VelumAudioSettings settings)
        {
            _settings = settings;
            ApplySettings();
        }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();

            _chaser = GetComponent<SmokeChaser>();
            _master = GetComponent<SmokeMaster>();

            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.dopplerLevel = 0f;
            _source.spread = 60f;
            _source.rolloffMode = AudioRolloffMode.Custom;

            _source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f)));

            ApplySettings();

            if (_chaser != null) _chaser.Lunged += OnLunged;
        }

        private void OnEnable()
        {
            VelumEvents.ChaseBanished += OnChaseBanished;
        }

        private void OnDisable()
        {
            VelumEvents.ChaseBanished -= OnChaseBanished;
        }

        private void OnDestroy()
        {
            if (_chaser != null) _chaser.Lunged -= OnLunged;
            if (_source != null && _source.clip != null) _source.Stop();
        }

        private void ApplySettings()
        {
            if (_settings == null || _source == null) return;

            _source.clip = _settings.smokeBreathLoop;
            _source.minDistance = 0.5f;
            _source.maxDistance = Mathf.Max(0.5f, _settings.smokeBreathFar);
            _source.volume = 0f;
        }

        private void Update()
        {
            if (_settings == null || _source == null) return;

            if (_master != null)
            {
                if (_source.isPlaying) _source.Stop();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _targetFade = _chaser == null || _chaser.IsActive ? 1f : 0f;
            float fadeTime = _targetFade > _fade ? _settings.smokeFadeInTime : _settings.smokeFadeOutTime;
            _fade = Mathf.MoveTowards(_fade, _targetFade, dt / Mathf.Max(0.05f, fadeTime));

            if (_source.clip != null)
            {
                if (_fade > 0.001f && !_source.isPlaying) _source.Play();
                if (_fade <= 0.001f && _source.isPlaying) _source.Stop();
            }

            if (_source.isPlaying)
            {
                float distance = Vector3.Distance(transform.position, PlayerSense.FeetPos);
                float t = Mathf.InverseLerp(_settings.smokeBreathFar, _settings.smokeBreathNear, distance);
                float proximity = _settings.smokeBreathCurve != null ? _settings.smokeBreathCurve.Evaluate(t) : t;
                _source.volume = _fade * Mathf.Clamp01(proximity) * _settings.smokeBreathVolume
                    * AudioVolumes.Sfx * AudioVolumes.Master;
            }
        }

        private void OnChaseBanished(Vector3 position)
        {
            _targetFade = 0f;
            if (_settings != null && _settings.smokeBanish != null && _source != null)
                _source.PlayOneShot(_settings.smokeBanish, AudioVolumes.Sfx * AudioVolumes.Master);
        }

        private void OnLunged()
        {
            if (_settings != null && _settings.smokeLunge != null && _source != null)
                _source.PlayOneShot(_settings.smokeLunge, AudioVolumes.Sfx * AudioVolumes.Master);
        }
    }
}
