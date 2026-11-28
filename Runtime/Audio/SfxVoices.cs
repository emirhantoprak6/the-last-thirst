using UnityEngine;

namespace Velum.Audio
{
    public sealed class SfxVoices
    {
        private readonly AudioSource[] _pool;
        private int _cursor;

        public SfxVoices(Transform parent, string name, int count)
        {
            _pool = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(name + "_" + i);
                go.transform.SetParent(parent, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Linear;
                _pool[i] = s;
            }
        }

        public void IgnorePause()
        {
            for (int i = 0; i < _pool.Length; i++) _pool[i].ignoreListenerPause = true;
        }

        public void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            AudioSource s = Next(clip);
            if (s == null) return;
            s.spatialBlend = 0f;
            Fire(s, clip, volume, pitch);
        }

        public void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch, float minDistance, float maxDistance)
        {
            AudioSource s = Next(clip);
            if (s == null) return;
            s.transform.position = position;
            s.spatialBlend = 1f;
            s.minDistance = minDistance;
            s.maxDistance = Mathf.Max(minDistance + 0.1f, maxDistance);
            Fire(s, clip, volume, pitch);
        }

        public static AudioClip Pick(AudioClip[] clips, ref int last)
        {
            if (clips == null || clips.Length == 0) return null;
            int i = Random.Range(0, clips.Length);
            if (clips.Length > 1 && i == last) i = (i + 1) % clips.Length;
            last = i;
            return clips[i];
        }

        private AudioSource Next(AudioClip clip)
        {
            if (clip == null || _pool.Length == 0) return null;
            AudioSource s = _pool[_cursor];
            _cursor = (_cursor + 1) % _pool.Length;
            return s;
        }

        private static void Fire(AudioSource s, AudioClip clip, float volume, float pitch)
        {
            s.Stop();
            s.clip = clip;
            s.pitch = pitch;
            s.volume = volume * AudioVolumes.Sfx * AudioVolumes.Master;
            s.Play();
        }
    }

    public sealed class LoopVoice
    {
        private readonly AudioSource _source;
        private float _level;

        public AudioSource Source => _source;
        public float Level => _level;

        public LoopVoice(Transform parent, string name, float spatialBlend)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = spatialBlend;
            _source.dopplerLevel = 0f;
            _source.rolloffMode = AudioRolloffMode.Linear;
        }

        public void Tick(AudioClip clip, float target, float volume, float mix, float fadeIn, float fadeOut, float dt, float pitch = 1f)
        {
            if (_source.clip != clip)
            {
                _source.Stop();
                _source.clip = clip;
                _level = 0f;
            }
            if (clip == null) return;
            float rate = target > _level ? 1f / Mathf.Max(0.01f, fadeIn) : 1f / Mathf.Max(0.01f, fadeOut);
            _level = Mathf.MoveTowards(_level, Mathf.Clamp01(target), rate * dt);
            _source.volume = _level * volume * mix;
            _source.pitch = pitch;
            if (_level > 0.001f)
            {
                if (!_source.isPlaying)
                {
                    if (clip.loadState == AudioDataLoadState.Loaded)
                        _source.time = Random.Range(0f, clip.length * 0.9f);
                    _source.Play();
                }
            }
            else if (_source.isPlaying)
            {
                _source.Stop();
            }
        }
    }
}
