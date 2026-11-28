using UnityEngine;
using Velum.Core;
using Velum.Player;
using Velum.World;

namespace Velum.Audio
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerMoveAudio : MonoBehaviour
    {
        [Tooltip("Oyun sesleri (Settings/Audio/OyunSesAyarlari.asset).")]
        [SerializeField] private GameSoundSettings _sounds;

        [Tooltip("Zıplama sayılması için kalkıştaki en az dikey hız (m/s). Kenardan düşmek zıplama değildir.")]
        [Min(0f)] [SerializeField] private float _jumpMinUpSpeed = 0.5f;
        [Tooltip("Süzülme rüzgârının tam yükseldiği ileri hız (m/s).")]
        [Min(0.1f)] [SerializeField] private float _glideFullSpeed = 14f;
        [Tooltip("Dar geçit sürtünmesinin tam sese çıktığı yan hız (m/s).")]
        [Min(0.1f)] [SerializeField] private float _narrowFullSpeed = 1.2f;
        [Tooltip("Aynı checkpoint chime'ının tekrar çalması için oyuncunun bu kadar uzaklaşmış olması gerekir (m).")]
        [Min(0f)] [SerializeField] private float _checkpointRepeatDistance = 8f;

        private PlayerController _controller;
        private PlayerRespawner _respawner;
        private SfxVoices _voices;
        private LoopVoice _glideHigh;
        private LoopVoice _glideBass;
        private LoopVoice _flutter;
        private LoopVoice _narrow;
        private LoopVoice _hearth;

        private AudioSource _deathA;
        private AudioSource _deathB;
        private float _deathBaseA;
        private float _deathBaseB;
        private float _deathFade;
        private float _deathTimer;

        private PlayerState _prevState;
        private bool _prevBusy;
        private int _lastJump = -1, _lastCloak = -1, _lastGrab = -1, _lastClimb = -1;
        private Vector3 _lastCheckpoint = new Vector3(0f, -99999f, 0f);
        private float _quietUntil;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _respawner = GetComponent<PlayerRespawner>();
            _voices = new SfxVoices(transform, "HareketSesi", 6);
            _glideHigh = new LoopVoice(transform, "SuzulmeRuzgarYuksek", 0f);
            _glideBass = new LoopVoice(transform, "SuzulmeRuzgarBas", 0f);
            _flutter = new LoopVoice(transform, "PelerinTitreme", 0f);
            _narrow = new LoopVoice(transform, "DarGecit", 0f);
            _hearth = new LoopVoice(transform, "FanusUgultu", 0f);
            _deathA = CreateDeathVoice("OlumSesiA");
            _deathB = CreateDeathVoice("OlumSesiB");

            _quietUntil = 2f;
        }

        private AudioSource CreateDeathVoice(string voiceName)
        {
            var go = new GameObject(voiceName);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        private void OnEnable()
        {
            VelumEvents.CheckpointReached += OnCheckpoint;
            VelumEvents.PlayerRespawned += OnRespawned;
            WellEntrance.Descended += OnWell;
        }

        private void OnDisable()
        {
            VelumEvents.CheckpointReached -= OnCheckpoint;
            VelumEvents.PlayerRespawned -= OnRespawned;
            WellEntrance.Descended -= OnWell;
        }

        private void Update()
        {
            if (_sounds == null || _controller == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            PlayerState state = _controller.CurrentState;
            if (state != _prevState)
            {
                OnStateChanged(_prevState, state);
                _prevState = state;
            }

            if (_respawner != null)
            {
                bool busy = _respawner.IsBusy;
                if (busy && !_prevBusy) PlayDeath();
                _prevBusy = busy;
            }

            TickDeath(dt);
            UpdateLoops(state, dt);
        }

        private void OnStateChanged(PlayerState from, PlayerState to)
        {
            PlayerController c = _controller;
            float v = _sounds.moveVolume;
            if (to == c.AirborneStateInstance)
            {
                bool fromGround = from == c.GroundedStateInstance || from == c.CrouchStateInstance || from == c.NarrowPassageStateInstance || from == c.LedgeHangStateInstance;
                if (fromGround && c.Motor.VerticalVelocity > _jumpMinUpSpeed)
                    _voices.Play(SfxVoices.Pick(_sounds.jump, ref _lastJump), v, Random.Range(0.94f, 1.06f));
            }
            else if (to == c.GlideStateInstance)
            {
                _voices.Play(SfxVoices.Pick(_sounds.cloakOpen, ref _lastCloak), v * 1.2f, Random.Range(0.95f, 1.05f));
            }
            else if (to == c.LedgeHangStateInstance)
            {
                _voices.Play(SfxVoices.Pick(_sounds.ledgeGrab, ref _lastGrab), v, Random.Range(0.95f, 1.05f));
            }
            else if (to == c.ClimbUpStateInstance)
            {
                _voices.Play(SfxVoices.Pick(_sounds.climbUp, ref _lastClimb), v, Random.Range(0.95f, 1.05f));
            }
            else if (to == c.CrouchStateInstance)
            {
                _voices.Play(_sounds.crouch, v * 0.7f, Random.Range(0.95f, 1.05f));
            }
            else if (from == c.CrouchStateInstance && to == c.GroundedStateInstance)
            {
                _voices.Play(_sounds.stand, v * 0.7f, Random.Range(0.95f, 1.05f));
            }
        }

        private void PlayDeath()
        {
            _deathFade = Mathf.Max(0.01f, _sounds.deathFadeOut);
            _deathTimer = _deathFade;
            float mix = AudioVolumes.Sfx * AudioVolumes.Master;
            _deathBaseA = _sounds.deathStingVolumeA * _sounds.eventVolume * mix;
            _deathBaseB = _sounds.deathStingVolumeB * _sounds.eventVolume * mix;
            FireDeath(_deathA, _sounds.deathStingA, _deathBaseA);
            FireDeath(_deathB, _sounds.deathStingB, _deathBaseB);
        }

        private static void FireDeath(AudioSource source, AudioClip clip, float volume)
        {
            if (source == null) return;
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            if (clip != null) source.Play();
        }

        private void TickDeath(float dt)
        {
            if (_deathTimer <= 0f) return;
            _deathTimer = Mathf.Max(0f, _deathTimer - dt);
            float k = _deathTimer / _deathFade;
            if (_deathA != null) _deathA.volume = _deathBaseA * k;
            if (_deathB != null) _deathB.volume = _deathBaseB * k;
            if (_deathTimer <= 0f)
            {
                if (_deathA != null) _deathA.Stop();
                if (_deathB != null) _deathB.Stop();
            }
        }

        private void UpdateLoops(PlayerState state, float dt)
        {
            PlayerController c = _controller;
            float sfx = AudioVolumes.Sfx * AudioVolumes.Master;

            bool gliding = state == c.GlideStateInstance;
            float speed01 = gliding ? Mathf.Clamp01(c.CurrentHorizontalSpeed / _glideFullSpeed) : 0f;
            float glide = gliding ? 1f : 0f;
            float gv = _sounds.glideVolume;
            _glideHigh.Tick(_sounds.glideHigh, glide * Mathf.Lerp(0.45f, 1f, speed01), gv, sfx, 0.35f, 0.7f, dt, Mathf.Lerp(0.92f, 1.15f, speed01));
            _glideBass.Tick(_sounds.glideBass, glide, gv * 0.8f, sfx, 0.5f, 0.9f, dt);
            float wind = c.Cloak != null ? Mathf.Max(c.Cloak.Wind, c.Cloak.Open * 0.5f) : glide;
            _flutter.Tick(_sounds.cloakFlutter, gliding ? Mathf.Clamp01(wind) : 0f, gv * 0.7f, sfx, 0.25f, 0.5f, dt);

            bool narrow = state == c.NarrowPassageStateInstance;
            float side = narrow ? Mathf.Clamp01(c.CurrentHorizontalSpeed / _narrowFullSpeed) : 0f;
            _narrow.Tick(_sounds.narrowLoop, side, _sounds.narrowVolume, sfx, 0.15f, 0.25f, dt);

            _hearth.Tick(_sounds.hearthHum, PlayerSense.HearthOn ? 1f : 0f, _sounds.hearthHumVolume, sfx, 0.6f, 0.8f, dt);
        }

        private void OnCheckpoint(Vector3 position, Quaternion rotation)
        {
            if (_sounds == null) return;
            bool repeat = (position - _lastCheckpoint).sqrMagnitude < _checkpointRepeatDistance * _checkpointRepeatDistance;
            _lastCheckpoint = position;
            if (repeat || Time.timeSinceLevelLoad < _quietUntil) return;
            if (_respawner != null && _respawner.IsBusy) return;
            _voices.Play(_sounds.checkpoint, _sounds.eventVolume * 0.8f);
        }

        private void OnRespawned()
        {
            if (_sounds != null) _voices.Play(_sounds.respawn, _sounds.eventVolume * 0.8f);
        }

        private void OnWell()
        {
            if (_sounds != null) _voices.Play(_sounds.wellDescent, _sounds.eventVolume);
        }
    }
}
