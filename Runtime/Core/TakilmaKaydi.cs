using UnityEngine;

namespace Velum.Core
{
    public static class TakilmaKaydi
    {
        public static int KureVerilen { get; set; }

        public static bool NotGosterildi { get; set; }

        public static int IpucuMaskesi { get; set; }

        public static bool IpucuGosterildi(int sira) => (IpucuMaskesi & (1 << sira)) != 0;

        public static void IpucuIsaretle(int sira) => IpucuMaskesi |= 1 << sira;

        public static void Sifirla()
        {
            KureVerilen = 0;
            NotGosterildi = false;
            IpucuMaskesi = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Sifirla();
    }
}
