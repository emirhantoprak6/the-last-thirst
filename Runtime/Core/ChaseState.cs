using UnityEngine;

namespace Velum.Core
{
    public static class ChaseState
    {
        public static bool Active { get; private set; }

        public static Vector3 ChaserPosition { get; private set; }

        public static bool MasterActive { get; private set; }

        public static Vector3 MasterPosition { get; private set; }

        public static bool AnyActive => Active || MasterActive;

        public static void SetChaser(bool active, Vector3 position)
        {
            Active = active;
            ChaserPosition = position;
        }

        public static void SetMaster(bool active, Vector3 position)
        {
            MasterActive = active;
            MasterPosition = position;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = false;
            MasterActive = false;
            ChaserPosition = Vector3.zero;
            MasterPosition = Vector3.zero;
        }
    }
}
