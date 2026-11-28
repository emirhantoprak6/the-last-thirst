using UnityEngine;

namespace Velum.Core
{
    public static class StealthState
    {
        public static bool Crouched { get; private set; }

        public static bool IsConcealed => Crouched && ThreatState.Level < ThreatState.SuspicionLevel;

        public static void SetCrouched(bool crouched) => Crouched = crouched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Crouched = false;
    }
}
