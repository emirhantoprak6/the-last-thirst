using UnityEngine;

namespace Velum.Core
{
    public enum PlayerStance
    {
        Standing,
        Crouched,
        Airborne,
        Hanging
    }

    public static class PlayerSense
    {
        public const float MovingThreshold = 0.15f;

        public static float Speed { get; private set; }
        public static Vector3 Velocity { get; private set; }

        public static Vector3 FeetPos { get; private set; }
        public static PlayerStance Stance { get; private set; }
        public static bool Running { get; private set; }
        public static bool Sprinting { get; private set; }
        public static bool HearthOn { get; private set; }

        public static float HearthRadius { get; private set; }
        public static bool InHideZone { get; private set; }

        public static bool HiddenByZone { get; private set; }
        public static Vector3 HeadPos { get; private set; }
        public static Vector3 ChestPos { get; private set; }
        public static Vector3 HipPos { get; private set; }

        public static bool ListenHeld { get; set; }

        public static bool Moving => Speed > MovingThreshold;

        public static bool Gliding { get; set; }

        public static bool OrbAiming { get; set; }

        public static bool PushHidden { get; set; }

        public static bool Spared => HearthOn && !Moving;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool _overridden;
#endif

        public static void Write(float speed, Vector3 velocity, PlayerStance stance, bool running, bool sprinting,
            bool hearthOn, bool inHideZone, bool hiddenByZone, Vector3 feet, Vector3 head, Vector3 chest, Vector3 hip)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_overridden) return;
#endif
            FeetPos = feet;
            Speed = speed;
            Velocity = velocity;
            Stance = stance;
            Running = running;
            Sprinting = sprinting;
            HearthOn = hearthOn;
            InHideZone = inHideZone;
            HiddenByZone = hiddenByZone;
            HeadPos = head;
            ChestPos = chest;
            HipPos = hip;
        }

        public static void WriteHearthRadius(float radius)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_overridden) return;
#endif
            HearthRadius = radius;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD

        public static void OverrideForTest(float speed, PlayerStance stance, bool hearthOn, bool inHideZone,
            Vector3 feet, bool running = false, bool sprinting = false, Vector3 velocity = default, float hearthRadius = 0f)
        {
            _overridden = false;
            bool crouched = stance == PlayerStance.Crouched;
            float h = crouched ? 1f : 1.6f;
            float c = crouched ? 0.7f : 1.1f;
            float p = crouched ? 0.4f : 0.6f;
            Write(speed, velocity, stance, running, sprinting, hearthOn, inHideZone, inHideZone && crouched, feet,
                feet + Vector3.up * h, feet + Vector3.up * c, feet + Vector3.up * p);
            HearthRadius = hearthRadius;
            _overridden = true;
        }

        public static void ClearOverride()
        {
            _overridden = false;
            Write(0f, Vector3.zero, PlayerStance.Standing, false, false, false, false, false, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero);
            HearthRadius = 0f;
        }

        public static bool IsOverridden => _overridden;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _overridden = false;
#endif
            Write(0f, Vector3.zero, PlayerStance.Standing, false, false, false, false, false, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero);
            HearthRadius = 0f;
            ListenHeld = false;
        }
    }
}
