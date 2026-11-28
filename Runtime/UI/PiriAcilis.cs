using UnityEngine;
using UnityEngine.UI;

namespace Velum.UI
{
    public sealed class PiriAcilis : MonoBehaviour
    {
        private const string Yazi = "PIRI STUDIOS";
        private const float GirisSuresi = 0.6f;
        private const float BeklemeSuresi = 2.4f;
        private const float CikisSuresi = 0.8f;
        private const int DilimSayisi = 5;

        private CanvasGroup _grup;
        private RectTransform _ana, _kirmizi, _camgobegi;
        private RectTransform[] _dilimler;
        private Image[] _dilimResimleri;
        private float _t;
        private float _sonrakiGlitch;
        private float _glitchBitis;

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            var go = new GameObject("PiriAcilis");
            DontDestroyOnLoad(go);
            go.AddComponent<PiriAcilis>();
        }
#endif

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _grup = gameObject.AddComponent<CanvasGroup>();
            _grup.blocksRaycasts = true;

            var siyah = Katman("Siyah", Color.black);
            siyah.anchorMin = Vector2.zero;
            siyah.anchorMax = Vector2.one;
            siyah.sizeDelta = Vector2.zero;

            Font font = Velum.UI.VelumFont.Get();
            _kirmizi = Metin("Kirmizi", font, new Color(1f, 0.1f, 0.2f, 0.75f));
            _camgobegi = Metin("Camgobegi", font, new Color(0.1f, 0.9f, 1f, 0.75f));
            _ana = Metin("Ana", font, new Color(0.93f, 0.91f, 0.86f, 1f));

            _dilimler = new RectTransform[DilimSayisi];
            _dilimResimleri = new Image[DilimSayisi];
            for (int i = 0; i < DilimSayisi; i++)
            {
                _dilimler[i] = Katman("Dilim" + i, new Color(0.93f, 0.91f, 0.86f, 0.9f));
                _dilimResimleri[i] = _dilimler[i].GetComponent<Image>();
                _dilimResimleri[i].enabled = false;
            }

            _grup.alpha = 0f;
            _sonrakiGlitch = 0.35f;
        }

        private RectTransform Katman(string ad, Color renk)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.color = renk;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private RectTransform Metin(string ad, Font font, Color renk)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = Yazi;
            t.fontSize = 132;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.color = renk;
            t.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1600f, 300f);
            return rt;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float toplam = GirisSuresi + BeklemeSuresi + CikisSuresi;
            if (_t >= toplam) { Destroy(gameObject); return; }

            _grup.alpha = _t < GirisSuresi ? _t / GirisSuresi
                : _t > GirisSuresi + BeklemeSuresi ? 1f - (_t - GirisSuresi - BeklemeSuresi) / CikisSuresi
                : 1f;

            if (_t >= _sonrakiGlitch)
            {
                _glitchBitis = _t + Random.Range(0.06f, 0.18f);
                _sonrakiGlitch = _t + Random.Range(0.35f, 0.9f);
            }
            bool glitch = _t < _glitchBitis;
            float kayma = glitch ? Random.Range(8f, 22f) : 3f;
            float titre = glitch ? Random.Range(-10f, 10f) : 0f;

            _ana.anchoredPosition = new Vector2(titre, 0f);
            _kirmizi.anchoredPosition = new Vector2(titre - kayma, glitch ? Random.Range(-4f, 4f) : 0f);
            _camgobegi.anchoredPosition = new Vector2(titre + kayma, glitch ? Random.Range(-4f, 4f) : 0f);

            for (int i = 0; i < DilimSayisi; i++)
            {
                bool acik = glitch && Random.value < 0.6f;
                _dilimResimleri[i].enabled = acik;
                if (!acik) continue;
                _dilimler[i].anchoredPosition = new Vector2(Random.Range(-260f, 260f), Random.Range(-70f, 70f));
                _dilimler[i].sizeDelta = new Vector2(Random.Range(120f, 700f), Random.Range(2f, 9f));
            }
        }
    }
}
