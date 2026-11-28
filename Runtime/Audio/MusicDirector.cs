using UnityEngine;
using Velum.Core;
using Velum.Cutscene;
using Velum.World;
using Velum.World.Sentinels;

namespace Velum.Audio
{
    public class MusicDirector : MonoBehaviour
    {
        private const float OpenCutoff = 22000f;
        private const float DeathFade = 1.5f;

        private enum Mood { Calm, Threat, Chase }

        private struct Voice
        {
            public AudioSource Src;
            public AudioLowPassFilter Lpf;
            public float Level;
            public float Target;
            public float Rate;
            public float Volume;
            public float Played;
            public bool IgnoreThreat;
            public bool Retiring;

            public bool Persistent;
        }

        private static float _silentSince;

        public static float SilentSeconds => _current != null && _current.AnyMusicAudible() ? 0f : Time.time - _silentSince;

        [Tooltip("Ses ayarları (Settings/Tuning/VelumAudioSettings.asset).")]
        [SerializeField] private VelumAudioSettings _settings;

        [Tooltip("Oyun sesleri (Settings/Audio/OyunSesAyarlari.asset). Çizgi roman vuruşları buradan okunur.")]
        [SerializeField] private GameSoundSettings _sounds;

        [Tooltip("Cutscene oynarken müzik bu orana (0–1) kısılır. 1 = kısılmaz (açılış müziği cutscene'in kendisinde başlar).")]
        [Range(0f, 1f)] [SerializeField] private float _cutsceneDuck = 1f;

        [Tooltip("Açıksa rüzgâr zemini oyun başında çalmaz; OpeningAmbience başlangıç kapısı açılınca StartAmbience() ile başlatır. Müziği etkilemez.")]
        [SerializeField] private bool _holdAmbienceUntilStart;

        [Tooltip("Bu kadar saniyedir çalan müzik, duman/gözcü yakınken ya da kovalamada sönmeye başlar ve bir daha dönmez (ölüp doğsan da).")]
        [Min(0f)] [SerializeField] private float _combatRetireAfter = 15f;

        [Tooltip("Savaşta sönmeye başlayan müziğin tamamen bitme süresi (s).")]
        [Min(0.1f)] [SerializeField] private float _combatRetireFade = 60f;

        private static MusicDirector _current;

        private readonly Voice[] _music = new Voice[2];
        private int _active;

        private AudioSource _accentSource;
        private AudioSource _oneShot;
        private float _nextAccent;
        private float _dip;

        private float _threatGain = 1f;
        private float _nextThreatCheck;
        private bool _smokeNearby;
        private bool _masterNearby;
        private bool _anyChasing;
        private Mood _mood;
        private bool _deathSilence;

        private AudioSource _tension;
        private float _tensionLevel;
        private float _proximity;
        private bool _tensionOn;
        private int _tensionPlays;
        private float _tensionWindow;

        private const int AmbCount = 3;
        private readonly AudioSource[] _amb = new AudioSource[AmbCount];
        private readonly float[] _ambLevel = new float[AmbCount];
        private int _ambActive;
        private float _ambienceGain = 1f;
        private float _ambienceFadeRate = 1f;
        private bool _initialized;

        private const float DefaultMinHeardSeconds = 3f;
        private AudioClip _cueClip;
        private float _cueVolume;
        private float _cueFadeIn;
        private float _cueFadeOut;
        private bool _cueLoop;
        private bool _cueIgnoreThreat;
        private bool _cuePersistent;
        private bool _cueTracking;
        private float _cueHeard;
        private float _cueMinHeard = DefaultMinHeardSeconds;

        private AudioClip _queuedClip;
        private float _queuedVolume;
        private float _queuedFadeIn = 0.5f;
        private float _queuedCrossfade;

        public static void Cue(AudioClip clip, float volume, float fadeIn, float fadeOut, bool loop)
            => Cue(clip, volume, fadeIn, fadeOut, loop, false);

        public static void Cue(AudioClip clip, float volume, float fadeIn, float fadeOut, bool loop, bool ignoreThreat)
        {
            if (_current == null) return;
            _current.PlayCue(clip, volume, fadeIn, fadeOut, loop);
            if (clip != null)
            {
                _current._music[_current._active].IgnoreThreat = ignoreThreat;
                _current._cueIgnoreThreat = ignoreThreat;
            }
        }

        public static void CuePersistent(AudioClip clip, float volume, float fadeIn, float fadeOut, bool loop)
        {
            if (_current == null) return;
            _current.PlayCue(clip, volume, fadeIn, fadeOut, loop);
            if (clip == null) return;
            ref Voice v = ref _current._music[_current._active];
            v.IgnoreThreat = true;
            v.Persistent = true;
            v.Src.loop = loop;
            _current._cueIgnoreThreat = true;
            _current._cuePersistent = true;
        }

        public static void QueueAfter(AudioClip clip, float volume, float crossfade = 0f)
        {
            if (_current == null) return;
            _current._queuedClip = clip;
            _current._queuedVolume = volume;
            _current._queuedCrossfade = Mathf.Max(0f, crossfade);
        }

        private bool PersistentPlaying()
        {
            for (int i = 0; i < 2; i++)
                if (_music[i].Persistent && _music[i].Target > 0f && _music[i].Src.clip != null) return true;
            return false;
        }

        private bool AnyMusicAudible()
        {
            for (int i = 0; i < 2; i++)
                if (_music[i].Src != null && _music[i].Src.clip != null && _music[i].Level > 0.001f) return true;
            return false;
        }

        public static void Accent(bool danger)
        {
            if (_current != null) _current.PlayAccent(danger);
        }

        private void Awake()
        {
            AudioVolumes.Load();
            if (_settings != null) AudioListener.volume = _settings.listenerVolume;

            for (int i = 0; i < 2; i++)
            {
                _music[i].Src = CreateSource(i == 0 ? "MuzikA" : "MuzikB", true, 0);
                _music[i].Lpf = _music[i].Src.gameObject.AddComponent<AudioLowPassFilter>();
                _music[i].Lpf.cutoffFrequency = OpenCutoff;
            }
            for (int i = 0; i < AmbCount; i++) _amb[i] = CreateSource("Ortam_" + (char)('A' + i), true, 128);
            _ambLevel[0] = 1f;
            _accentSource = CreateSource("CizgiRomanVurus", false, 0);
            _oneShot = CreateSource("MuzikVurus", false, 0);
            _tension = CreateSource("MuzikGerilim", true, 0);

            if (_settings != null)
            {
                _tension.clip = _settings.musicTension;
                _amb[0].clip = _settings.ambienceWind;
                _ambienceGain = 0f;
                _ambienceFadeRate = 1f / Mathf.Max(0.05f, _settings.ambienceFadeIn);
                if (_amb[0].clip != null && !_holdAmbienceUntilStart) _amb[0].Play();
            }
        }

        private AudioSource CreateSource(string sourceName, bool loop, int priority)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = priority;
            s.volume = 0f;
            return s;
        }

        private void OnEnable()
        {
            _current = this;
            VelumEvents.CheckpointIdReached += OnCheckpointIdReached;
            VelumEvents.PlayerRespawned += OnPlayerRespawned;
            VelumEvents.KillVolumeEntered += OnPlayerKilled;
            VelumEvents.ChaseEnded += OnChaseEnded;
            VelumEvents.ChaseStarted += OnChaseStarted;
        }

        private void OnDisable()
        {
            if (_current == this) _current = null;
            VelumEvents.CheckpointIdReached -= OnCheckpointIdReached;
            VelumEvents.PlayerRespawned -= OnPlayerRespawned;
            VelumEvents.KillVolumeEntered -= OnPlayerKilled;
            VelumEvents.ChaseEnded -= OnChaseEnded;
            VelumEvents.ChaseStarted -= OnChaseStarted;
        }

        public void StartAmbience(float fadeIn)
        {
            if (!_holdAmbienceUntilStart) return;
            _holdAmbienceUntilStart = false;
            _ambienceFadeRate = 1f / Mathf.Max(0.05f, fadeIn);
            AudioSource a = _amb[_ambActive];
            if (a != null && a.clip != null && !a.isPlaying) a.Play();
        }

        private void PlayCue(AudioClip clip, float volume, float fadeIn, float fadeOut, bool loop)
        {
            ref Voice cur = ref _music[_active];
            if (clip != null && cur.Src.clip == clip && cur.Target > 0f)
            {
                cur.Volume = volume;
                return;
            }
            _queuedClip = null;

            cur.Target = 0f;
            cur.Rate = 1f / Mathf.Max(0.05f, fadeOut);
            if (clip == null)
            {
                _cueTracking = false;
                _cueClip = null;
                return;
            }

            _cueClip = clip;
            _cueVolume = volume;
            _cueFadeIn = fadeIn;
            _cueFadeOut = fadeOut;
            _cueLoop = loop;
            _cueIgnoreThreat = false;
            _cuePersistent = false;
            _cueHeard = 0f;
            _cueMinHeard = ResolveMinHeardSeconds();
            _cueTracking = _cueMinHeard > 0f;

            _active = 1 - _active;
            ref Voice next = ref _music[_active];
            next.Src.Stop();
            next.Src.clip = clip;
            next.Src.loop = loop;
            next.Src.time = 0f;
            next.Src.volume = 0f;
            next.Level = 0f;
            next.Target = 1f;
            next.Rate = 1f / Mathf.Max(0.05f, fadeIn);
            next.Volume = volume;
            next.Played = 0f;
            next.IgnoreThreat = false;
            next.Retiring = false;
            next.Persistent = false;
            next.Src.Play();
        }

        private void PlayAccent(bool danger)
        {
            if (_sounds == null || _deathSilence) return;
            float now = Time.unscaledTime;
            if (now < _nextAccent) return;
            if (!danger && Random.value > _sounds.accentMixChance) return;
            AudioClip clip = danger ? _sounds.accentDanger : _sounds.accentHit;
            if (clip == null) return;
            _nextAccent = now + _sounds.accentCooldown;
            _accentSource.pitch = Random.Range(0.97f, 1.03f);
            _accentSource.PlayOneShot(clip, _sounds.accentVolume * AudioVolumes.Sfx * AudioVolumes.Master);
            _dip = _sounds.accentMusicDip;
        }

        private void OnCheckpointIdReached(int id)
        {
            var cp = Checkpoint.FindById(id);
            if (cp == null) return;
            var cm = cp.GetComponentInChildren<CheckpointMusic>(true);
            if (cm != null) SetAmbience(cm.Ambience);
        }

        private static float ResolveMinHeardSeconds()
        {
            if (!PlayerLocator.Exists) return DefaultMinHeardSeconds;
            Checkpoint cp = Checkpoint.FindNearest(PlayerLocator.Position);
            CheckpointMusic cm = cp != null ? cp.GetComponentInChildren<CheckpointMusic>(true) : null;
            return cm != null ? cm.MinHeardSeconds : DefaultMinHeardSeconds;
        }

        private void OnChaseStarted(Vector3 position)
        {
            if (_settings != null && _settings.chaseStartHit != null)
                _oneShot.PlayOneShot(_settings.chaseStartHit, _settings.chaseStartHitVolume * AudioVolumes.Sfx * AudioVolumes.Master);
            PlayAccent(true);
        }

        private void OnPlayerRespawned()
        {
            _deathSilence = false;

            if (_cueTracking && _cueClip != null && _cueHeard < _cueMinHeard) ReplayCue();
        }

        private void ReplayCue()
        {
            if (_cueClip == null) return;
            for (int i = 0; i < 2; i++)
            {
                _music[i].Src.Stop();
                _music[i].Src.clip = null;
                _music[i].Level = 0f;
                _music[i].Target = 0f;
                _music[i].Retiring = false;
                _music[i].Persistent = false;
            }
            _active = 0;

            AudioClip clip = _cueClip;
            float volume = _cueVolume;
            float fadeIn = _cueFadeIn;
            float fadeOut = _cueFadeOut;
            float minHeard = _cueMinHeard;
            bool loop = _cueLoop;
            bool ignoreThreat = _cueIgnoreThreat;
            bool persistent = _cuePersistent;

            PlayCue(clip, volume, fadeIn, fadeOut, loop);
            ref Voice v = ref _music[_active];
            v.IgnoreThreat = ignoreThreat;
            v.Persistent = persistent;
            v.Src.loop = loop;

            _cueMinHeard = minHeard;
            _cueIgnoreThreat = ignoreThreat;
            _cuePersistent = persistent;
            _cueHeard = 0f;
            _cueTracking = minHeard > 0f;
        }

        private void OnPlayerKilled()
        {
            _deathSilence = true;

            for (int i = 0; i < 2; i++)
                if (_music[i].Retiring) { _music[i].Target = 0f; _music[i].Level = 0f; }
        }

        private void OnChaseEnded(bool caught)
        {
            if (caught) _deathSilence = true;
        }

        private void SetAmbience(AudioClip clip)
        {
            if (clip == null || clip == _amb[_ambActive].clip) return;

            for (int i = 0; i < AmbCount; i++)
            {
                if (i == _ambActive || _amb[i].clip != clip) continue;
                _ambActive = i;
                return;
            }

            int pick = -1;
            float best = float.MaxValue;
            for (int i = 0; i < AmbCount; i++)
            {
                if (i == _ambActive || _ambLevel[i] >= best) continue;
                best = _ambLevel[i];
                pick = i;
            }
            AudioSource next = _amb[pick];
            next.Stop();
            next.clip = clip;
            next.volume = 0f;
            _ambLevel[pick] = 0f;
            if (clip.loadState == AudioDataLoadState.Loaded) next.time = Random.Range(0f, clip.length * 0.8f);
            if (!_holdAmbienceUntilStart) next.Play();
            _ambActive = pick;
        }

        private void Update()
        {
            if (_settings == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!_initialized)
            {
                _initialized = true;
                if (PlayerLocator.Exists)
                {
                    var cp = Checkpoint.FindNearest(PlayerLocator.Position);
                    var cm = cp != null ? cp.GetComponentInChildren<CheckpointMusic>(true) : null;
                    if (cm != null) SetAmbience(cm.Ambience);
                }
            }

            UpdateThreat(dt);
            if (_sounds != null) _dip = Mathf.MoveTowards(_dip, 0f, dt / Mathf.Max(0.05f, _sounds.accentDipRecover));

            float duck = VideoCutscenePlayer.AnyPlaying || CutscenePlayer.AnyPlaying ? _cutsceneDuck : 1f;
            float mix = duck * (1f - _dip) * AudioVolumes.Music * AudioVolumes.Master;
            UpdateMusic(dt, mix);
            UpdateTension(dt, mix);
            UpdateAmbience(dt);
        }

        private void UpdateThreat(float dt)
        {
            if (Time.time >= _nextThreatCheck)
            {
                _nextThreatCheck = Time.time + 0.25f;
                ScanThreats();
            }

            bool chase = ChaseState.Active || _anyChasing;
            _mood = chase ? Mood.Chase : (_smokeNearby || _masterNearby ? Mood.Threat : Mood.Calm);

            float target;
            float time;
            if (_deathSilence) { target = 0f; time = DeathFade; }
            else if (_mood == Mood.Chase) { target = _settings.musicChaseLevel; time = _settings.musicChaseFadeTime; }
            else if (_mood == Mood.Threat) { target = _settings.musicThreatLevel; time = _settings.musicThreatFadeTime; }
            else { target = 1f; time = _settings.musicRecoverTime; }
            _threatGain = Mathf.MoveTowards(_threatGain, target, dt / Mathf.Max(0.1f, time));
        }

        private void UpdateTension(float dt, float mix)
        {
            if (_tension.clip == null) return;
            bool chase = _mood == Mood.Chase;

            bool sighting = !_deathSilence && !PersistentPlaying() && (chase || _proximity > 0.01f);

            if (_deathSilence)
            {
                _tensionOn = false;
            }
            else
            {
                _tensionWindow = sighting ? 0f : _tensionWindow + dt;
                if (_tensionPlays > 0 && _tensionWindow >= _settings.musicTensionWindow) _tensionPlays = 0;
                if (!sighting) _tensionOn = false;
                else if (!_tensionOn && _tensionPlays < _settings.musicTensionMaxPlays)
                {
                    _tensionPlays++;
                    _tensionOn = true;
                }
            }

            float target = _tensionOn ? (chase ? 1f : _proximity) : 0f;
            float time = target > _tensionLevel ? _settings.musicTensionRise : _settings.musicTensionFall;
            _tensionLevel = Mathf.MoveTowards(_tensionLevel, target, dt / Mathf.Max(0.1f, time));

            if (_tensionLevel > 0.001f && !_tension.isPlaying) _tension.Play();
            else if (_tensionLevel <= 0.001f && _tension.isPlaying) _tension.Stop();
            _tension.volume = _settings.musicTensionLevel * Smooth(_tensionLevel) * mix;
        }

        private void ScanThreats()
        {
            _smokeNearby = false;
            _masterNearby = false;
            _anyChasing = false;
            _proximity = 0f;
            if (!PlayerLocator.Exists) return;

            Vector3 p = PlayerLocator.Position;
            float r2 = _settings.musicQuietRadius * _settings.musicQuietRadius;
            int count = SentinelDirector.Count;
            for (int i = 0; i < count; i++)
            {
                SentinelBrain b = SentinelDirector.Brain(i);
                if (b == null || !b.Present || b.State == SentinelState.Banished) continue;
                if (b.State == SentinelState.Chase) _anyChasing = true;
                float d2 = (b.transform.position - p).sqrMagnitude;
                if (d2 < r2)
                {
                    _smokeNearby = true;

                    if (b.Revealed > 0.01f)
                        _proximity = Mathf.Max(_proximity, Closeness(Mathf.Sqrt(d2), _settings.musicQuietRadius));
                }
            }

            float mr2 = _settings.musicMasterRadius * _settings.musicMasterRadius;
            var masters = SmokeMaster.ActiveMasterList;
            for (int i = 0; i < masters.Count; i++)
            {
                SmokeMaster m = masters[i];
                if (m == null) continue;
                SmokeMaster.State s = m.CurrentState;
                if (s == SmokeMaster.State.Dying || s == SmokeMaster.State.Caught) continue;
                float d2 = (m.transform.position - p).sqrMagnitude;
                if (d2 < mr2)
                {
                    _masterNearby = true;
                    _proximity = Mathf.Max(_proximity, Closeness(Mathf.Sqrt(d2), _settings.musicMasterRadius));
                }
            }
        }

        private static float Closeness(float distance, float radius)
            => Mathf.Clamp01((radius - distance) / Mathf.Max(0.1f, radius * 0.65f));

        private void UpdateMusic(float dt, float mix)
        {
            if (_cueTracking && _cueClip != null)
            {
                ref Voice cue = ref _music[_active];

                if (!_deathSilence && cue.Src.clip == _cueClip && cue.Src.isPlaying && cue.Level > 0.05f)
                    _cueHeard += dt;
                if (_cueHeard >= _cueMinHeard) _cueTracking = false;
            }

            float gain = Smooth(_threatGain);

            float cutoff = ExpLerp(_settings.musicThreatCutoff, _settings.musicDistanceCutoff, _threatGain);

            float fixedGain = _deathSilence ? gain : (_mood == Mood.Chase ? 0.6f : 1f);

            bool audible = false;
            bool startQueued = false;
            for (int i = 0; i < 2; i++)
            {
                ref Voice v = ref _music[i];
                if (v.Src.clip == null) continue;

                if (!v.Retiring && !v.Persistent && v.Target > 0f && _mood != Mood.Calm && v.Played >= _combatRetireAfter)
                {
                    v.Retiring = true;
                    v.Target = 0f;
                    v.Rate = 1f / _combatRetireFade;
                }

                v.Level = Mathf.MoveTowards(v.Level, v.Target, v.Rate * dt);

                if (v.Src.isPlaying && !AudioListener.pause) v.Played += Time.unscaledDeltaTime * Mathf.Max(0.01f, Mathf.Abs(v.Src.pitch));

                bool ended = !v.Src.loop && !v.Src.isPlaying && v.Played >= v.Src.clip.length - 0.5f && v.Level > 0f && v.Target > 0f;

                bool yakinBitis = !ended && i == _active && _queuedClip != null && _queuedCrossfade > 0f && !v.Src.loop
                                  && v.Target > 0f && v.Src.clip.length - v.Played <= _queuedCrossfade;
                if (yakinBitis) startQueued = true;
                if ((v.Level <= 0f && v.Target <= 0f) || ended)
                {
                    if (ended && i == _active && _queuedClip != null) startQueued = true;
                    v.Src.Stop();
                    v.Src.clip = null;
                    v.Level = 0f;
                    v.Target = 0f;
                    continue;
                }
                if (!v.Src.isPlaying && v.Target > 0f && !AudioListener.pause && v.Src.clip.loadState == AudioDataLoadState.Loaded)
                {
                    v.Src.UnPause();
                    if (!v.Src.isPlaying)
                    {
                        v.Src.time = v.Src.clip.length > 0f ? v.Played % v.Src.clip.length : 0f;
                        v.Src.Play();
                    }
                }

                v.Src.volume = v.Volume * Smooth(v.Level) * (v.Persistent ? (_deathSilence ? gain : 1f) : v.IgnoreThreat ? fixedGain : gain) * mix;
                v.Lpf.cutoffFrequency = v.IgnoreThreat ? OpenCutoff : cutoff;
                if (v.Level > 0.001f) audible = true;
            }
            if (audible) _silentSince = Time.time;

            if (startQueued)
            {
                AudioClip next = _queuedClip;
                float gecis = _queuedCrossfade;
                _queuedClip = null;
                _queuedCrossfade = 0f;
                CuePersistent(next, _queuedVolume, gecis > 0f ? gecis : _queuedFadeIn, gecis > 0f ? gecis : 1f, true);
            }
        }

        private void UpdateAmbience(float dt)
        {
            if (!_holdAmbienceUntilStart) _ambienceGain = Mathf.MoveTowards(_ambienceGain, 1f, _ambienceFadeRate * dt);
            float rate = dt / Mathf.Max(0.1f, _settings.ambienceCrossfade);
            float level = _settings.ambienceVolume * _ambienceGain * AudioVolumes.Ambience * AudioVolumes.Master;
            for (int i = 0; i < AmbCount; i++)
            {
                AudioSource s = _amb[i];
                if (s.clip == null) continue;
                _ambLevel[i] = Mathf.MoveTowards(_ambLevel[i], i == _ambActive ? 1f : 0f, rate);
                s.volume = level * Smooth(_ambLevel[i]) * LoopEdge(s);
                if (i != _ambActive && _ambLevel[i] <= 0f)
                {
                    s.Stop();
                    s.clip = null;
                }
            }
        }

        private float LoopEdge(AudioSource s)
        {
            float edge = _settings.ambienceLoopFade;
            AudioClip clip = s.clip;
            if (edge <= 0f || clip == null || !s.isPlaying) return 1f;
            float len = clip.length;
            float e = Mathf.Min(edge, len * 0.25f);
            if (e <= 0f) return 1f;
            float t = s.time;
            return Smooth(Mathf.Clamp01(Mathf.Min(t, len - t) / e));
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static float ExpLerp(float a, float b, float t) => a * Mathf.Pow(b / a, Mathf.Clamp01(t));
    }
}
