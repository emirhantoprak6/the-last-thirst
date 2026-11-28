using UnityEngine;
using UnityEngine.UI;
using Velum.Core;
using Velum.Cutscene;
using Velum.Player;

namespace Velum.UI
{
    public sealed class KureHud : MonoBehaviour
    {
        private static readonly Color Cekirdek = new Color(1f, 0.9569f, 0.8627f, 1f);
        private static readonly Color Govde = new Color(0.5529f, 0.7137f, 0.2980f, 1f);
        private static readonly Color Kenar = new Color(0.1804f, 0.4157f, 0.2431f, 1f);
        private const float PopSuresi = 0.35f;
        private const float BobPeriyodu = 2.4f;

        private CanvasGroup _grup;
        private RectTransform _kok;
        private RectTransform _orb;
        private Image _orbResim;
        private Image _hale;
        private Image[] _noktalar;

        private OrbCaster _caster;
        private float _casterArama;
        private float _pop;
        private int _sonSparks = -1;
        private int _sonHediye = -1;
        private Vector2 _kokTaban;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            var go = new GameObject("KureHud");
            DontDestroyOnLoad(go);
            go.AddComponent<KureHud>();
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _grup = gameObject.AddComponent<CanvasGroup>();
            _grup.alpha = 0f;
            _grup.blocksRaycasts = false;
            _grup.interactable = false;

            _kokTaban = new Vector2(-96f, 106f);
            var kokGo = new GameObject("Kok", typeof(RectTransform));
            kokGo.transform.SetParent(transform, false);
            _kok = kokGo.GetComponent<RectTransform>();
            _kok.anchorMin = _kok.anchorMax = new Vector2(1f, 0f);
            _kok.pivot = new Vector2(0.5f, 0.5f);
            _kok.sizeDelta = new Vector2(80f, 100f);
            _kok.anchoredPosition = _kokTaban;

            Sprite kure = KureDokusu();
            Sprite hale = HaleDokusu();

            _hale = Resim("Hale", hale, new Vector2(100f, 100f), new Vector2(0f, 16f));
            _hale.color = new Color(Govde.r, Govde.g, Govde.b, 0.22f);
            _orb = Resim("Kure", kure, new Vector2(64f, 64f), new Vector2(0f, 16f)).rectTransform;
            _orbResim = _orb.GetComponent<Image>();

            _noktalar = new Image[3];
            for (int i = 0; i < _noktalar.Length; i++)
            {
                Image nokta = Resim("Nokta" + i, kure, new Vector2(7f, 7f), new Vector2((i - 1) * 14f, -30f));
                nokta.color = new Color(Govde.r, Govde.g, Govde.b, 0.18f);
                _noktalar[i] = nokta;
            }
        }

        private Image Resim(string ad, Sprite sprite, Vector2 boy, Vector2 konum)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_kok, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = boy;
            rt.anchoredPosition = konum;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_caster == null)
            {
                _casterArama -= dt;
                if (_casterArama <= 0f)
                {
                    _casterArama = 1f;
                    Transform p = PlayerLocator.Transform;
                    if (p != null) p.TryGetComponent(out _caster);
                }
            }

            bool casterVar = _caster != null;
            int sparks = casterVar ? _caster.Sparks : 0;

            if (casterVar && _sonSparks < 0)
            {
                _sonSparks = sparks;
                _sonHediye = _caster.HediyeSayaci;
            }

            if (casterVar)
            {
                if (sparks > _sonSparks || _caster.HediyeSayaci != _sonHediye) _pop = PopSuresi;
                _sonSparks = sparks;
                _sonHediye = _caster.HediyeSayaci;
            }
            else
            {
                _sonSparks = -1;
                _sonHediye = -1;
            }

            bool gorunur = casterVar && sparks > 0 && !GamePause.IsPaused && !GamePause.Kilitli
                           && !CutsceneState.IsPlaying && (VelumMenus.Aktif == null || !VelumMenus.Aktif.IsOpen);
            float alfaHedef = gorunur ? 1f : 0f;
            float alfaSure = sparks <= 0 ? 0.3f : 0.15f;
            _grup.alpha = Mathf.MoveTowards(_grup.alpha, alfaHedef, dt / alfaSure);
            if (_grup.alpha <= 0.001f) return;

            float t = Time.unscaledTime;
            _kok.anchoredPosition = _kokTaban + Vector2.up * (Mathf.Sin(t * Mathf.PI * 2f / BobPeriyodu) * 3f);

            _pop = Mathf.Max(0f, _pop - dt);
            float popK = 1f - _pop / PopSuresi;
            float popOlcek = 1f + 0.18f * Mathf.Sin(Mathf.Clamp01(popK) * Mathf.PI);
            _orb.localScale = Vector3.one * popOlcek;

            float nabiz = 0.5f + 0.5f * Mathf.Sin(t * 1.7f);
            _hale.color = new Color(Govde.r, Govde.g, Govde.b, 0.12f + 0.14f * nabiz);
            _hale.rectTransform.localScale = Vector3.one * (1f + 0.05f * nabiz);

            _orbResim.color = Color.white;
            for (int i = 0; i < _noktalar.Length; i++)
            {
                bool dolu = i < sparks;
                _noktalar[i].color = dolu
                    ? new Color(Govde.r, Govde.g, Govde.b, 0.95f)
                    : new Color(Govde.r, Govde.g, Govde.b, 0.18f);
                _noktalar[i].gameObject.SetActive(i < Mathf.Max(sparks, 1));
            }
        }

        private static Sprite KureDokusu()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "KureHudKure"
            };
            var px = new Color32[n * n];
            const float merkez = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - merkez, y - merkez).magnitude / (merkez - 0.5f);
                    Color c;
                    if (d <= 0.35f) c = Color.Lerp(Cekirdek, Govde, Mathf.Clamp01(d / 0.35f));
                    else if (d <= 0.82f) c = Color.Lerp(Govde, Kenar, Mathf.Clamp01((d - 0.35f) / 0.47f));
                    else c = Kenar;
                    float a = d <= 0.92f ? 1f : Mathf.Clamp01(1f - (d - 0.92f) / 0.08f);
                    c.a = a;
                    px[y * n + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite HaleDokusu()
        {
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "KureHudHale"
            };
            var px = new Color32[n * n];
            const float merkez = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - merkez, y - merkez).magnitude / merkez;
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2.2f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
