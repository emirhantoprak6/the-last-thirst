using UnityEngine;

namespace Velum.Core
{
    public static class UpdraftState
    {
        public static bool Active { get; private set; }

        public static float CeilingY { get; private set; }

        public static float LiftAcceleration { get; private set; }
        public static float MaxRiseSpeed { get; private set; }

        private static object _owner;

        public static void Enter(object owner, float ceilingY, float liftAcceleration, float maxRiseSpeed)
        {
            _owner = owner;
            Active = true;
            CeilingY = ceilingY;
            LiftAcceleration = liftAcceleration;
            MaxRiseSpeed = maxRiseSpeed;
        }

        public static void Exit(object owner)
        {
            if (_owner != owner) return;
            _owner = null;
            Active = false;
        }

        public static float TargetVerticalSpeed(float worldY, float glideFallSpeed)
            => worldY < CeilingY ? MaxRiseSpeed : glideFallSpeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _owner = null;
            Active = false;
        }
    }
}
