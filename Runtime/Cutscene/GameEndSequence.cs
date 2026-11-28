using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Velum.Audio;
using Velum.Core;
using Velum.UI;

namespace Velum.Cutscene
{
    public class GameEndSequence : MonoBehaviour
    {
        [Tooltip("Başlık (menü fontu).")]
        [SerializeField] private string _title = VelumMenus.GameTitle;
        [Tooltip("Credits satırları.")]
        [SerializeField] private List<string> _credits = new List<string> { "Emirhan Toprak" };
        [Tooltip("Başlık/credits bekleme süresi (s).")]
        [SerializeField] private float _holdSeconds = 4f;

        [Header("Final kesmesi (CS_Final sonrası)")]
        [Tooltip("Son kesmenin zemin rengi (#ffffff saf beyaz).")]
        [SerializeField] private Color _zeminRengi = Color.white;
        [Tooltip("Başlık görselinin ekran genişliğine oranı (en-boy oranı korunur).")]
        [SerializeField, Range(0.1f, 1f)] private float _gorselGenislikOrani = 0.9f;
        [Tooltip("Işığa gömülme süresi (s): karakterden sıcak bir ışık açılır, büyüyüp ekranı yutar, saf beyaza oturur.")]
        [SerializeField, Min(0.5f)] private float _isikGecisi = 7f;
        [Tooltip("Işığın ilk sıcak tonu; geçiş sonunda zemin rengine (beyaz) döner.")]
        [SerializeField] private Color _isikRengi = new Color(1f, 0.95f, 0.84f, 1f);
        [Tooltip("Işık çekirdeğinin nefes alma (hafif nabız) şiddeti (0 = yok).")]
        [SerializeField, Range(0f, 0.3f)] private float _isikNabiz = 0.08f;
        [Tooltip("Beyaz dolduktan sonra başlık görselinin belirme süresi (s).")]
        [SerializeField, Min(0.1f)] private float _baslikBelirme = 2f;
        [Tooltip("Başlık görseli tek başına kalma süresi (s); sonra imza yazısı belirir.")]
        [SerializeField, Min(0f)] private float _baslikBekleme = 10f;
        [Tooltip("İmza yazısı (menü fontu).")]
        [SerializeField] private string _imza = "a Emirhan Toprak Game";
        [Tooltip("İmza yazısı rengi (başlık görselinin koyu kömür tonu).")]
        [SerializeField] private Color _imzaRengi = new Color(0.17f, 0.16f, 0.15f, 1f);
        [Tooltip("İmza yazı boyutu.")]
        [SerializeField, Min(10)] private int _imzaBoyut = 46;
        [Tooltip("İmza harf aralığı (UI birimi).")]
        [SerializeField, Min(0f)] private float _imzaAralik = 6f;
        [Tooltip("İmzanın başlık görselinin altından uzaklığı (UI birimi, 1080p referans).")]
        [SerializeField, Min(0f)] private float _imzaBosluk = 70f;
        [Tooltip("İmzanın belirme süresi (s).")]
        [SerializeField, Min(0.1f)] private float _imzaBelirme = 1.5f;
        [Tooltip("İmza belirdikten sonra yazıların sönmeye başlamasına kadar geçen süre (s).")]
        [SerializeField, Min(0f)] private float _imzaKalma = 6f;
        [Tooltip("Başlık + imzanın sönme süresi (s).")]
        [SerializeField, Min(0.1f)] private float _baslikSonme = 2f;
        [Tooltip("Yazılar gittikten sonra boş beyazın kalma süresi (s).")]
        [SerializeField, Min(0f)] private float _bosBeyaz = 3f;
        [Tooltip("Beyazın siyaha sönme süresi (s); final müziği de bu sürede söner.")]
        [SerializeField, Min(0.1f)] private float _arkaSonme = 2f;
        [Tooltip("Menüye siyahtan açılma süresi (s).")]
        [SerializeField, Min(0.1f)] private float _menuAcilma = 1.5f;

        private const string BaslikGorselAdi = "THE LAST THIRST";
        private bool _running;

        public bool BeyazDoldu { get; private set; }

        public void Begin()
        {
            if (_running) return;
            _running = true;
            StartCoroutine(Run());
        }

        public void BeginKesme(Transform odak = null)
        {
            if (_running) return;
            _running = true;
            BeyazDoldu = false;

            var canvasGo = new GameObject("FinalKesme");
            canvasGo.AddComponent<KesmeKosucu>().StartCoroutine(Kesme(canvasGo, odak));
        }

        private sealed class KesmeKosucu : MonoBehaviour { }

        private IEnumerator Kesme(GameObject canvasGo, Transform odak)
        {
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Texture2D isikDokusu = IsikDokusu();
            RawImage hale = IsikKatmani(canvasGo.transform, "IsikHale", isikDokusu);
            RawImage cekirdek = IsikKatmani(canvasGo.transform, "IsikCekirdek", isikDokusu);

            var zemin = new GameObject("Beyaz", typeof(RectTransform)).AddComponent<Image>();
            zemin.transform.SetParent(canvasGo.transform, false);
            Gerdir(zemin.rectTransform);
            zemin.color = _zeminRengi;
            zemin.raycastTarget = false;

            var tex = Resources.Load<Texture2D>(BaslikGorselAdi);
            RawImage gorsel = null;
            float gorselYari = 0f;
            if (tex != null)
            {
                gorsel = new GameObject("Baslik", typeof(RectTransform)).AddComponent<RawImage>();
                gorsel.transform.SetParent(canvasGo.transform, false);
                gorsel.texture = tex;
                gorsel.raycastTarget = false;
                RectTransform r = gorsel.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                float oran = (float)tex.width / Mathf.Max(1, tex.height);
                float gen = Mathf.Min(1920f * _gorselGenislikOrani, 1080f * 0.9f * oran);
                r.sizeDelta = new Vector2(gen, gen / oran);
                r.anchoredPosition = Vector2.zero;
                gorselYari = gen / oran * 0.5f;
            }

            Text imza = ImzaYazisi(canvasGo.transform, gorselYari);

            Saydamlik(zemin, 0f);
            if (gorsel != null) Saydamlik(gorsel, 0f);
            yield return IsigaGomul((RectTransform)canvasGo.transform, hale, cekirdek, zemin, odak);
            BeyazDoldu = true;
            Destroy(hale.gameObject);
            Destroy(cekirdek.gameObject);
            Destroy(isikDokusu);

            if (gorsel != null) yield return Belirt(gorsel, _baslikBelirme);
            yield return Bekle(_baslikBekleme);
            yield return Belirt(imza, _imzaBelirme);
            yield return Bekle(_imzaKalma);

            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / _baslikSonme);
                float a = 1f - t * t;
                if (gorsel != null) Saydamlik(gorsel, a);
                Saydamlik(imza, a);
                yield return null;
            }

            yield return Bekle(_bosBeyaz);

            MusicDirector.Cue(null, 0f, 0f, _arkaSonme, false);
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / _arkaSonme);
                zemin.color = Color.Lerp(_zeminRengi, Color.black, t);
                yield return null;
            }

            AudioVolumes.Load();

            var menus = UnityEngine.Object.FindFirstObjectByType<VelumMenus>();
            GamePause.KilitAc();
            if (menus != null)
            {
                GamePause.Pause();
                menus.Push(Velum.UI.MenuScreen.Main);
            }

            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / _menuAcilma);
                Saydamlik(zemin, 1f - t);
                yield return null;
            }

            Destroy(canvasGo);
            _running = false;
        }

        private IEnumerator IsigaGomul(RectTransform tuval, RawImage hale, RawImage cekirdek, Image zemin, Transform odak)
        {
            Camera kamera = Camera.main;
            Vector2 merkez = new Vector2(0.5f, 0.5f);
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / _isikGecisi);

                Vector2 nokta = merkez;
                if (odak != null && kamera != null)
                {
                    Vector3 v = kamera.WorldToViewportPoint(odak.position + Vector3.up);
                    if (v.z > 0f) nokta = new Vector2(Mathf.Clamp01(v.x), Mathf.Clamp01(v.y));
                }
                nokta = Vector2.Lerp(nokta, merkez, Mathf.SmoothStep(0f, 1f, t));

                float yukseklik = tuval.rect.height;
                float buyume = t * t * (3f - 2f * t);
                float nabiz = 1f + _isikNabiz * Mathf.Sin(t * Mathf.PI * 5f) * (1f - t);
                Color sicak = Color.Lerp(_isikRengi, _zeminRengi, t * t);

                IsikYerlestir(hale, nokta, yukseklik * Mathf.Lerp(0.5f, 4f, buyume));
                hale.color = new Color(sicak.r, sicak.g, sicak.b, 0.8f * Mathf.SmoothStep(0f, 1f, t * 1.4f));

                IsikYerlestir(cekirdek, nokta, yukseklik * Mathf.Lerp(0.08f, 2.4f, t * t) * nabiz);
                cekirdek.color = new Color(sicak.r, sicak.g, sicak.b, Mathf.SmoothStep(0f, 1f, t * 2.5f));

                float duz = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));
                zemin.color = new Color(sicak.r, sicak.g, sicak.b, duz);
                yield return null;
            }
            zemin.color = _zeminRengi;
        }

        private static void IsikYerlestir(RawImage isik, Vector2 nokta, float cap)
        {
            RectTransform r = isik.rectTransform;
            r.anchorMin = r.anchorMax = nokta;
            r.sizeDelta = new Vector2(cap, cap);
        }

        private static RawImage IsikKatmani(Transform parent, string ad, Texture2D doku)
        {
            var isik = new GameObject(ad, typeof(RectTransform)).AddComponent<RawImage>();
            isik.transform.SetParent(parent, false);
            isik.texture = doku;
            isik.raycastTarget = false;
            isik.color = new Color(1f, 1f, 1f, 0f);
            RectTransform r = isik.rectTransform;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            return isik;
        }

        private static Texture2D IsikDokusu()
        {
            const int boyut = 128;
            var doku = new Texture2D(boyut, boyut, TextureFormat.RGBA32, false);
            doku.wrapMode = TextureWrapMode.Clamp;
            doku.filterMode = FilterMode.Bilinear;
            var pikseller = new Color32[boyut * boyut];
            float yari = (boyut - 1) * 0.5f;
            for (int y = 0; y < boyut; y++)
            for (int x = 0; x < boyut; x++)
            {
                float dx = (x - yari) / yari, dy = (y - yari) / yari;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                pikseller[y * boyut + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
            }
            doku.SetPixels32(pikseller);
            doku.Apply(false, true);
            return doku;
        }

        private static IEnumerator Belirt(Graphic g, float sure)
        {
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / sure);
                Saydamlik(g, t * t * (3f - 2f * t));
                yield return null;
            }
        }

        private static IEnumerator Bekle(float sure)
        {
            if (sure > 0f) yield return new WaitForSecondsRealtime(sure);
        }

        private Text ImzaYazisi(Transform parent, float gorselYari)
        {
            var go = new GameObject("Imza", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = VelumFont.Get();
            t.fontSize = _imzaBoyut;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = _imza == "a Emirhan Toprak Game" ? Velum.UI.Dil.T("END_SIGNATURE") : _imza;
            t.color = _imzaRengi;
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(1800f, _imzaBoyut * 2f);
            r.anchoredPosition = new Vector2(0f, -(gorselYari + _imzaBosluk + _imzaBoyut * 0.5f));
            go.AddComponent<HarfAraligi>().Aralik = _imzaAralik;
            Saydamlik(t, 0f);
            return t;
        }

        private static void Saydamlik(Graphic g, float a)
        {
            Color c = g.color;
            c.a = Mathf.Clamp01(a);
            g.color = c;
        }

        private static void Gerdir(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private IEnumerator Run()
        {
            var fader = ScreenFader.Instance;
            if (fader != null) { fader.FadeOut(); yield return new WaitForSecondsRealtime(fader.DefaultDuration); }

            var canvasGo = new GameObject("GameEndCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1001;
            canvasGo.AddComponent<CanvasScaler>();
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var img = panel.AddComponent<Image>(); img.color = new Color(0.106f, 0.098f, 0.082f, 1f);

            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(panel.transform, false);
            var titleText = titleGo.AddComponent<Text>();
            titleText.font = Velum.UI.VelumFont.Get();
            titleText.fontSize = 84; titleText.alignment = TextAnchor.MiddleCenter; titleText.color = Color.white; titleText.text = _title;
            var tr = (RectTransform)titleGo.transform; tr.anchorMin = new Vector2(0.5f, 0.6f); tr.anchorMax = new Vector2(0.5f, 0.6f); tr.sizeDelta = new Vector2(900f, 120f);

            var creditsGo = new GameObject("Credits", typeof(RectTransform));
            creditsGo.transform.SetParent(panel.transform, false);
            var creditsText = creditsGo.AddComponent<Text>();
            creditsText.font = Velum.UI.VelumFont.Get();
            creditsText.fontSize = 28; creditsText.alignment = TextAnchor.MiddleCenter; creditsText.color = new Color(1f, 0.957f, 0.863f, 1f);
            creditsText.text = string.Join("\n", _credits.ToArray());
            var cr = (RectTransform)creditsGo.transform; cr.anchorMin = new Vector2(0.5f, 0.35f); cr.anchorMax = new Vector2(0.5f, 0.35f); cr.sizeDelta = new Vector2(900f, 200f);

            yield return new WaitForSecondsRealtime(_holdSeconds);

            Destroy(canvasGo);

            var menus = UnityEngine.Object.FindFirstObjectByType<VelumMenus>();
            GamePause.KilitAc();
            if (menus != null)
            {
                GamePause.Pause();
                menus.Push(Velum.UI.MenuScreen.Main);
            }
            _running = false;
        }
    }
}
