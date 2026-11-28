using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Velum.Audio;
using Velum.CameraControl;
using Velum.Core;
using Velum.Player;
using Velum.Rendering;
using Velum.World;

namespace Velum.Cutscene
{
    public abstract class OyunIciSinematik : MonoBehaviour
    {
        [Serializable]
        public struct KameraAdimi
        {
            [Tooltip("Bu adımda açılacak Cinemachine kamerası.")]
            public CinemachineCamera kamera;
            [Tooltip("Sinematik başından itibaren bu kameraya geçiş anı (sn).")]
            [Min(0f)] public float baslangic;
        }

        [Header("Genel")]
        [Tooltip("Oturumda yalnız bir kez oynar.")]
        [SerializeField] private bool _birKez = true;
        [Tooltip("Sinematik boyunca üst/alt sinema çerçevesi açılır.")]
        [SerializeField] private bool _sinemaCercevesi = true;
        [Tooltip("Sinematik boyunca anamorfik kenar bulanıklığı çarpanı (1 = oyun değeri). Bitince 1'e döner.")]
        [SerializeField, Min(0f)] private float _anamorfikCarpan = 2f;

        [Header("Kameralar (Emirhan yerleştirir)")]
        [Tooltip("Sırayla açılan kameralar. Boşsa oyun kamerası karakteri izlemeye devam eder.")]
        [SerializeField] private KameraAdimi[] _kameralar = new KameraAdimi[0];
        [Tooltip("Kameralar arası yumuşak geçiş (sn). 0 = çat diye kesme (oyun kamerasına dönüş de kesmedir).")]
        [SerializeField, Min(0f)] private float _kameraGecis = 1.2f;

        [Header("Timeline (opsiyonel)")]
        [Tooltip("Atanırsa kamera sırası bu Timeline'ın Control Track kliplerinden okunur (klip başı = geçiş anı); " +
                 "KameraAdimi listesi yok sayılır. Timeline kendi başına oynatılmaz.")]
        [SerializeField] private PlayableDirector _zamanCizelgesi;

        [Header("Müzik")]
        [Tooltip("Sinematik müziği (boşsa müzik değişmez).")]
        [SerializeField] private AudioClip _muzik;
        [SerializeField, Range(0f, 1f)] private float _muzikSes = 0.8f;
        [SerializeField, Min(0f)] private float _muzikFadeIn = 1.5f;
        [Tooltip("Sinematik bitince müzik söner (açıksa).")]
        [SerializeField] private bool _bitinceMuzikSonsun = true;
        [SerializeField, Min(0f)] private float _muzikFadeOut = 2.5f;

        [Header("Olaylar")]
        [Tooltip("Sinematik bitince çağrılır.")]
        [SerializeField] private UnityEvent _bitince = new UnityEvent();

        private static int _aktif;
        private static int _hizYasakSayaci;
        private bool _oynadi;
        private bool _hizYasagiSayildi;
        private float _baslangicZamani;
        private int _aktifKamera = -1;
        private CinemachineBrain _brain;
        private CinemachineBlendDefinition _eskiHarman;
        private bool _harmanKayitli;
        private bool _timelineKamera;

        protected PlayerController Oyuncu { get; private set; }

        public bool Oynuyor { get; private set; }
        public static bool HerhangiOynuyor => _aktif > 0;

        public static bool HizYasakAktif => _hizYasakSayaci > 0;
        public UnityEvent Bitince => _bitince;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _aktif = 0; _hizYasakSayaci = 0; }

        protected virtual void Awake()
        {
            Oyuncu = FindFirstObjectByType<PlayerController>();
            _brain = FindFirstObjectByType<CinemachineBrain>();
            ZamanCizelgesindenKameralar();
            KameralariKapat();
        }

        protected virtual void Start()
        {
            if (_zamanCizelgesi != null) _zamanCizelgesi.Stop();
        }

        public void Tetikle()
        {
            if (Oynuyor || Oyuncu == null) return;
            if (_birKez && _oynadi) return;
            _oynadi = true;
            StartCoroutine(Calistir());
        }

        protected abstract IEnumerator Akis();

        private IEnumerator Calistir()
        {
            Oynuyor = true;
            _aktif++;
            if (!HizlandirmaIzinli) { _hizYasakSayaci++; _hizYasagiSayildi = true; }
            CutsceneState.Begin();
            _baslangicZamani = Time.time;
            _aktifKamera = -1;
            HarmaniKur();
            Checkpoint.GrantInvulnerability(1f);
            Kilitle();
            if (_sinemaCercevesi) VelumSinematikCerceve.Ac();
            AnamorfikLens.SetBoost(_anamorfikCarpan);
            if (_muzik != null) MuzikBaslat(_muzik, _muzikSes, _muzikFadeIn);

            if (_timelineKamera)
            {
                _zamanCizelgesi.time = 0d;
                _zamanCizelgesi.Play();
            }

            yield return Akis();

            while (_timelineKamera && _zamanCizelgesi != null && _zamanCizelgesi.state == PlayState.Playing)
                yield return null;

            Bitir();
        }

        public void TimelineBitirdi() => Bitir();

        private void Bitir()
        {
            if (!Oynuyor) return;
            Oynuyor = false;
            _aktif = Mathf.Max(0, _aktif - 1);
            if (_hizYasagiSayildi) { _hizYasakSayaci = Mathf.Max(0, _hizYasakSayaci - 1); _hizYasagiSayildi = false; }
            CutsceneState.End();
            if (_timelineKamera && _zamanCizelgesi != null && _zamanCizelgesi.state == PlayState.Playing) _zamanCizelgesi.Stop();
            if (_sinemaCercevesi) VelumSinematikCerceve.Kapat();
            if (_aktif == 0 && !CutscenePlayer.AnyPlaying) AnamorfikLens.SetBoost(1f);
            if (_muzik != null && BitinceMuzikSonsun) MusicDirector.Cue(null, 0f, 0f, _muzikFadeOut, false);
            KameralariKapat(isActiveAndEnabled);
            if (Oyuncu != null)
            {
                Oyuncu.ChangeState(Oyuncu.GroundedStateInstance);
                var director = FindFirstObjectByType<CameraDirector>();
                if (director != null) director.ResnapAfterCutscene();
            }
            Bitti();
            _bitince.Invoke();
        }

        protected virtual void MuzikBaslat(AudioClip klip, float ses, float fadeIn)
            => MusicDirector.Cue(klip, ses, fadeIn, 1f, true);

        protected virtual bool HizlandirmaIzinli => true;

        protected virtual bool BitinceMuzikSonsun => _bitinceMuzikSonsun;

        protected double TimelineZamani => _timelineKamera && _zamanCizelgesi != null ? _zamanCizelgesi.time : -1d;
        protected bool TimelineOynuyor => _timelineKamera && _zamanCizelgesi != null && _zamanCizelgesi.state == PlayState.Playing;
        protected PlayableDirector ZamanCizelgesi => _zamanCizelgesi;

        protected virtual void Bitti() { }

        protected virtual void Update()
        {
            if (!Oynuyor) return;
            Checkpoint.GrantInvulnerability(1f);
            KameraZamanCizelgesi();
        }

        protected virtual void OnDisable()
        {
            if (!Oynuyor) return;
            StopAllCoroutines();
            Bitir();
        }

        protected float GecenSure => Time.time - _baslangicZamani;

        protected void Kilitle()
        {
            if (Oyuncu == null) return;

            if (Oyuncu.Orb != null) Oyuncu.Orb.CancelPalm();
            if (Oyuncu.Input != null) Oyuncu.Input.ClearBufferedPresses();
            Oyuncu.ChangeState(Oyuncu.CinematicLockStateInstance);
        }

        protected IEnumerator Yuru(Vector3 hedef, float hizCarpani, float azamiSure)
        {
            if (Oyuncu == null) yield break;
            CinematicWalkState walk = Oyuncu.CinematicWalkStateInstance;
            walk.Begin(hedef, hizCarpani);
            float t = 0f;
            while (t < azamiSure && !walk.Arrived && Oyuncu.CurrentState == walk)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Kilitle();
        }

        protected void Isinla(Vector3 konum, Quaternion yon)
        {
            if (Oyuncu == null) return;
            Oyuncu.Respawn(konum, yon);
            Kilitle();
        }

        protected IEnumerator Karart(bool kapali, float sure)
        {
            ScreenFader fader = ScreenFader.Instance;
            if (fader == null) yield break;
            bool bitti = false;
            fader.StartFade(kapali ? 1f : 0f, sure, () => bitti = true);
            float t = 0f;
            while (!bitti && t < sure + 1f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        protected IEnumerator HedefeVar(Vector3 hedef, float ilkYuruyus, float sonMesafe, float karartma)
        {
            if (Oyuncu == null) yield break;
            yield return Yuru(hedef, 0.9f, Mathf.Max(30f, ilkYuruyus));
        }

        protected virtual bool OnizlemeKonumu(out Vector3 konum, out Quaternion yon)
        {
            konum = default;
            yon = Quaternion.identity;
            return false;
        }

#if UNITY_EDITOR

        [ContextMenu("Karakteri Sinematik Konumuna Getir (Editör)")]
        public void EditordeKarakteriGetir()
        {
            var oyuncu = FindFirstObjectByType<PlayerController>();
            if (oyuncu == null) { Debug.LogWarning("[Sinematik] Sahnede karakter yok."); return; }
            if (!OnizlemeKonumu(out Vector3 konum, out Quaternion yon))
            {
                Debug.LogWarning($"[Sinematik] {name}: başlangıç konumu bulunamadı (tetik/arena atanmamış).");
                return;
            }
            UnityEditor.Undo.RecordObject(oyuncu.transform, "Karakteri sinematiğe getir");
            oyuncu.transform.SetPositionAndRotation(konum, yon);
            UnityEditor.Selection.activeGameObject = gameObject;
            Debug.Log($"[Sinematik] Karakter {name} başlangıcına getirildi: {konum}.");
        }
#endif

        protected static Vector3 Zemin(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return p;
        }

        private void KameraZamanCizelgesi()
        {
            if (_kameralar == null || _kameralar.Length == 0) return;
            float t = GecenSure;
            int secilen = -1;
            for (int i = 0; i < _kameralar.Length; i++)
                if (_kameralar[i].kamera != null && t >= _kameralar[i].baslangic) secilen = i;
            if (secilen == _aktifKamera) return;

            if (_aktifKamera >= 0 && _kameralar[_aktifKamera].kamera != null) _kameralar[_aktifKamera].kamera.Priority = -100;
            _aktifKamera = secilen;
            if (secilen >= 0) _kameralar[secilen].kamera.Priority = 100;
        }

        private void HarmaniKur()
        {
            if (_brain == null) return;
            if (!_harmanKayitli)
            {
                _eskiHarman = _brain.DefaultBlend;
                _harmanKayitli = true;
            }
            _brain.DefaultBlend = Kesme
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, _kameraGecis);
        }

        protected bool Kesme => _kameraGecis <= 0f;

        private void KameralariKapat(bool gecikmeli = false)
        {
            if (_kameralar != null)
                for (int i = 0; i < _kameralar.Length; i++)
                    if (_kameralar[i].kamera != null) _kameralar[i].kamera.Priority = -100;
            _aktifKamera = -1;
            if (!_harmanKayitli || _brain == null) { _harmanKayitli = false; return; }

            if (gecikmeli && Kesme) { StartCoroutine(HarmaniGeriAl()); return; }
            _brain.DefaultBlend = _eskiHarman;
            _harmanKayitli = false;
        }

        private IEnumerator HarmaniGeriAl()
        {
            yield return null;
            yield return null;
            if (Oynuyor || !_harmanKayitli) yield break;
            if (_brain != null) _brain.DefaultBlend = _eskiHarman;
            _harmanKayitli = false;
        }

        private static bool HasClips(TrackAsset iz)
        {
            foreach (TimelineClip _ in iz.GetClips()) return true;
            return false;
        }

        private void ZamanCizelgesindenKameralar()
        {
            if (_zamanCizelgesi == null || !(_zamanCizelgesi.playableAsset is TimelineAsset zaman)) return;
            _zamanCizelgesi.playOnAwake = false;

            foreach (TrackAsset iz in zaman.GetOutputTracks())
            {
                if (iz.muted || !(iz is CinemachineTrack) || !HasClips(iz)) continue;
                if (_zamanCizelgesi.GetGenericBinding(iz) == null && _brain != null) _zamanCizelgesi.SetGenericBinding(iz, _brain);
                _timelineKamera = true;
            }
            if (_timelineKamera) return;

            var liste = new System.Collections.Generic.List<KameraAdimi>();
            foreach (TrackAsset iz in zaman.GetOutputTracks())
            {
                if (iz.muted || !(iz is ControlTrack)) continue;
                foreach (TimelineClip klip in iz.GetClips())
                {
                    if (!(klip.asset is ControlPlayableAsset kontrol)) continue;
                    GameObject go = kontrol.sourceGameObject.Resolve(_zamanCizelgesi);
                    var kamera = go != null ? go.GetComponent<CinemachineCamera>() : null;
                    if (kamera == null) continue;
                    liste.Add(new KameraAdimi { kamera = kamera, baslangic = (float)klip.start });
                }
            }
            if (liste.Count == 0) return;
            liste.Sort((a, b) => a.baslangic.CompareTo(b.baslangic));

            KameraAdimi ilk = liste[0];
            ilk.baslangic = 0f;
            liste[0] = ilk;
            _kameralar = liste.ToArray();
        }
    }
}
