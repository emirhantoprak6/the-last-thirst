using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using Velum.Audio;
using Velum.Core;
using Velum.World;

namespace Velum.Cutscene
{
    public class BossGirisSinematik : OyunIciSinematik
    {
        private const int OynadiBayrak = 0x0B055C51;

        private const string OyuncuBakisKamerasi = "Kam_Boss_1_VarOlus (2)";

        [Header("Efendi")]
        [Tooltip("Efendi (SmokeMaster).")]
        [SerializeField] private SmokeMaster _efendi;
        [Tooltip("Efendi'nin arena ortasında zeminden yüksekliği (m).")]
        [SerializeField] private float _ustYukseklik = 2.2f;

        [Header("Süreler (sn)")]
        [Tooltip("Giriş sinematiğinin toplam süresi (sn). 'bossfight' müziği buna göre kurgulandı (58 sn). " +
                 "Yükselme + duruş + çıkış bu süreyi kapsar; duruş gerekirse uzar. 0 = aşağıdaki süreler aynen.")]
        [SerializeField, Min(0f)] private float _toplamSure = 58f;
        [Tooltip("Efendi'nin yerden yükselme süresi (sn).")]
        [SerializeField, Min(0.5f)] private float _yukselmeSuresi = 30f;
        [Tooltip("Başlangıçta yerin ne kadar altında / ne kadar yükselir (m).")]
        [SerializeField, Min(0f)] private float _yukselmeMesafesi = 2.5f;
        [Tooltip("Yükseldikten sonra tepede duruş (kameralar: Efendi gözü + yandan geniş çekim). Toplam süre yetmezse uzar.")]
        [SerializeField, Min(0f)] private float _duraklamaSure = 7f;
        [Tooltip("Son: vuruş sesi, sonra oyun başlar.")]
        [SerializeField, Min(0f)] private float _cikisSure = 2f;

        [Header("Efendi gözleri (yalnız bu sinematik)")]
        [Tooltip("Efendi yerden yükselirken 3 göz bu kadar saniye görünmez (sn).")]
        [SerializeField, Min(0f)] private float _gozGecikmeSuresi = 5f;
        [Tooltip("Gecikmeden sonra gözlerin belirme süresi (sn).")]
        [SerializeField, Min(0.01f)] private float _gozBelirmeSuresi = 1.5f;

        [Header("Kam_Boss_1_VarOlus (2) — sabit kadraj")]
        [Tooltip("Kameranın karakterin önündeki uzaklığı (m).")]
        [SerializeField, Min(1.2f)] private float _kameraMesafe = 3f;
        [Tooltip("Kameranın baktığı nokta: karakter ayağından yukarısı (m). Karakter bu noktada ekran ortasındadır.")]
        [SerializeField, Min(0f)] private float _kameraHedefYuksekligi = 1f;

        [Header("Karakter")]
        [Tooltip("Sinematik bitince karakterin yakalanmaz kaldığı süre (sn).")]
        [SerializeField, Min(0f)] private float _korumaSure = 4f;

        [Header("Sesler (Audio/Oyun)")]
        [Tooltip("Girişte yerin altından gelen uğultu (döngü).")]
        [SerializeField] private AudioClip _sesUyku;
        [Tooltip("Var oluşta duman nefesi (döngü).")]
        [SerializeField] private AudioClip _sesNefes;
        [Tooltip("Çıkışta arayan Efendi (döngü).")]
        [SerializeField] private AudioClip _sesAriyor;
        [Tooltip("Var oluş başı: uyanış (tek).")]
        [SerializeField] private AudioClip _sesUyanir;
        [Tooltip("Var oluş ortası: kabarma (tek).")]
        [SerializeField] private AudioClip _sesKabarma;
        [Tooltip("Tepeye varış: gördü (tek).")]
        [SerializeField] private AudioClip _sesGordu;
        [Tooltip("Son: kovalama başlar vuruşu (tek).")]
        [SerializeField] private AudioClip _sesKovalama;
        [SerializeField, Range(0f, 1f)] private float _sesSeviye = 0.9f;

        private LoopVoice _dongu1;
        private LoopVoice _dongu2;
        private SfxVoices _tekSes;
        private float _hedef1, _hedef2;
        private AudioClip _klip1, _klip2;
        private Vector3 _merkez;
        private bool _merkezVar;
        private CinemachineCamera _oyuncuKamerasi;
        private ChaserSmokeVFX _gozVfx;

        protected override void Awake()
        {
            base.Awake();
            BossKamerasiniSabitle();
            _dongu1 = new LoopVoice(transform, "BossGiris_Dongu1", 0f);
            _dongu2 = new LoopVoice(transform, "BossGiris_Dongu2", 0f);
            _tekSes = new SfxVoices(transform, "BossGiris_Tek", 3);
        }

        private void BossKamerasiniSabitle()
        {
            CinemachineCamera[] kameralar = GetComponentsInChildren<CinemachineCamera>(true);
            for (int i = 0; i < kameralar.Length; i++)
            {
                CinemachineCamera kamera = kameralar[i];
                if (kamera == null || kamera.name != OyuncuBakisKamerasi) continue;

                _oyuncuKamerasi = kamera;
                kamera.Follow = null;
                kamera.LookAt = null;
                foreach (CinemachineComponentBase parca in kamera.GetComponents<CinemachineComponentBase>())
                    parca.enabled = false;
                return;
            }
        }

        private void KameraYerlestir(Transform oyuncu)
        {
            if (_oyuncuKamerasi == null) return;
            Vector3 hedef = oyuncu.position + Vector3.up * _kameraHedefYuksekligi;
            Vector3 yon = oyuncu.forward;
            yon.y = 0f;
            yon = yon.sqrMagnitude > 0.0001f ? yon.normalized : Vector3.forward;

            float mesafe = _kameraMesafe;
            if (Physics.Raycast(hedef, yon, out RaycastHit isabet, mesafe + 0.3f, ~0, QueryTriggerInteraction.Ignore)
                && !isabet.transform.IsChildOf(oyuncu))
                mesafe = Mathf.Max(1.2f, isabet.distance - 0.3f);

            Vector3 konum = hedef + yon * mesafe;
            _oyuncuKamerasi.transform.SetPositionAndRotation(konum, Quaternion.LookRotation(hedef - konum, Vector3.up));
        }

        public void Baslat(Vector3 merkez)
        {
            if (WorldState.IsSet(OynadiBayrak))
            {
                if (_efendi != null && _efendi.SinematikBekle)
                {
                    Checkpoint.GrantInvulnerability(_korumaSure);
                    _efendi.UyanUzaktan(_korumaSure);
                }
                return;
            }
            _merkez = merkez;
            _merkezVar = true;
            if (_efendi != null) _efendi.SinematikBekle = true;
            Tetikle();
            if (Oynuyor) WorldState.Set(OynadiBayrak, WorldFlag.FlagKind.Story);
            else if (_efendi != null) _efendi.SinematikBekle = false;
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            float mix = AudioVolumes.Sfx * AudioVolumes.Master;
            _dongu1.Tick(_klip1, _hedef1, _sesSeviye, mix, 3f, 1.5f, dt);
            _dongu2.Tick(_klip2, _hedef2, _sesSeviye, mix, 4f, 1.5f, dt);
        }

        protected override IEnumerator Akis()
        {
            if (_efendi == null || Oyuncu == null) yield break;
            Transform oyuncu = Oyuncu.transform;
            if (!_merkezVar) _merkez = _efendi.transform.position;

            float zemin = ZeminY(_merkez, oyuncu.position.y);
            Vector3 orta = new Vector3(_merkez.x, zemin, _merkez.z);
            Vector3 ustNokta = orta + Vector3.up * _ustYukseklik;

            float yukselmeSure = Mathf.Max(0.5f, _yukselmeSuresi);
            float duraklamaSure = Mathf.Max(_duraklamaSure, _toplamSure - _cikisSure - yukselmeSure);

            Vector3 ileri = Vector3.ProjectOnPlane(orta - oyuncu.position, Vector3.up);
            if (ileri.sqrMagnitude < 1f) ileri = oyuncu.forward;
            ileri.y = 0f;
            oyuncu.rotation = Quaternion.LookRotation(ileri.normalized, Vector3.up);
            KameraYerlestir(oyuncu);

            _gozVfx = _efendi.GetComponent<ChaserSmokeVFX>();
            if (_gozVfx != null) _gozVfx.SetEyeOverride(0f);

            Vector3 baslangic = ustNokta - Vector3.up * Mathf.Max(0f, _yukselmeMesafesi);
            _efendi.SinematikYogunluk = 0f;
            _efendi.transform.SetPositionAndRotation(baslangic, YuzunuDon(baslangic, oyuncu.position));
            _klip1 = _sesUyku; _hedef1 = 0.55f;
            _klip2 = _sesNefes; _hedef2 = 0.25f;
            TekCal(_sesUyanir, 1f);
            bool kabardi = false;
            float t = 0f;
            while (t < yukselmeSure)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / yukselmeSure);
                float egri = Mathf.SmoothStep(0f, 1f, k);
                Vector3 ep = Vector3.Lerp(baslangic, ustNokta, egri);
                ep.y += Mathf.Sin(t * 1.3f) * 0.1f * egri;
                _efendi.transform.SetPositionAndRotation(ep, YuzunuDon(ep, oyuncu.position));
                _efendi.SinematikYogunluk = Mathf.Lerp(0f, 1.8f, egri);
                if (_gozVfx != null) _gozVfx.SetEyeOverride(Mathf.Clamp01((t - _gozGecikmeSuresi) / _gozBelirmeSuresi));
                _hedef1 = Mathf.Lerp(0.55f, 0.85f, egri);
                _hedef2 = Mathf.Lerp(0.25f, 0.9f, egri);
                if (!kabardi && k > 0.55f) { kabardi = true; TekCal(_sesKabarma, 0.9f); }
                yield return null;
            }

            TekCal(_sesGordu, 1f);
            DumanPatlat();
            _klip1 = _sesAriyor; _hedef1 = 0.8f;
            t = 0f;
            while (t < duraklamaSure)
            {
                t += Time.deltaTime;
                float k = duraklamaSure > 0f ? t / duraklamaSure : 1f;
                Vector3 ep = ustNokta + Vector3.up * (Mathf.Sin(t * 1.3f) * 0.12f);
                _efendi.transform.SetPositionAndRotation(ep, YuzunuDon(ep, oyuncu.position));
                _efendi.SinematikYogunluk = Mathf.Lerp(1.8f, 1.3f, k);
                yield return null;
            }

            TekCal(_sesKovalama, 1f);
            Vector3 sonPoz = _efendi.transform.position;
            t = 0f;
            while (t < _cikisSure)
            {
                t += Time.deltaTime;
                _efendi.transform.rotation = YuzunuDon(sonPoz, oyuncu.position);
                yield return null;
            }

            Kapat();
            GozleriSerbestBirak();
            Checkpoint.GrantInvulnerability(_korumaSure);
            _efendi.UyanUzaktan(_korumaSure);
        }

        protected override void MuzikBaslat(AudioClip klip, float ses, float fadeIn)
            => MusicDirector.CuePersistent(klip, ses, fadeIn, 1f, false);

        protected override bool BitinceMuzikSonsun => false;

        protected override bool HizlandirmaIzinli => false;

        protected override void Bitti()
        {
            Kapat();
            GozleriSerbestBirak();
            if (_efendi != null && _efendi.SinematikBekle) _efendi.UyanUzaktan();
        }

        protected override void OnDisable()
        {
            if (_efendi != null) _efendi.SinematikBekle = false;
            GozleriSerbestBirak();
            base.OnDisable();
        }

        private void GozleriSerbestBirak()
        {
            if (_gozVfx != null) _gozVfx.SetEyeOverride(1f);
        }

        protected override bool OnizlemeKonumu(out Vector3 konum, out Quaternion yon)
        {
            foreach (var arena in FindObjectsByType<BossArena>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (arena.GirisSinematik != this || arena.ArenaTetik == null) continue;
                Transform tr = arena.ArenaTetik.transform;
                Bounds b = arena.ArenaTetik.bounds;
                float yari = arena.ArenaTetik.size.z * 0.5f * Mathf.Abs(tr.lossyScale.z) * 0.8f;
                konum = Zemin(b.center - tr.forward * yari);
                Vector3 bak = Vector3.ProjectOnPlane(b.center - konum, Vector3.up);
                yon = bak.sqrMagnitude > 0.01f ? Quaternion.LookRotation(bak, Vector3.up) : tr.rotation;
                return true;
            }
            return base.OnizlemeKonumu(out konum, out yon);
        }

        private void Kapat()
        {
            _hedef1 = 0f;
            _hedef2 = 0f;
        }

        private void DumanPatlat()
        {
            if (_efendi.TryGetComponent(out ChaserSmokeVFX vfx)) vfx.Burst(40);
        }

        private void TekCal(AudioClip klip, float ses)
        {
            if (klip != null) _tekSes.Play(klip, ses * _sesSeviye);
        }

        private static Quaternion YuzunuDon(Vector3 kimden, Vector3 kime)
        {
            Vector3 d = kime - kimden;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d, Vector3.up) : Quaternion.identity;
        }

        private static float ZeminY(Vector3 p, float yedek)
        {
            if (Physics.Raycast(p + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return yedek;
        }
    }
}
