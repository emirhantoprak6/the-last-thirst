using UnityEngine;
using UnityEngine.UI;
using Velum.Core;
using Velum.Cutscene;

namespace Velum.UI
{
    public sealed class SagIpucu : MonoBehaviour
    {
        private const float GirisSuresi = 0.5f;
        private const float CikisSuresi = 0.8f;
        private const float KutuGenislik = 560f;
        private const float KutuYukseklik = 200f;
        private const float SagBosluk = 56f;

        private static readonly Color KagitRengi = new Color(0.910f, 0.886f, 0.816f, 1f);

        private enum Faz { Bos, Giris, Bekleme, Cikis }

        private static SagIpucu _ornek;

        private CanvasGroup _grup;
        private Text _yazi;
        private Faz _faz;
        private float _gorunum;
        private float _kalan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            if (_ornek != null) return;
            var go = new GameObject("SagIpucu");
            DontDestroyOnLoad(go);
            go.AddComponent<SagIpucu>();
        }

        public static void Goster(string metin, float sure = 7f)
        {
            if (string.IsNullOrEmpty(metin) || sure <= 0f) return;
            if (_ornek == null) Baslat();
            if (_ornek == null) return;
            _ornek.GosterIc(metin, sure);
        }

        private void Awake()
        {
            _ornek = this;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _grup = gameObject.AddComponent<CanvasGroup>();
            _grup.alpha = 0f;
            _grup.blocksRaycasts = false;
            _grup.interactable = false;

            var yaziGo = new GameObject("Yazi", typeof(RectTransform), typeof(Text), typeof(Shadow));
            yaziGo.transform.SetParent(transform, false);
            var rt = yaziGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(KutuGenislik, KutuYukseklik);
            rt.anchoredPosition = new Vector2(-SagBosluk, 0f);

            _yazi = yaziGo.GetComponent<Text>();
            _yazi.font = VelumFont.Get();
            _yazi.fontSize = 28;
            _yazi.fontStyle = FontStyle.Bold;
            _yazi.alignment = TextAnchor.MiddleRight;
            _yazi.horizontalOverflow = HorizontalWrapMode.Wrap;
            _yazi.verticalOverflow = VerticalWrapMode.Truncate;
            _yazi.resizeTextForBestFit = true;
            _yazi.resizeTextMinSize = 14;
            _yazi.resizeTextMaxSize = 28;
            _yazi.raycastTarget = false;
            _yazi.color = KagitRengi;

            var golge = yaziGo.GetComponent<Shadow>();
            golge.effectColor = new Color(0f, 0f, 0f, 0.75f);
            golge.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private void OnDestroy()
        {
            if (_ornek == this) _ornek = null;
        }

        private void GosterIc(string metin, float sure)
        {
            _yazi.text = metin;
            _kalan = sure;
            _gorunum = 0f;
            _faz = Faz.Giris;
            _grup.alpha = 0f;
        }

        private void Update()
        {
            if (_faz == Faz.Bos) return;

            bool gizli = GamePause.IsPaused || GamePause.Kilitli || CutsceneState.IsPlaying
                         || (VelumMenus.Aktif != null && VelumMenus.Aktif.IsOpen);
            if (gizli)
            {
                _grup.alpha = 0f;
                return;
            }

            float dt = Time.unscaledDeltaTime;
            switch (_faz)
            {
                case Faz.Giris:
                    _gorunum = Mathf.MoveTowards(_gorunum, 1f, dt / GirisSuresi);
                    if (_gorunum >= 1f) _faz = Faz.Bekleme;
                    break;
                case Faz.Bekleme:
                    _kalan -= dt;
                    if (_kalan <= 0f) _faz = Faz.Cikis;
                    break;
                case Faz.Cikis:
                    _gorunum = Mathf.MoveTowards(_gorunum, 0f, dt / CikisSuresi);
                    if (_gorunum <= 0f)
                    {
                        _faz = Faz.Bos;
                        _grup.alpha = 0f;
                        return;
                    }
                    break;
            }
            _grup.alpha = _gorunum;
        }
    }
}
