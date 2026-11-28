using UnityEngine;
using Velum.Core;
using Velum.Player;
using Velum.World.Sentinels;

namespace Velum.Audio
{
    [RequireComponent(typeof(PlayerController))]
    public class AbilityAudio : MonoBehaviour
    {
        [Tooltip("Oyun sesleri (Settings/Audio/OyunSesAyarlari.asset).")]
        [SerializeField] private GameSoundSettings _sounds;

        private PlayerController _controller;
        private SfxVoices _voices;
        private LoopVoice _palmHum;

        private bool _prevListen;
        private float _prevRadius;
        private int _pingIndex;
        private bool _revealedThisPulse;
        private bool _prevAiming;
        private int _prevSparks = -1;
        private bool _prevHearthReady;
        private bool _prevHearthPulse;
        private int _smokeHitFrame = -1;
        private int _lastThrow = -1;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _voices = new SfxVoices(transform, "YetenekSesi", 8);
            _palmHum = new LoopVoice(transform, "AvucUgultu", 0f);
        }

        private void OnEnable()
        {
            VelumEvents.OrbCast += OnOrbCast;
            VelumEvents.OrbImpact += OnOrbImpact;
            VelumEvents.ChaseBanished += OnSmokeHit;
            VelumEvents.SmokeMasterHit += OnMasterHit;
            SentinelBrain.OrbHit += OnSentinelHit;
        }

        private void OnDisable()
        {
            VelumEvents.OrbCast -= OnOrbCast;
            VelumEvents.OrbImpact -= OnOrbImpact;
            VelumEvents.ChaseBanished -= OnSmokeHit;
            VelumEvents.SmokeMasterHit -= OnMasterHit;
            SentinelBrain.OrbHit -= OnSentinelHit;
        }

        private void Update()
        {
            if (_sounds == null || _controller == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateScan();
            UpdateOrb(dt);
            UpdateHearthReady();
        }

        private void UpdateHearthReady()
        {
            bool hazir = FanusSarj.Hazir;
            if (hazir && !_prevHearthReady && !GamePause.IsPaused && !Velum.Cutscene.CutsceneState.IsPlaying)
                _voices.Play(_sounds.hearthReady, _sounds.hearthReadyVolume, _sounds.hearthReadyPitch);
            _prevHearthReady = hazir;

            bool darbe = FanusSarj.Darbe;
            if (darbe && !_prevHearthPulse && !GamePause.IsPaused)
            {
                _voices.Play(_sounds.hearthPulse, _sounds.hearthPulseVolume, _sounds.hearthPulsePitch);
                _voices.Play(_sounds.hearthPulse, _sounds.hearthPulseVolume * 0.8f, _sounds.hearthPulsePitch * 1.5f);
            }
            _prevHearthPulse = darbe;
        }

        private void UpdateScan()
        {
            bool listen = PlayerSense.ListenHeld;
            float r = ListenState.WaveRadius;
            float v = _sounds.scanVolume;

            if (listen)
            {
                bool newPulse = (_prevRadius <= 0.01f && r > 0.01f) || r < _prevRadius - 1f;
                if (newPulse)
                {
                    _revealedThisPulse = false;
                    if (_sounds.scanPings != null && _sounds.scanPings.Length > 0)
                    {
                        _voices.Play(_sounds.scanPings[_pingIndex % _sounds.scanPings.Length], v, Random.Range(0.97f, 1.03f));
                        _pingIndex++;
                    }
                }
                if (!_revealedThisPulse && r > _prevRadius && WaveTouchedSentinel(_prevRadius, r))
                {
                    _revealedThisPulse = true;
                    _voices.Play(_sounds.scanReveal, v * 1.2f, Random.Range(0.95f, 1.05f));
                }
            }
            else if (_prevListen)
            {
                _voices.Play(_sounds.scanEnd, v);
            }

            _prevListen = listen;
            _prevRadius = r;
        }

        private static bool WaveTouchedSentinel(float from, float to)
        {
            Vector3 origin = ListenState.Origin;
            int count = SentinelDirector.Count;
            for (int i = 0; i < count; i++)
            {
                SentinelBrain b = SentinelDirector.Brain(i);
                if (b == null || !b.Present || b.State == SentinelState.Banished) continue;
                float d = Vector3.Distance(b.OrbPosition, origin);
                if (d > from && d <= to) return true;
            }
            return false;
        }

        private void UpdateOrb(float dt)
        {
            OrbCaster orb = _controller.Orb;
            OrbCastState cast = _controller.OrbCastStateInstance;
            if (orb == null || cast == null) return;

            bool aiming = cast.IsAiming && orb.HasSpark;
            if (aiming && !_prevAiming) _voices.Play(_sounds.orbPalm, _sounds.orbVolume * 0.8f);
            _prevAiming = aiming;
            _palmHum.Tick(_sounds.orbPalmHum, aiming ? 1f : 0f, _sounds.orbVolume * 0.35f, AudioVolumes.Sfx * AudioVolumes.Master,
                0.3f, 0.25f, dt, _sounds.orbPalmHumPitch);

            int sparks = orb.Sparks;
            if (_prevSparks >= 0 && sparks > _prevSparks) _voices.Play(_sounds.orbRefill, _sounds.orbVolume * 0.8f);
            _prevSparks = sparks;
        }

        private void OnOrbCast(Vector3 palm)
        {
            if (_sounds == null) return;
            _voices.Play(SfxVoices.Pick(_sounds.orbThrow, ref _lastThrow), _sounds.orbVolume, Random.Range(0.95f, 1.05f));
        }

        private void OnSentinelHit(SentinelBrain brain, Vector3 dir)
        {
            if (brain != null) OnSmokeHit(brain.OrbPosition);
        }

        private void OnMasterHit(Vector3 position, int remaining) => OnSmokeHit(position);

        private void OnSmokeHit(Vector3 position)
        {
            if (_sounds == null || _smokeHitFrame == Time.frameCount) return;
            _smokeHitFrame = Time.frameCount;
            float v = _sounds.orbVolume;
            _voices.PlayAt(_sounds.orbHitSmoke, position, v, Random.Range(0.96f, 1.04f), _sounds.worldMinDistance * 2f, _sounds.worldMaxDistance * 1.5f);
            _voices.PlayAt(_sounds.smokeDissipate, position, v * 0.8f, Random.Range(0.95f, 1.05f), _sounds.worldMinDistance * 2f, _sounds.worldMaxDistance * 1.5f);
            MusicDirector.Accent(false);
        }

        private void OnOrbImpact(Vector3 position)
        {
            if (_sounds == null || _smokeHitFrame == Time.frameCount) return;
            _voices.PlayAt(_sounds.orbHitOther, position, _sounds.orbVolume * 0.8f, Random.Range(0.95f, 1.05f), _sounds.worldMinDistance, _sounds.worldMaxDistance);
        }
    }
}
