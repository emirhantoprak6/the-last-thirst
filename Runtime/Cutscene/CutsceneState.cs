using UnityEngine;

namespace Velum.Cutscene
{
    public static class CutsceneState
    {
        private static int _aktif;

        public static bool IsPlaying => _aktif > 0;

        public static void Begin() => _aktif++;

        public static void End()
        {
            if (_aktif > 0) _aktif--;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _aktif = 0;
    }
}
