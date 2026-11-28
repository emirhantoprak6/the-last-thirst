using System;
using UnityEngine;

namespace Velum.Core
{
    public static class DusmanOdulu
    {
        public static event Action Olduruldu;

        public static void Bildir() => Olduruldu?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Olduruldu = null;
    }
}
