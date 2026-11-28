using System;
using UnityEngine;

namespace Velum.Core
{
    public static class EnemyToggle
    {
        private const string InvulnerablePrefKey = "Velum.Invulnerable.v2";

        public static bool Disabled { get; private set; }
        public static bool Invulnerable { get; private set; }

        public static bool UnlimitedOrbs { get; private set; }

        public static event Action Changed;

        public static void SetDisabled(bool value)
        {
            if (Disabled == value) return;
            Disabled = value;
            Changed?.Invoke();
        }

        public static void SetInvulnerable(bool value)
        {
            if (Invulnerable == value) return;
            Invulnerable = value;
            Changed?.Invoke();
        }

        public static void SetUnlimitedOrbs(bool value)
        {
            if (UnlimitedOrbs == value) return;
            UnlimitedOrbs = value;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Disabled = false;
            UnlimitedOrbs = false;
            Invulnerable = false;

            PlayerPrefs.DeleteKey(InvulnerablePrefKey);
            GamePause.NormalTimeScale = 1f;
            Changed = null;
        }
    }
}
