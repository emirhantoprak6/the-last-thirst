using UnityEngine;

namespace Velum.Core
{
    public enum OlumKaynagi { Bilinmiyor, Gozcu, KucukDuman, Efendi, Dusme }

    public static class OlumNedeni
    {
        public static OlumKaynagi Kaynak { get; private set; }
        public static bool FanusAcikti { get; private set; }

        public static void Ayarla(OlumKaynagi kaynak)
        {
            Kaynak = kaynak;
            FanusAcikti = PlayerSense.HearthOn;
        }

        public static void Tuket(out OlumKaynagi kaynak, out bool fanusAcikti)
        {
            kaynak = Kaynak;
            fanusAcikti = FanusAcikti;
            Kaynak = OlumKaynagi.Bilinmiyor;
            FanusAcikti = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Kaynak = OlumKaynagi.Bilinmiyor;
            FanusAcikti = false;
        }
    }
}
