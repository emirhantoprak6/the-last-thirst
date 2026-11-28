using System.Collections.Generic;

namespace Velum.Core
{
    public static class WorldState
    {
        private static readonly HashSet<int> _flags = new HashSet<int>();
        private static readonly Dictionary<int, WorldFlag.FlagKind> _kinds = new Dictionary<int, WorldFlag.FlagKind>();
        private static readonly int[] _kindCounts = new int[KindCount];

        private const int KindCount = 6;

        public static bool IsDirty { get; private set; }

        public static int FlagCount => _flags.Count;

        public static bool IsSet(WorldFlag flag) => flag != null && flag.Id != 0 && _flags.Contains(flag.Id);

        public static bool IsSet(int id) => id != 0 && _flags.Contains(id);

        public static bool Set(WorldFlag flag)
        {
            if (flag == null || flag.Id == 0) return false;
            return Set(flag.Id, flag.Kind);
        }

        public static bool Set(int id, WorldFlag.FlagKind kind)
        {
            if (id == 0 || !_flags.Add(id)) return false;
            _kinds[id] = kind;
            _kindCounts[(int)kind]++;
            IsDirty = true;
            VelumEvents.RaiseWorldFlagSet(id);
            return true;
        }

        public static int Count(WorldFlag.FlagKind kind) => _kindCounts[(int)kind];

        public static void Snapshot(out int[] ids, out int[] kinds)
        {
            ids = new int[_flags.Count];
            kinds = new int[_flags.Count];
            int i = 0;
            foreach (int id in _flags)
            {
                ids[i] = id;
                kinds[i] = _kinds.TryGetValue(id, out WorldFlag.FlagKind k) ? (int)k : 0;
                i++;
            }
        }

        public static void Load(int[] ids, int[] kinds)
        {
            Clear();
            if (ids == null) return;
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == 0 || !_flags.Add(ids[i])) continue;
                int k = kinds != null && i < kinds.Length ? kinds[i] : 0;
                if (k < 0 || k >= KindCount) k = 0;
                _kinds[ids[i]] = (WorldFlag.FlagKind)k;
                _kindCounts[k]++;
            }
            IsDirty = false;
        }

        public static void MarkClean() => IsDirty = false;

        public static void Clear()
        {
            _flags.Clear();
            _kinds.Clear();
            for (int i = 0; i < _kindCounts.Length; i++) _kindCounts[i] = 0;
            IsDirty = false;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }
}
