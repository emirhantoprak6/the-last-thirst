using System.Collections.Generic;

namespace Velum.Core
{
    public interface IResettable
    {
        void CaptureCheckpoint();

        void ResetToCheckpoint();
    }

    public interface IWorldStateListener
    {
        void ApplyInstant();
    }

    public static class ResettableRegistry
    {
        private static readonly List<IResettable> _items = new List<IResettable>();

        public static void Register(IResettable item)
        {
            if (item != null && !_items.Contains(item)) _items.Add(item);
        }

        public static void Unregister(IResettable item) => _items.Remove(item);

        public static void CaptureAll()
        {
            for (int i = 0; i < _items.Count; i++) _items[i].CaptureCheckpoint();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < _items.Count; i++) _items[i].ResetToCheckpoint();
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _items.Clear();
    }
}
