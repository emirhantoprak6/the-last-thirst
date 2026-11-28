using UnityEngine;
using Velum.Core;
using Velum.World.Sentinels;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class StealthPassReward : MonoBehaviour
    {
        private const float CheckInterval = 0.25f;

        private enum PassState
        {
            Far,
            Near,
            Passed,
            Burned
        }

        private struct Entry
        {
            public SentinelBrain Brain;
            public PassState State;
            public string Path;
        }

        private OrbCaster _orb;
        private Entry[] _entries = new Entry[0];
        private int _entryCount;
        private int _passes;
        private float _timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureOnPlayer()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null && player.GetComponent<StealthPassReward>() == null)
                player.gameObject.AddComponent<StealthPassReward>();
        }

        private void Awake()
        {
            _orb = GetComponent<OrbCaster>();

            _entries = new Entry[Mathf.Max(1, SentinelDirector.Count)];
        }

        private void OnEnable() => VelumEvents.PlayerRespawned += OnPlayerRespawned;
        private void OnDisable() => VelumEvents.PlayerRespawned -= OnPlayerRespawned;

        private void Update()
        {
            if (_orb == null) return;
            _timer += Time.deltaTime;
            if (_timer < CheckInterval) return;
            _timer = 0f;
            Tick();
        }

        private void Tick()
        {
            OrbTuning tuning = _orb.Tuning;
            if (tuning == null || !tuning.stealthPassEnabled) return;

            float nearSq = tuning.stealthPassNear * tuning.stealthPassNear;
            float farSq = tuning.stealthPassFar * tuning.stealthPassFar;
            int perSpark = Mathf.Max(1, tuning.stealthPassesPerSpark);
            Vector3 feet = PlayerSense.FeetPos;

            int count = SentinelDirector.Count;
            for (int i = 0; i < count; i++)
            {
                SentinelBrain brain = SentinelDirector.Brain(i);
                if (brain == null || !brain.Present) continue;
                int slot = EnsureEntry(brain);
                if (slot < 0) continue;

                PassState state = _entries[slot].State;
                if (state == PassState.Passed || state == PassState.Burned) continue;

                if (brain.IsDead)
                {
                    _entries[slot].State = PassState.Burned;
                    continue;
                }

                Vector3 d = brain.OrbPosition - feet;
                d.y = 0f;
                float sqr = d.sqrMagnitude;

                if (state == PassState.Far)
                {
                    if (sqr <= nearSq) _entries[slot].State = PassState.Near;
                    continue;
                }

                if (Alarmed(brain))
                {
                    _entries[slot].State = PassState.Burned;
                    continue;
                }

                if (sqr >= farSq)
                {
                    _entries[slot].State = PassState.Passed;
                    _passes++;
                    if (_passes >= perSpark)
                    {
                        _passes = 0;
                        _orb.GrantSpark();
                    }
                }
            }
        }

        private static bool Alarmed(SentinelBrain brain)
        {
            if (brain.State == SentinelState.Alert || brain.State == SentinelState.Chase || brain.State == SentinelState.Lunge)
                return true;
            return brain.State == SentinelState.Focus && brain.Perception != null && brain.Perception.Detected;
        }

        private int EnsureEntry(SentinelBrain brain)
        {
            for (int i = 0; i < _entryCount; i++)
                if (_entries[i].Brain == brain) return i;

            if (_entryCount >= _entries.Length) Grow();
            if (_entryCount >= _entries.Length) return -1;
            _entries[_entryCount] = new Entry
            {
                Brain = brain,
                State = PassState.Far,
                Path = HierarchyPath(brain.transform)
            };
            return _entryCount++;
        }

        private void Grow()
        {
            int size = Mathf.Max(4, _entries.Length * 2);
            var grown = new Entry[size];
            System.Array.Copy(_entries, grown, _entryCount);
            _entries = grown;
        }

        public string[] PassedPaths() => CollectPaths(PassState.Passed);

        public string[] BurnedPaths() => CollectPaths(PassState.Burned);

        private string[] CollectPaths(PassState wanted)
        {
            int n = 0;
            for (int i = 0; i < _entryCount; i++)
                if (_entries[i].State == wanted && !string.IsNullOrEmpty(_entries[i].Path)) n++;
            if (n == 0) return new string[0];

            var paths = new string[n];
            int w = 0;
            for (int i = 0; i < _entryCount; i++)
                if (_entries[i].State == wanted && !string.IsNullOrEmpty(_entries[i].Path)) paths[w++] = _entries[i].Path;
            return paths;
        }

        public void Restore(string[] passed, string[] burned)
        {
            bool hasPassed = passed != null && passed.Length > 0;
            bool hasBurned = burned != null && burned.Length > 0;
            if (!hasPassed && !hasBurned) return;

            Synchronize();
            for (int i = 0; i < _entryCount; i++)
            {
                string path = _entries[i].Path;
                if (string.IsNullOrEmpty(path)) continue;
                if (hasBurned && Contains(burned, path)) _entries[i].State = PassState.Burned;
                else if (hasPassed && Contains(passed, path)) _entries[i].State = PassState.Passed;
            }
        }

        private void Synchronize()
        {
            int count = SentinelDirector.Count;
            for (int i = 0; i < count; i++)
            {
                SentinelBrain brain = SentinelDirector.Brain(i);
                if (brain != null) EnsureEntry(brain);
            }
        }

        private static bool Contains(string[] paths, string path)
        {
            for (int i = 0; i < paths.Length; i++)
                if (paths[i] == path) return true;
            return false;
        }

        private static string HierarchyPath(Transform t)
        {
            string path = t.name;
            Transform parent = t.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            return path;
        }

        private void OnPlayerRespawned()
        {
            for (int i = 0; i < _entryCount; i++)
                if (_entries[i].State == PassState.Near) _entries[i].State = PassState.Far;
            _timer = 0f;
        }
    }
}
