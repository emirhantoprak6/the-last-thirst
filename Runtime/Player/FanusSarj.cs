using UnityEngine;

namespace Velum.Player
{
    public static class FanusSarj
    {
        private static float _ilkDolum = 2.5f;
        private static float _dolumSuresi = 5f;
        private static float _darbeSuresi = 1.6f;
        private static float _dolumSuresiSimdi = 2.5f;
        private static float _darbeKalan;

        public static bool Aktif { get; private set; }

        public static float Sarj { get; private set; }

        public static bool Hazir => Aktif && Sarj >= 1f && _darbeKalan <= 0f;

        public static bool Darbe => Aktif && _darbeKalan > 0f;

        public static float DarbeOrani => Aktif && _darbeKalan > 0f ? Mathf.Clamp01(_darbeKalan / _darbeSuresi) : 0f;

        public static void Kur(bool aktif, float ilkDolum, float dolumSuresi, float darbeSuresi)
        {
            Aktif = aktif;
            _ilkDolum = Mathf.Max(0.1f, ilkDolum);
            _dolumSuresi = Mathf.Max(0.1f, dolumSuresi);
            _darbeSuresi = Mathf.Max(0.2f, darbeSuresi);
            Sifirla();
        }

        public static void Sifirla()
        {
            Sarj = 0f;
            _darbeKalan = 0f;
            _dolumSuresiSimdi = _ilkDolum;
        }

        public static bool Bas()
        {
            if (!Hazir) return false;
            _darbeKalan = _darbeSuresi;
            Sarj = 0f;
            _dolumSuresiSimdi = _dolumSuresi;
            return true;
        }

        public static void Tick(float dt)
        {
            if (!Aktif) return;
            if (_darbeKalan > 0f)
            {
                _darbeKalan -= dt;
                return;
            }
            Sarj = Mathf.Min(1f, Sarj + dt / _dolumSuresiSimdi);
        }
    }
}
