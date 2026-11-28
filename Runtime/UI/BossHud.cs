using UnityEngine;
using UnityEngine.UI;
using Velum.Core;
using Velum.Cutscene;
using Velum.World;

namespace Velum.UI
{
    public sealed class BossHud : MonoBehaviour
    {
        private static readonly Color KagitRengi = new Color(0.910f, 0.886f, 0.816f, 1f);
        private static readonly Color Murekkep = new Color(0.055f, 0.039f, 0.071f, 0.95f);
        private static readonly Color Cizgi = new Color(0.910f, 0.886f, 0.816f, 0.38f);
        private static readonly Color Mor = new Color(0.447f, 0.176f, 0.620f, 1f);
        private static readonly Color Kan = new Color(0.702f, 0.071f, 0.110f, 1f);

        private const float HalkaBoyu = 20f;
        private const float MurekkepBoyu = 16f;
        private const float DolguBoyu = 10.5f;
        private const float MaxAralik = 34f;
        private const float MaxSeritGenislik = 520f;
        private const float FlasSuresi = 0.45f;
        private const float GirisSuresi = 0.7f;
        private const float CikisSuresi = 0.9f;
        private const float SatirY = -64f;
        private const float AdY = -22f;

        private static BossHud _ornek;

        private CanvasGroup _grup;
        private RectTransform _kok;
        private RectTransform _seritKok;
        private RectTransform _solCizgi;
        private RectTransform _sagCizgi;
        private RectTransform _altCizgi;
        private Text _ad;
        private RectTransform[] _elmas = new RectTransform[0];
        private Image[] _halka = new Image[0];
        private Image[] _dolgu = new Image[0];
        private SmokeMaster _master;
        private int _sonKalan = -1;
        private int _flasUst;
        private float _flas;
        private float _gorunum;
        private Vector2 _kokTaban;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            if (_ornek != null) return;
            var go = new GameObject("BossHud");
            DontDestroyOnLoad(go);
            go.AddComponent<BossHud>();
        }

        public static void Baglan(SmokeMaster master)
        {
            if (master == null) return;
            if (_ornek == null) Baslat();
            if (_ornek == null) return;
            _ornek._master = master;
            _ornek._sonKalan = -1;
            _ornek._flas = 0f;
            _ornek.ElmaslariKur(master.Settings.hitsToKill);
        }

        public static void Birak(SmokeMaster master)
        {
            if (_ornek != null && _ornek._master == master) _ornek._master = null;
        }

        private void Awake()
        {
            _ornek = this;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 48;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _grup = gameObject.AddComponent<CanvasGroup>();
            _grup.alpha = 0f;
            _grup.blocksRaycasts = false;
            _grup.interactable = false;

            _kokTaban = new Vector2(0f, -44f);
            var kokGo = new GameObject("Kok", typeof(RectTransform));
            kokGo.transform.SetParent(transform, false);
            _kok = kokGo.GetComponent<RectTransform>();
            _kok.anchorMin = _kok.anchorMax = new Vector2(0.5f, 1f);
            _kok.pivot = new Vector2(0.5f, 1f);
            _kok.sizeDelta = new Vector2(900f, 100f);
            _kok.anchoredPosition = _kokTaban;

            var adGo = new GameObject("Ad", typeof(RectTransform), typeof(Text), typeof(Shadow));
            adGo.transform.SetParent(_kok, false);
            var adRt = adGo.GetComponent<RectTransform>();
            adRt.anchorMin = adRt.anchorMax = new Vector2(0.5f, 1f);
            adRt.pivot = new Vector2(0.5f, 0.5f);
            adRt.sizeDelta = new Vector2(700f, 44f);
            adRt.anchoredPosition = new Vector2(0f, AdY);
            _ad = adGo.GetComponent<Text>();
            _ad.font = VelumFont.Get();
            _ad.fontSize = 30;
            _ad.fontStyle = FontStyle.Bold;
            _ad.alignment = TextAnchor.MiddleCenter;
            _ad.horizontalOverflow = HorizontalWrapMode.Overflow;
            _ad.verticalOverflow = VerticalWrapMode.Overflow;
            _ad.raycastTarget = false;
            _ad.color = KagitRengi;
            var golge = adGo.GetComponent<Shadow>();
            golge.effectColor = new Color(0f, 0f, 0f, 0.9f);
            golge.effectDistance = new Vector2(2f, -2f);

            _solCizgi = YanCizgi("SolCizgi", -1f);
            _sagCizgi = YanCizgi("SagCizgi", 1f);
            AdiYaz();
        }

        private void OnEnable() => Dil.Degisti += AdiYaz;

        private void OnDisable() => Dil.Degisti -= AdiYaz;

        private void OnDestroy()
        {
            if (_ornek == this) _ornek = null;
        }

        private RectTransform YanCizgi(string ad, float yon)
        {
            var go = new GameObject(ad, typeof(RectTransform));
            go.transform.SetParent(_kok, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1f, 1f);

            var cizgi = Yap("Cizgi", rt, new Vector2(190f, 2f), Cizgi, new Vector2(yon * 95f, 0f), 0f);
            cizgi.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Yap("Uc", rt, new Vector2(9f, 9f), KagitRengi, Vector2.zero, 45f);
            return rt;
        }

        private void AdiYaz()
        {
            if (_ad == null) return;
            _ad.text = Dil.T("BOSS_ADI");
            float yari = _ad.preferredWidth * 0.5f + 26f;
            if (_solCizgi != null) _solCizgi.anchoredPosition = new Vector2(-yari, AdY);
            if (_sagCizgi != null) _sagCizgi.anchoredPosition = new Vector2(yari, AdY);
        }

        private static Image Yap(string ad, Transform ebeveyn, Vector2 boyut, Color renk, Vector2 pos, float aci)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(ebeveyn, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = boyut;
            rt.anchoredPosition = pos;
            rt.localEulerAngles = new Vector3(0f, 0f, aci);
            var img = go.GetComponent<Image>();
            img.color = renk;
            img.raycastTarget = false;
            return img;
        }

        private void ElmaslariKur(int adet)
        {
            adet = Mathf.Max(1, adet);
            if (_elmas.Length == adet && _seritKok != null) return;

            if (_seritKok != null)
            {
                _seritKok.name = "SeritEski";
                Destroy(_seritKok.gameObject);
            }

            var seritGo = new GameObject("Serit", typeof(RectTransform));
            seritGo.transform.SetParent(_kok, false);
            _seritKok = seritGo.GetComponent<RectTransform>();
            _seritKok.anchorMin = _seritKok.anchorMax = new Vector2(0.5f, 1f);
            _seritKok.pivot = new Vector2(0.5f, 0.5f);
            _seritKok.sizeDelta = new Vector2(1f, 1f);
            _seritKok.anchoredPosition = new Vector2(0f, SatirY);

            float aralik = adet > 1 ? Mathf.Min(MaxAralik, MaxSeritGenislik / (adet - 1)) : 0f;
            float genislik = aralik * (adet - 1);

            var alt = Yap("Bag", _seritKok, new Vector2(genislik + 90f, 2f), Cizgi, Vector2.zero, 0f);
            _altCizgi = alt.rectTransform;

            _elmas = new RectTransform[adet];
            _halka = new Image[adet];
            _dolgu = new Image[adet];
            for (int i = 0; i < adet; i++)
            {
                var kapGo = new GameObject("Elmas" + i, typeof(RectTransform));
                kapGo.transform.SetParent(_seritKok, false);
                var kap = kapGo.GetComponent<RectTransform>();
                kap.anchorMin = kap.anchorMax = new Vector2(0.5f, 1f);
                kap.pivot = new Vector2(0.5f, 0.5f);
                kap.sizeDelta = new Vector2(1f, 1f);
                kap.anchoredPosition = new Vector2(-genislik * 0.5f + i * aralik, 0f);

                _halka[i] = Yap("Halka", kap, new Vector2(HalkaBoyu, HalkaBoyu), KagitRengi, Vector2.zero, 45f);
                Yap("Murekkep", kap, new Vector2(MurekkepBoyu, MurekkepBoyu), Murekkep, Vector2.zero, 45f);
                _dolgu[i] = Yap("Dolgu", kap, new Vector2(DolguBoyu, DolguBoyu), Mor, Vector2.zero, 45f);
                _elmas[i] = kap;
            }
        }

        private static float Titre(int i, int kare)
        {
            return Mathf.Repeat(Mathf.Sin(i * 12.9898f + kare * 78.233f) * 43758.5453f, 1f) * 2f - 1f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            bool izleniyor = _master != null && _master.isActiveAndEnabled;
            bool gizli = GamePause.IsPaused || GamePause.Kilitli || CutsceneState.IsPlaying
                         || (izleniyor && _master.SinematikBekle)
                         || (VelumMenus.Aktif != null && VelumMenus.Aktif.IsOpen);
            float hedef = izleniyor && !gizli ? 1f : 0f;
            _gorunum = Mathf.MoveTowards(_gorunum, hedef, dt / (hedef > _gorunum ? GirisSuresi : CikisSuresi));
            _grup.alpha = Mathf.Clamp01(_gorunum * 1.6f);
            if (_gorunum <= 0.001f || _elmas.Length == 0) return;

            int kalan = izleniyor ? _master.KalanCan : 0;
            if (izleniyor)
            {
                if (_sonKalan >= 0 && kalan < _sonKalan)
                {
                    _flasUst = _sonKalan;
                    _flas = FlasSuresi;
                    _kok.anchoredPosition = _kokTaban + new Vector2(0f, -4f);
                }
                _sonKalan = kalan;
            }
            else kalan = Mathf.Max(0, _sonKalan);

            if (_flas > 0f) _flas -= dt;
            else _kok.anchoredPosition = Vector2.MoveTowards(_kok.anchoredPosition, _kokTaban, 40f * dt);

            float acilis = _gorunum * _gorunum * (3f - 2f * _gorunum);
            _solCizgi.localScale = new Vector3(acilis, 1f, 1f);
            _sagCizgi.localScale = new Vector3(acilis, 1f, 1f);
            _altCizgi.localScale = new Vector3(acilis, 1f, 1f);

            int kare = Mathf.FloorToInt(Time.unscaledTime * 12f);
            bool flasAcik = _flas > 0f && Mathf.FloorToInt(_flas * 12f) % 2 == 0;
            bool kritik = kalan > 0 && kalan <= 2;
            bool nabiz = kritik && kare % 6 < 3;
            int n = _elmas.Length;
            for (int i = 0; i < n; i++)
            {
                float pop = Mathf.Clamp01(_gorunum * 1.8f - i * 0.07f);
                bool canli = i < kalan;
                bool yeniKayip = _flas > 0f && i >= kalan && i < _flasUst;

                Color dolgu = Color.Lerp(Mor, Kan, n > 1 ? i / (float)(n - 1) : 1f);
                if (canli && kritik) dolgu = nabiz ? Color.Lerp(Kan, KagitRengi, 0.25f) : Kan;
                bool dolguVar = canli || (yeniKayip && flasAcik);
                if (yeniKayip && flasAcik) dolgu = KagitRengi;
                _dolgu[i].enabled = dolguVar;
                _dolgu[i].color = dolgu;

                Color halka = KagitRengi;
                if (!canli) halka.a = yeniKayip && flasAcik ? 1f : 0.22f;
                _halka[i].color = halka;

                float olcek = pop * (canli && kritik && nabiz ? 1.12f : 1f);
                _elmas[i].localScale = new Vector3(olcek, olcek, 1f);
                _elmas[i].localEulerAngles = new Vector3(0f, 0f, canli ? Titre(i, kare) * 3.5f : 0f);
            }
        }
    }
}
