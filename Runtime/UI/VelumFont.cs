using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Velum.UI
{
    public static class VelumFont
    {
        private static readonly string[] KaynakAdlari = { "RobotoCondensed-Bold", "bnaxelgrotesk-bold" };

        private static Font _font;
        private static bool _bilgiVerildi;

        public static Font Get()
        {
            if (_font != null) return _font;
            for (int i = 0; i < KaynakAdlari.Length; i++)
            {
                _font = Resources.Load<Font>(KaynakAdlari[i]);
                if (_font != null)
                {
                    if (i > 0 && !_bilgiVerildi)
                    {
                        _bilgiVerildi = true;
                        Debug.Log("[VelumFont] RobotoCondensed-Bold bulunamadı; mevcut BN fontu kullanılıyor.");
                    }
                    return _font;
                }
            }
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Sifirla()
        {
            _font = null;
            _bilgiVerildi = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Kur()
        {
            SceneManager.sceneLoaded -= SahneYuklendi;
            SceneManager.sceneLoaded += SahneYuklendi;
            HepsineUygula();
        }

        private static void SahneYuklendi(Scene s, LoadSceneMode m) => HepsineUygula();

        private static void HepsineUygula()
        {
            Font f = Get();
            Text[] hepsi = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < hepsi.Length; i++) hepsi[i].font = f;
        }
    }
}
