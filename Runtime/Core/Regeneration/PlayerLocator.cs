using UnityEngine;

namespace Velum.Core
{
    public static class PlayerLocator
    {
        public static Transform Transform { get; private set; }

        public static bool Exists => Transform != null;

        public static Vector3 Position => Transform != null ? Transform.position : new Vector3(0f, -10000f, 0f);

        public static void Register(Transform player) => Transform = player;

        public static void Unregister(Transform player)
        {
            if (Transform == player) Transform = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Transform = null;
    }
}
