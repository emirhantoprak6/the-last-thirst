using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Timeline;
using Velum.Audio;
using Velum.Core;
using Velum.Player;
using Velum.World;

namespace Velum.Cutscene
{
    public class FinalSinematik : OyunIciSinematik
    {
        [Tooltip("Karakterin yürüyeceği son nokta (Final_Hedef).")]
        [SerializeField] private Transform _hedef;
        [Tooltip("Efendinin dağılmasını izleme payı (sn).")]
        [SerializeField, Min(0f)] private float _baslamaGecikmesi = 2f;
        [Tooltip("Işınlanmadan önce yürüme süresi (sn).")]
        [SerializeField, Min(0f)] private float _ilkYuruyus = 4f;
        [Tooltip("Işınlanınca hedefin kaç metre gerisinden yürür.")]
        [SerializeField, Min(1f)] private float _sonMesafe = 6f;
        [SerializeField, Min(0.05f)] private float _karartma = 0.8f;
        [Tooltip("Timeline yoksa hedefte durup bakma süresi (sn), sonra bitiş.")]
        [SerializeField, Min(0f)] private float _sonBekleme = 4f;
        [Tooltip("Bitiş: başlık + jenerik + ana menü.")]
        [SerializeField] private GameEndSequence _oyunSonu;

        [Header("Işınlanma (Timeline)")]
        [Tooltip("Timeline'da bu kameranın klibi başladığı anda karakter ışınlanır (Kamera_4).")]
        [SerializeField] private CinemachineCamera _isinlamaKamerasi;
        [Tooltip("Karakterin ışınlanacağı yer ve bakış yönü (karakterburaya).")]
        [SerializeField] private Transform _isinlamaNoktasi;

        [Header("Final süzülme")]
        [Tooltip("Timeline karesi: bu karede karakter zıplayıp pelerinini açarak süzülmeye geçer. " +
                 "Saniye = kare / Timeline fps (CS_Final 60 fps → 4505 ≈ 75.08 sn).")]
        [SerializeField] private int _suzulmeKaresi = 4505;
        [Tooltip("Süzülmenin ineceği hedef (Final_SuzulmeHedefi, şelale kayalarının altı). Boşsa süzülme yok.")]
        [SerializeField] private Transform _suzulmeHedefi;
        [Tooltip("Zıplamanın tepe yüksekliği (m).")]
        [SerializeField, Min(0f)] private float _ziplamaYuksekligi = 1.2f;
        [Tooltip("Süzülme süresi (sn, zıplama hariç). 0 = Timeline sonuna kalan süre (en az 3 sn).")]
        [SerializeField, Min(0f)] private float _suzulmeSuresi = 0f;
        [Tooltip("Süzülmenin azami yatay hızı (m/sn). Hedef bu hızla yetişilemeyecek kadar uzaksa karakter aynı yöne " +
                 "ve eğime süzülür ama hedefe varmadan ekran beyaza döner (dalış gibi görünmesin).")]
        [SerializeField, Min(1f)] private float _azamiSuzulmeHizi = 10f;
        [Tooltip("Süzülmenin azami alçalma eğimi (dikey m / yatay m). Küçük tutulur ki karakter kadrajda kayalığın " +
                 "arkasına hemen inmesin; asıl iniş beyaz ışığın altında sürer.")]
        [SerializeField, Range(0.02f, 1f)] private float _azamiSuzulmeEgimi = 0.06f;

        [Header("Bitiş videosu")]
        [Tooltip("Timeline bitince son çekimin üstüne çözülerek giren video (boşsa doğrudan jenerik).")]
        [SerializeField] private VideoCutscenePlayer _bitisVideosu;
        [Tooltip("Son çekimden videoya çözülme süresi (sn).")]
        [SerializeField, Min(0f)] private float _videoGecis = 0.6f;
        [Tooltip("Video girerken sinematik müziği söner (videonun kendi sesi varsa açık kalsın).")]
        [SerializeField] private bool _videodaMuzikSonsun = true;
        [Tooltip("Yalnız editör: son çekimin karesini Cutscenes/Video/CS_Final_SonKare.png olarak kaydeder. " +
                 "Videoyu bu kareden başlatırsan geçiş dikişsiz olur.")]
        [SerializeField] private bool _sonKareyiKaydet;

        private const float SonKarePayi = 0.08f;
        private const string IsinlamaNoktasiAdi = "karakterburaya";

        private const float SuzulmeDokunulmazligi = 40f;

        private double _isinlamaAni = -1d;
        private double _suzulmeAni = -1d;

        protected override void Awake()
        {
            base.Awake();

            if (_isinlamaNoktasi == null) _isinlamaNoktasi = transform.Find(IsinlamaNoktasiAdi);
            if (_isinlamaNoktasi == null && _isinlamaKamerasi != null)
                _isinlamaNoktasi = _isinlamaKamerasi.transform.Find(IsinlamaNoktasiAdi);
            _isinlamaAni = IsinlamaAniBul();
            _suzulmeAni = SuzulmeAniBul();
        }

        protected override void MuzikBaslat(AudioClip klip, float ses, float fadeIn)
            => MusicDirector.CuePersistent(klip, ses, fadeIn, 1f, true);

        protected override bool BitinceMuzikSonsun => false;

        protected override IEnumerator Akis()
        {
            GamePause.Kilitle();
            yield return new WaitForSeconds(_baslamaGecikmesi);

            if (!TimelineOynuyor)
            {
                if (_hedef != null) yield return HedefeVar(_hedef.position, _ilkYuruyus, _sonMesafe, _karartma);
                yield return new WaitForSeconds(_sonBekleme);
                (_oyunSonu != null ? _oyunSonu : gameObject.AddComponent<GameEndSequence>()).BeginKesme();
                yield break;
            }

            CinematicWalkState yuruyus = Oyuncu != null ? Oyuncu.CinematicWalkStateInstance : null;
            bool yuruyor = false;
            if (yuruyus != null && _hedef != null)
            {
                yuruyus.Begin(_hedef.position, 0.9f);
                yuruyor = true;
            }

            bool isinlandi = _isinlamaAni < 0d || _isinlamaNoktasi == null;
            bool suzuldu = false;
            double son = ZamanCizelgesi.duration - SonKarePayi;
            while (TimelineOynuyor && TimelineZamani < son)
            {
                if (!suzuldu)
                {
                    if (Oyuncu != null && _suzulmeHedefi != null && _suzulmeAni >= 0d && TimelineZamani >= _suzulmeAni)
                    {
                        suzuldu = true;
                        yuruyor = false;
                        double kalan = son - _suzulmeAni;
                        float sure = _suzulmeSuresi > 0f
                            ? _suzulmeSuresi
                            : Mathf.Max(3f, (float)kalan - CinematicGlideState.ZiplamaSuresi);
                        Checkpoint.GrantInvulnerability(SuzulmeDokunulmazligi);
                        Sessizlik();
                        Oyuncu.CinematicGlideStateInstance.Begin(SuzulmeHedefi(sure), sure, _ziplamaYuksekligi);
                    }
                    else if (!isinlandi && TimelineZamani >= _isinlamaAni)
                    {
                        isinlandi = true;
                        yuruyor = false;
                        Isinla(Zemin(_isinlamaNoktasi.position), YatayYon(_isinlamaNoktasi));
                    }
                    else if (yuruyor && (yuruyus.Arrived || Oyuncu.CurrentState != yuruyus))
                    {
                        yuruyor = false;
                        Kilitle();
                    }
                }
                yield return null;
            }
            if (!suzuldu && yuruyor) Kilitle();

            ZamanCizelgesi.Pause();
            GameEndSequence bitis = _oyunSonu != null ? _oyunSonu : gameObject.AddComponent<GameEndSequence>();

            bitis.BeginKesme(Oyuncu != null ? Oyuncu.transform : null);
            float bekleme = 0f;
            while (!bitis.BeyazDoldu && bekleme < 15f)
            {
                bekleme += Time.unscaledDeltaTime;
                yield return null;
            }

            if (suzuldu && _isinlamaNoktasi != null) Isinla(Zemin(_isinlamaNoktasi.position), YatayYon(_isinlamaNoktasi));
            ZamanCizelgesi.Stop();
        }

        private Vector3 SuzulmeHedefi(float sure)
        {
            Vector3 bas = Oyuncu.transform.position;
            Vector3 hedef = _suzulmeHedefi.position;
            Vector3 fark = hedef - bas;
            float yatay = new Vector2(fark.x, fark.z).magnitude;
            float azami = _azamiSuzulmeHizi * sure;
            if (yatay > azami) hedef = bas + fark * (azami / yatay);
            float yatayKalan = Mathf.Min(yatay, azami);
            float azamiInis = _azamiSuzulmeEgimi * yatayKalan;
            if (bas.y - hedef.y > azamiInis) hedef.y = bas.y - azamiInis;
            return hedef;
        }

        private static void Sessizlik()
        {
            AudioVolumes.SetSfx(0f);
            AudioVolumes.SetAmbience(0f);
            foreach (AudioSource kaynak in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (!kaynak.isPlaying) continue;
                if (kaynak.GetComponentInParent<MusicDirector>() != null) continue;
                if (kaynak.GetComponentInParent<MenuAudio>() != null) continue;
                kaynak.Stop();
            }
        }

        private void VideoBitti()
        {
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) fader.StartFade(1f, 0f, null);
        }

        private static Quaternion YatayYon(Transform t)
        {
            Vector3 f = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            return f.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(f, Vector3.up) : Quaternion.identity;
        }

        private double IsinlamaAniBul()
        {
            if (_isinlamaKamerasi == null || ZamanCizelgesi == null) return -1d;
            if (!(ZamanCizelgesi.playableAsset is TimelineAsset zaman)) return -1d;
            double enErken = -1d;
            foreach (TrackAsset iz in zaman.GetOutputTracks())
            {
                if (iz.muted || !(iz is CinemachineTrack)) continue;
                foreach (TimelineClip klip in iz.GetClips())
                {
                    if (!(klip.asset is CinemachineShot cekim)) continue;
                    if (cekim.VirtualCamera.Resolve(ZamanCizelgesi) != _isinlamaKamerasi) continue;
                    if (enErken < 0d || klip.start < enErken) enErken = klip.start;
                }
            }
            return enErken;
        }

        private double SuzulmeAniBul()
        {
            if (_suzulmeKaresi <= 0 || ZamanCizelgesi == null) return -1d;
            if (!(ZamanCizelgesi.playableAsset is TimelineAsset zaman)) return -1d;
            double fps = zaman.editorSettings.frameRate;
            if (fps <= 0d) fps = 60d;
            return _suzulmeKaresi / fps;
        }

        private IEnumerator SonKareyiKaydet()
        {
#if UNITY_EDITOR
            yield return new WaitForEndOfFrame();
            Texture2D kare = ScreenCapture.CaptureScreenshotAsTexture();
            string yol = Application.dataPath + "/_Velum/Cutscenes/Video/CS_Final_SonKare.png";
            System.IO.File.WriteAllBytes(yol, kare.EncodeToPNG());
            Destroy(kare);
            Debug.Log($"[Final] Son kare kaydedildi: {yol}");
#else
            yield break;
#endif
        }
    }
}
