using UnityEngine;
using Velum.Core;
using Velum.Cutscene;
using Velum.Player;
using Velum.UI;

namespace Velum.Interaction
{
    public sealed class TasIpucuIzleyici : MonoBehaviour
    {
        private const float KontrolAraligi = 0.5f;
        private const float YarimIlerleme = 0.8f;
        private const float DurguSure = 3f;
        private const float YakinMesafe = 6f;
        private const float MenuIpucuMesafe = 4f;
        private const float MenuIpucuSure = 15f;
        private const float DurguHiz = 0.1f;

        private const int SiraSonaKadar = 6;
        private const int SiraAnaMenu = 7;

        private float _sonraki;
        private float _hareketsiz;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            if (FindFirstObjectByType<TasIpucuIzleyici>() != null) return;
            var go = new GameObject("TasIpucuIzleyici");
            DontDestroyOnLoad(go);
            go.AddComponent<TasIpucuIzleyici>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _sonraki) return;
            _sonraki = Time.unscaledTime + KontrolAraligi;

            if (!PlayerLocator.Exists || Time.timeScale <= 0f || CutsceneState.IsPlaying || GamePause.IsPaused) return;
            bool ikisiGosterildi = TakilmaKaydi.IpucuGosterildi(SiraSonaKadar) && TakilmaKaydi.IpucuGosterildi(SiraAnaMenu);
            if (ikisiGosterildi) return;

            Vector3 oyuncu = PlayerLocator.Position;
            bool oyuncuDurgun = PlayerSense.Speed < DurguHiz;
            bool yakinTasVar = false;
            bool tasDurgunYakin = false;

            var bloklar = PushableBlock.All;
            for (int i = 0; i < bloklar.Count; i++)
            {
                PushableBlock b = bloklar[i];
                if (b == null || b.IsSolved || b.Mode != PushMode.SingleTarget || b.PushFace == null) continue;

                Vector3 fark = b.PushFace.position - oyuncu;
                float d = fark.magnitude;
                bool tasDurgun = b.CurrentSpeed < DurguHiz && (b.LastActiveTime < 0f || Time.time - b.LastActiveTime >= DurguSure);

                if (!TakilmaKaydi.IpucuGosterildi(SiraSonaKadar) && d <= YakinMesafe && b.LastActiveTime >= 0f
                    && b.Progress01 >= YarimIlerleme && tasDurgun)
                {
                    Goster(SiraSonaKadar);
                    _hareketsiz = 0f;
                    return;
                }

                if (d <= MenuIpucuMesafe)
                {
                    yakinTasVar = true;
                    if (tasDurgun) tasDurgunYakin = true;
                }
            }

            if (TakilmaKaydi.IpucuGosterildi(SiraAnaMenu)) return;
            if (yakinTasVar && tasDurgunYakin && oyuncuDurgun) _hareketsiz += KontrolAraligi;
            else _hareketsiz = 0f;
            if (_hareketsiz >= MenuIpucuSure)
            {
                Goster(SiraAnaMenu);
                _hareketsiz = 0f;
            }
        }

        private static void Goster(int sira)
        {
            TakilmaKaydi.IpucuIsaretle(sira);
            SagIpucu.Goster(Dil.T(PlayerRespawner.IpucuAnahtarlari[sira]), 7f);
        }
    }
}
