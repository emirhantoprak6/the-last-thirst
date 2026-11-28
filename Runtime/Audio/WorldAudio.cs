using System.Collections.Generic;
using UnityEngine;
using Velum.Core;
using Velum.Interaction;
using Velum.World;

namespace Velum.Audio
{
    public class WorldAudio : MonoBehaviour
    {
        [Tooltip("Oyun sesleri (Settings/Audio/OyunSesAyarlari.asset).")]
        [SerializeField] private GameSoundSettings _sounds;

        [Tooltip("Duman nefesi ayarları (Settings/Tuning/VelumAudioSettings.asset): Efendi'nin yakınlık nefesi.")]
        [SerializeField] private VelumAudioSettings _audioSettings;

        private sealed class EfendiVoice
        {
            public LoopVoice Sleep;
            public LoopVoice Search;
            public LoopVoice Breath;
            public SmokeMaster.State Prev;
            public float PrevAwareness;
        }

        private static WorldAudio _current;

        private SfxVoices _voices;
        private LoopVoice _push;
        private readonly HashSet<MechanismInteractable> _hooked = new HashSet<MechanismInteractable>();
        private readonly Dictionary<PushableBlock, bool> _blockMoving = new Dictionary<PushableBlock, bool>();
        private readonly Dictionary<SmokeMaster, EfendiVoice> _efendi = new Dictionary<SmokeMaster, EfendiVoice>();
        private int _mechanismCount = -1;

        private void Awake()
        {
            _voices = new SfxVoices(transform, "DunyaSesi", 8);
            _push = new LoopVoice(transform, "TasItmeDongu", 1f);
        }

        private void OnEnable()
        {
            _current = this;
            ThrowableStone.Landed += OnStoneLanded;
            ThrowableStone.Thrown += OnStoneThrown;
            TriggeredMover.Landed += OnMoverLanded;
            CrumblePlatform.ShakeStarted += OnCrumbleShake;
            CrumblePlatform.Fell += OnCrumbleFell;
        }

        private void OnDisable()
        {
            if (_current == this) _current = null;
            ThrowableStone.Landed -= OnStoneLanded;
            ThrowableStone.Thrown -= OnStoneThrown;
            TriggeredMover.Landed -= OnMoverLanded;
            CrumblePlatform.ShakeStarted -= OnCrumbleShake;
            CrumblePlatform.Fell -= OnCrumbleFell;
        }

        private void Update()
        {
            if (_sounds == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            HookMechanisms();
            UpdateBlocks(dt);
            UpdateEfendi(dt);
        }

        private void HookMechanisms()
        {
            var all = MechanismInteractable.All;
            if (all.Count == _mechanismCount) return;
            _mechanismCount = all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                MechanismInteractable m = all[i];
                if (m == null || !_hooked.Add(m)) continue;
                m.OnActivated.AddListener(() => OnMechanism(m));
            }
        }

        private void OnMechanism(MechanismInteractable m)
        {
            if (m == null || _sounds == null) return;
            AudioClip clip = m.Type == MechanismInteractable.Kind.Lever ? _sounds.lever
                : m.Type == MechanismInteractable.Kind.Door ? _sounds.door : _sounds.button;
            Play3D(clip, m.transform.position, 1f, Random.Range(0.95f, 1.05f));
        }

        private void UpdateBlocks(float dt)
        {
            var all = PushableBlock.All;
            bool anyMoving = false;
            Vector3 pushPos = transform.position;
            for (int i = 0; i < all.Count; i++)
            {
                PushableBlock b = all[i];
                if (b == null) continue;
                bool moving = b.CurrentSpeed > 0.05f || b.IsMoving;
                _blockMoving.TryGetValue(b, out bool was);
                if (was && !moving) Play3D(_sounds.blockSettle, b.transform.position, 0.8f, Random.Range(0.92f, 1.02f));
                if (was != moving) _blockMoving[b] = moving;
                if (moving && !anyMoving)
                {
                    anyMoving = true;
                    pushPos = b.transform.position;
                }
            }
            _push.Source.transform.position = pushPos;
            _push.Tick(_sounds.blockPushLoop, anyMoving ? 1f : 0f, _sounds.blockPushVolume, AudioVolumes.Sfx * AudioVolumes.Master, 0.15f, 0.3f, dt);
        }

        private void UpdateEfendi(float dt)
        {
            var masters = SmokeMaster.ActiveMasterList;
            float sfx = AudioVolumes.Sfx * AudioVolumes.Master;
            for (int i = 0; i < masters.Count; i++)
            {
                SmokeMaster m = masters[i];
                if (m == null) continue;
                if (!_efendi.TryGetValue(m, out EfendiVoice v))
                {
                    v = new EfendiVoice
                    {
                        Sleep = CreateLoop3D("EfendiUyku"),
                        Search = CreateLoop3D("EfendiArama"),
                        Breath = CreateEfendiBreath(),
                        Prev = m.CurrentState,
                        PrevAwareness = m.Awareness
                    };
                    _efendi.Add(m, v);
                }

                Vector3 pos = m.transform.position;
                v.Sleep.Source.transform.position = pos;
                v.Search.Source.transform.position = pos;
                v.Breath.Source.transform.position = pos;

                SmokeMaster.State s = m.CurrentState;
                bool asleep = s == SmokeMaster.State.Dormant;
                bool hunting = s == SmokeMaster.State.Suspicious || s == SmokeMaster.State.Searching || s == SmokeMaster.State.Stagger;
                float ev = _sounds.efendiVolume;
                v.Sleep.Tick(_sounds.efendiSleep, asleep ? 1f : 0f, ev * 0.7f, sfx, 2f, 1f, dt, 0.85f);
                v.Search.Tick(_sounds.efendiSearch, hunting ? 1f : 0f, ev, sfx, 0.8f, 2.5f, dt);

                bool breathAlive = s != SmokeMaster.State.Dying && s != SmokeMaster.State.Caught;
                float proximity = 0f;
                if (breathAlive && _audioSettings != null)
                {
                    float distance = Vector3.Distance(pos, PlayerSense.FeetPos);
                    float t = Mathf.InverseLerp(_audioSettings.smokeBreathFar, _audioSettings.smokeBreathNear, distance);
                    proximity = _audioSettings.smokeBreathCurve != null ? _audioSettings.smokeBreathCurve.Evaluate(t) : t;
                    proximity = Mathf.Clamp01(proximity);
                }

                v.Breath.Tick(null, proximity,
                    _audioSettings != null ? _audioSettings.smokeBreathVolume : 0f, sfx, 1.5f, 1.5f, dt);

                if (v.Prev == SmokeMaster.State.Dormant && s == SmokeMaster.State.Suspicious)
                    Play3D(_sounds.efendiWake, pos, ev / Mathf.Max(0.01f, _sounds.worldVolume), 1f, _sounds.efendiMinDistance, _sounds.efendiMaxDistance);

                float aw = m.Awareness;
                if (s == SmokeMaster.State.Searching && v.PrevAwareness < _sounds.efendiSpottedAwareness && aw >= _sounds.efendiSpottedAwareness)
                    _voices.Play(_sounds.efendiSpotted, ev, 0.9f);

                v.Prev = s;
                v.PrevAwareness = aw;
            }
        }

        private LoopVoice CreateLoop3D(string name)
        {
            var loop = new LoopVoice(transform, name, 1f);
            loop.Source.minDistance = _sounds.efendiMinDistance;
            loop.Source.maxDistance = Mathf.Max(_sounds.efendiMinDistance + 0.1f, _sounds.efendiMaxDistance);
            return loop;
        }

        private LoopVoice CreateEfendiBreath()
        {
            var loop = CreateLoop3D("EfendiNefes");
            loop.Source.rolloffMode = AudioRolloffMode.Custom;
            loop.Source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f)));
            loop.Source.maxDistance = Mathf.Max(0.5f, _audioSettings != null ? _audioSettings.smokeBreathFar : 25f);
            return loop;
        }

        private void OnStoneLanded(Vector3 position, float speed)
        {
            if (_sounds == null) return;
            float hard = Mathf.InverseLerp(0.5f, 8f, speed);
            Play3D(_sounds.stoneImpact, position, Mathf.Lerp(0.35f, 1f, hard), Random.Range(0.9f, 1.12f));
        }

        public static void PlayMoverImpact(AudioClip clip, Vector3 position, float volume)
        {
            if (_current == null || _current._sounds == null) return;
            AudioClip kaynak = clip != null ? clip : _current._sounds.stoneImpact;
            if (kaynak == null) return;
            _current.Play3D(kaynak, position, Mathf.Clamp01(volume), Random.Range(0.88f, 0.96f));
        }

        private void OnStoneThrown(Vector3 position)
        {
            if (_sounds == null || _sounds.stoneThrow == null) return;
            Play3D(_sounds.stoneThrow, position, _sounds.stoneThrowVolume, Random.Range(0.85f, 0.95f));
        }

        private void OnMoverLanded(Vector3 position)
        {
            if (_sounds == null) return;
            Play3D(_sounds.orbHitSmoke, position, 1f, Random.Range(0.9f, 1.05f));
        }

        private void OnCrumbleShake(Vector3 position)
        {
            if (_sounds != null) Play3D(_sounds.crumbleShake, position, 0.6f, Random.Range(0.75f, 0.85f));
        }

        private void OnCrumbleFell(Vector3 position)
        {
            if (_sounds != null) Play3D(_sounds.crumbleFall, position, 1f, Random.Range(0.92f, 1.05f));
        }

        private void Play3D(AudioClip clip, Vector3 position, float volume, float pitch)
        {
            Play3D(clip, position, volume, pitch, _sounds.worldMinDistance, _sounds.worldMaxDistance);
        }

        private void Play3D(AudioClip clip, Vector3 position, float volume, float pitch, float minDistance, float maxDistance)
        {
            _voices.PlayAt(clip, position, volume * _sounds.worldVolume, pitch, minDistance, maxDistance);
        }
    }
}
