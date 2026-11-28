using UnityEngine;
using UnityEngine.UI;
using Velum.Core;
using Velum.Cutscene;
using Velum.World;

namespace Velum.UI
{
    public sealed class DinlemeIsaretleri : MonoBehaviour
    {
        private const int HavuzBoyu = 12;
        private const float TabanBoy = 22f;
        private const float KenarPayi = 0.04f;

        private static readonly Color EfendiRengi = new Color(0.557f, 0.310f, 0.839f, 1f);
        private static readonly Color DigerRenk = new Color(0.910f, 0.886f, 0.816f, 1f);

        [Tooltip("İşaretlerin göründüğü en uzak mesafe (m).")]
        [SerializeField] private float _menzil = 50f;
        [Tooltip("İşaretin belirme/kaybolma süresi (s).")]
        [SerializeField, Min(0.01f)] private float _fadeSuresi = 0.15f;
        [Tooltip("Uzak hedeflerde işaretin küçülme oranı (1 = hiç küçülmez).")]
        [SerializeField, Range(0.1f, 1f)] private float _uzakKucultme = 0.7f;

        private Image[] _isaretler;
        private RectTransform[] _kareler;
        private float _gorunum;
        private float _kameraArama;
        private Camera _kamera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            var go = new GameObject("DinlemeIsaretleri");
            DontDestroyOnLoad(go);
            go.AddComponent<DinlemeIsaretleri>();
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite doku = IsaretDokusu();
            _isaretler = new Image[HavuzBoyu];
            _kareler = new RectTransform[HavuzBoyu];
            for (int i = 0; i < HavuzBoyu; i++)
            {
                var go = new GameObject("Isaret" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                var img = go.GetComponent<Image>();
                img.sprite = doku;
                img.raycastTarget = false;
                img.enabled = false;
                _isaretler[i] = img;
                _kareler[i] = rt;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool goster = PlayerSense.ListenHeld && !GamePause.IsPaused && !CutsceneState.IsPlaying
                          && (VelumMenus.Aktif == null || !VelumMenus.Aktif.IsOpen);
            _gorunum = Mathf.MoveTowards(_gorunum, goster ? 1f : 0f, dt / _fadeSuresi);

            if (_gorunum <= 0.001f)
            {
                Gizle(0);
                return;
            }

            if (_kamera == null)
            {
                _kameraArama -= dt;
                if (_kameraArama <= 0f)
                {
                    _kameraArama = 0.5f;
                    _kamera = Camera.main;
                }
            }
            if (_kamera == null)
            {
                Gizle(0);
                return;
            }

            Vector3 kameraPos = _kamera.transform.position;
            int kullanilan = 0;
            for (int i = 0; i < OrbTargets.Count && kullanilan < HavuzBoyu; i++)
            {
                IOrbTarget hedef = OrbTargets.Get(i);
                if (hedef == null || !hedef.OrbTargetable) continue;
                Vector3 p = hedef.OrbPosition;
                float mesafe = Vector3.Distance(kameraPos, p);
                if (mesafe > _menzil) continue;

                Vector3 vp = _kamera.WorldToViewportPoint(p);
                if (vp.z < 0f)
                {
                    vp.x = 1f - vp.x;
                    vp.y = 1f - vp.y;
                }
                vp.x = Mathf.Clamp(vp.x, KenarPayi, 1f - KenarPayi);
                vp.y = Mathf.Clamp(vp.y, KenarPayi, 1f - KenarPayi);

                float k = Mathf.Lerp(1f, _uzakKucultme, Mathf.Clamp01(mesafe / Mathf.Max(1f, _menzil)));
                float nabiz = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f + kullanilan * 0.7f);
                _kareler[kullanilan].anchoredPosition = new Vector2((vp.x - 0.5f) * 1920f, (vp.y - 0.5f) * 1080f);
                _kareler[kullanilan].sizeDelta = Vector2.one * (TabanBoy * k * nabiz);

                Color renk = hedef is SmokeMaster ? EfendiRengi : DigerRenk;
                renk.a = _gorunum;
                _isaretler[kullanilan].color = renk;
                _isaretler[kullanilan].enabled = true;
                kullanilan++;
            }
            Gizle(kullanilan);
        }

        private void Gizle(int baslangic)
        {
            for (int i = baslangic; i < HavuzBoyu; i++)
                if (_isaretler[i].enabled) _isaretler[i].enabled = false;
        }

        private static Sprite IsaretDokusu()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "DinlemeIsareti"
            };
            var pikseller = new Color32[n * n];
            const float merkez = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - merkez, y - merkez).magnitude;
                    float a = 0f;
                    if (d <= 3.2f) a = 1f;
                    else if (d <= 4.8f) a = 1f - (d - 3.2f) / 1.6f;

                    if (d >= 9.5f && d <= 12.5f)
                    {
                        float halka = 1f - Mathf.Abs(d - 11f) / 1.5f;
                        if (halka > a) a = halka;
                    }
                    if (d > 14f) a = 0f;
                    pikseller[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(pikseller);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
