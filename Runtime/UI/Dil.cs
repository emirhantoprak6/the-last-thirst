using System;
using UnityEngine;

namespace Velum.UI
{
    public enum DilKodu { EN = 0, TR = 1, ES = 2, DE = 3, FR = 4, PT = 5, RU = 6 }

    public static class Dil
    {
        private const string PrefsAnahtari = "Velum.Language";
        public const int DilSayisi = 7;

        public static readonly string[] DilAdlari =
            { "ENGLISH", "TÜRKÇE", "ESPAÑOL", "DEUTSCH", "FRANÇAIS", "PORTUGUÊS (BR)", "РУССКИЙ" };

        private static DilKodu _aktif;
        private static bool _yuklendi;
        private static bool _uyarildi;

        public static event Action Degisti;

        public static DilKodu Aktif
        {
            get
            {
                if (!_yuklendi)
                {
                    int k = PlayerPrefs.HasKey(PrefsAnahtari) ? PlayerPrefs.GetInt(PrefsAnahtari, 0) : (int)SistemDili();
                    _aktif = (k >= 0 && k < DilSayisi) ? (DilKodu)k : DilKodu.EN;
                    _yuklendi = true;
                }
                return _aktif;
            }
        }

        private static DilKodu SistemDili()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Turkish: return DilKodu.TR;
                case SystemLanguage.Spanish: return DilKodu.ES;
                case SystemLanguage.German: return DilKodu.DE;
                case SystemLanguage.French: return DilKodu.FR;
                case SystemLanguage.Portuguese: return DilKodu.PT;
                case SystemLanguage.Russian: return DilKodu.RU;
                default: return DilKodu.EN;
            }
        }

        public static void Ayarla(DilKodu kod)
        {
            if (_yuklendi && kod == _aktif) return;
            _aktif = kod;
            _yuklendi = true;
            PlayerPrefs.SetInt(PrefsAnahtari, (int)kod);
            PlayerPrefs.Save();
            Degisti?.Invoke();
        }

        public static string T(string anahtar)
        {
            if (string.IsNullOrEmpty(anahtar)) return string.Empty;
            string[] satir;
            if (DilTablosu.Tablo.TryGetValue(anahtar, out satir) && satir != null)
            {
                int i = (int)Aktif;
                if (i < satir.Length && !string.IsNullOrEmpty(satir[i])) return satir[i];
                if (satir.Length > 0 && !string.IsNullOrEmpty(satir[0])) return satir[0];
            }
#if UNITY_EDITOR
            if (!_uyarildi)
            {
                _uyarildi = true;
                Debug.LogWarning("[Dil] Çeviri anahtarı bulunamadı: " + anahtar + " (yalnız ilk eksik anahtar bildirilir).");
            }
#endif
            return anahtar;
        }

        private static System.Collections.Generic.Dictionary<string, string> _enAnahtar;

        public static string AnahtarBul(string en)
        {
            if (string.IsNullOrEmpty(en)) return null;
            if (_enAnahtar == null)
            {
                _enAnahtar = new System.Collections.Generic.Dictionary<string, string>();
                foreach (System.Collections.Generic.KeyValuePair<string, string[]> k in DilTablosu.Tablo)
                {
                    if (k.Value == null || k.Value.Length == 0 || string.IsNullOrEmpty(k.Value[0])) continue;
                    if (!_enAnahtar.ContainsKey(k.Value[0])) _enAnahtar.Add(k.Value[0], k.Key);
                }
            }
            string anahtar;
            return _enAnahtar.TryGetValue(en, out anahtar) ? anahtar : null;
        }

        public static string Cevir(string en)
        {
            string anahtar = AnahtarBul(en);
            return anahtar != null ? T(anahtar) : en;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Sifirla()
        {
            _yuklendi = false;
            _uyarildi = false;
            Degisti = null;
            _enAnahtar = null;
        }
    }
}
