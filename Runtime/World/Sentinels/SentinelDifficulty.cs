using UnityEngine;

namespace Velum.World.Sentinels
{
    [CreateAssetMenu(fileName = "SentinelDifficulty", menuName = "Velum/Gözcü/Zorluk")]
    public class SentinelDifficulty : ScriptableObject
    {
        [Tooltip("Farkındalık dolum hızı çarpanı (1 = olduğu gibi, 0.75 = kolay).")]
        [Min(0.1f)] public float globalAwarenessMultiplier = 1f;
        [Tooltip("Hareket hızı çarpanı (1 = olduğu gibi, 0.75 = kolay).")]
        [Min(0.1f)] public float globalSpeedMultiplier = 1f;

        private static SentinelDifficulty _active;

        public static SentinelDifficulty Active
        {
            get => _active;
            set => _active = value;
        }

        public static float Awareness => _active != null ? _active.globalAwarenessMultiplier : 1f;
        public static float Speed => _active != null ? _active.globalSpeedMultiplier : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _active = null;
    }
}
