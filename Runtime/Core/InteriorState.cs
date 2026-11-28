using UnityEngine;

namespace Velum.Core
{
    public static class InteriorState
    {
        private static int _count;

        public static bool IsInside => _count > 0;

        public static void Enter() => _count++;

        public static void Exit() => _count = Mathf.Max(0, _count - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _count = 0;
    }
}
