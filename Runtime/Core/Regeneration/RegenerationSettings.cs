using System;
using UnityEngine;

namespace Velum.Core
{
    [CreateAssetMenu(fileName = "RegenerationSettings", menuName = "Velum/Regeneration Settings")]
    public class RegenerationSettings : ScriptableObject
    {
        [Serializable]
        public class HearthTuning
        {
            [Tooltip("Hearth ışığının tam açık yarıçapı (m).")]
            public float revealRadius = 7f;
            [Tooltip("Basınca yarıçapın 0'dan tam boya çıkma süresi (s).")]
            public float revealRiseTime = 0.4f;
            [Tooltip("Bırakınca sönme süresi (s).")]
            public float revealFallTime = 0.8f;
            [Tooltip("Filizin her evresinde yarıçapa eklenen pay (m).")]
            public float radiusBonusPerStage = 0.75f;
            [Tooltip("Bu hızın (m/s) üstünde (koşu) Hearth kalkmaz; fanus sırtta kalır.")]
            public float maxMoveSpeed = 2.4f;
            [Tooltip("Hearth ışığının şiddeti (nokta ışık).")]
            public float lightIntensity = 2.2f;
            [Tooltip("Hearth ışığının rengi (kehribar). Palet: VURGU hearth.")]
            public Color lightColor = new Color(0.949f, 0.627f, 0.227f, 1f);
            [Tooltip("Fanusun göğüs önündeki konumu (karakter yerel, m).")]
            public Vector3 jarLocalOffset = new Vector3(-0.12f, 1.25f, 0.42f);
            [Tooltip("İpucu titremesinin süresi (s): karanlığa ilk girişte fanus kendiliğinden kısa parlar.")]
            public float hintPulseTime = 1.2f;
            [Tooltip("İpucu titremesinde ulaşılan yarıçap (m).")]
            public float hintPulseRadius = 2f;
        }

        [Serializable]
        public class DewTuning
        {
            [Tooltip("Oyuncu bu mesafeye (m) girince çiy kendiliğinden toplanır.")]
            public float collectRadius = 1.2f;
            [Tooltip("Damlanın fanusa uçuş süresi (s).")]
            public float flightTime = 0.7f;
            [Tooltip("Uçuş yayının tepe yüksekliği (m).")]
            public float flightArc = 0.8f;
            [Tooltip("Filiz evreleri için gereken toplam çiy (artan). 4 eleman = evre 1–4.")]
            public int[] dewPerStage = { 2, 5, 8, 11 };
        }

        [Serializable]
        public class RegrowthTuning
        {
            [Tooltip("Final olayından sonra ilk bölgenin canlanmaya başlama gecikmesi (s).")]
            public float startDelay = 2f;
            [Tooltip("Bölgeler arası sıra gecikmesi (s).")]
            public float regionStagger = 1.5f;
            [Tooltip("Kuru ot kümelerinin canlanma süresi (s).")]
            public float grassGrowTime = 4f;
        }

        [Serializable]
        public class PushTuning
        {
            [Tooltip("Izgara bulmacası hücre boyu (m).")]
            public float cellSize = 2f;
            [Tooltip("Buz üstünde kayan bloğun hızı (m/s).")]
            public float iceSlideSpeed = 3.5f;
            [Tooltip("Izgarada bloğun bir hücre ilerleme hız sınırı (m/s). Asıl hız itme klibinden gelir.")]
            public float gridMaxSpeed = 0.9f;
        }

        [Serializable]
        public class UpdraftTuning
        {
            [Tooltip("Akım içinde dikey ivme (m/s²).")]
            public float liftAcceleration = 9f;
            [Tooltip("En yüksek yükselme hızı (m/s).")]
            public float maxRiseSpeed = 4.5f;
        }

        [Serializable]
        public class LiveEventTuning
        {
            [Tooltip("Çöken taşın üstüne basıldıktan sonra titreme süresi (s).")]
            public float crumbleShakeTime = 0.6f;
            [Tooltip("Titreme genliği (m).")]
            public float crumbleShakeAmplitude = 0.05f;
            [Tooltip("Düşen taşın inme mesafesi (m).")]
            public float crumbleFallDistance = 3f;
            [Tooltip("Düşüş süresi (s).")]
            public float crumbleFallTime = 0.6f;
            [Tooltip("Oyuncu uzaklaştıktan sonra yerine dönme süresi (s).")]
            public float crumbleRestoreTime = 4f;
            [Tooltip("Geri dönmek için oyuncunun taştan en az uzaklığı (m).")]
            public float crumbleRestoreDistance = 3f;
        }

        [Serializable]
        public class CrowTuning
        {
            [Tooltip("Uyuyan kuzgunun gürültüyü duyma yarıçapı (m); gürültünün kendi yarıçapına eklenir.")]
            public float hearingRadius = 4f;
            [Tooltip("Rehber kuzgun: oyuncu tüneğe bu kadar (m) yaklaşınca sonraki tüneğe uçar.")]
            public float approachRadius = 6f;
            [Tooltip("Uçuş hızı (m/s).")]
            public float flightSpeed = 7f;
            [Tooltip("Uçuş yayının yüksekliği (yol uzunluğuna oran).")]
            public float flightArc = 0.25f;
            [Tooltip("Kanat çırpma sıklığı (Hz).")]
            public float flapRate = 3.5f;
        }

        [Serializable]
        public class NoiseTuning
        {
            [Tooltip("Koşarken gürültü yarıçapı (m).")]
            public float runRadius = 7f;
            [Tooltip("Koşu gürültüsü yayma aralığı (s).")]
            public float runInterval = 0.5f;
            [Tooltip("Sert inişte gürültü yarıçapı (m).")]
            public float hardLandRadius = 10f;
            [Tooltip("Bu düşüş hızının (m/s) üstündeki iniş sert sayılır.")]
            public float hardLandSpeed = 9f;
            [Tooltip("Fırlatılan taşın çarpma gürültüsü yarıçapı (m).")]
            public float stoneImpactRadius = 6f;
        }

        [Serializable]
        public class GustTuning
        {
            [Tooltip("Darbe sırasında oyuncuyu geri iten yatay hız (m/s).")]
            public float pushbackSpeed = 1.6f;
            [Tooltip("Darbe sırasında zemin hız çarpanı.")]
            public float gustSpeedMultiplier = 0.45f;
            [Tooltip("Siperde rüzgâr gücü çarpanı (kanon 0.4).")]
            public float shelterStrength = 0.4f;
            [Tooltip("Geri itişin önünde zemin aranan mesafe (m). Zemin yoksa (kenar) geri itiş sıfırlanır.")]
            public float edgeProbeDistance = 0.8f;
        }

        [Serializable]
        public class SafetyTuning
        {
            [Tooltip("Uçuruma düşüş erken algılama: serbest düşüş süresi (s) bu değeri aşarsa…")]
            public float voidFallTime = 1.1f;
            [Tooltip("…ve düşüş hızı (m/s, pozitif) bunu aşarsa…")]
            public float voidFallSpeed = 12f;
            [Tooltip("…ve altında bu mesafede (m) zemin yoksa respawn akışı başlar (en dipteki zemine çarpmayı beklemez).")]
            public float voidProbeDistance = 40f;
            [Tooltip("İki kaya arasında sıkışma: havada ama yerinden kımıldamıyorsa bu süre (s) sonra zemindeymiş sayılır.")]
            public float wedgeTime = 0.15f;
        }

        [Header("Sistem bayrakları (K-20) — kapatılan sistem sahnede pasif kalır")]
        [Tooltip("S1 Fanus ışığı (Hearth).")] public bool hearthEnabled = true;
        [Tooltip("S2 Çiy ve filiz.")] public bool dewEnabled = true;
        [Tooltip("S3 Savak ağı ve dönüşte yenilenme.")] public bool regrowthEnabled = true;
        [Tooltip("S4 Kayıt (checkpoint'te diske yazma).")] public bool saveEnabled = true;
        [Tooltip("S5 İtme v2 (ızgara/buz). Kapalıyken ızgara blokları itilmez.")] public bool pushV2Enabled = true;
        [Tooltip("S6 Yükselen akım.")] public bool updraftEnabled = true;
        [Tooltip("S7 Canlı olaylar (çöken taş, set-piece).")] public bool liveEventsEnabled = true;
        [Tooltip("S8 Kuzgun. K-23: kuzgun kaldırıldı (yerine Dumanların Efendisi); kapalıyken sahnedeki kuzgunlar Start'ta pasifleşir, silinmez.")] public bool crowEnabled = false;
        [Tooltip("S9 Rüzgâr darbeleri.")] public bool gustsEnabled = true;
        [Tooltip("Hata düzeltmeleri: boşluğa düşüşü erken algıla, iki kaya arasında sıkışmayı çöz.")] public bool safetyEnabled = true;

        [Header("Kayıt")]
        [Tooltip("Editor'da Play'e basınca kayıt yüklensin mi? Kapalı = her test temiz başlar (build'de her zaman yüklenir).")]
        public bool loadSaveInEditor;

        [Header("Ayarlar")]
        public HearthTuning hearth = new HearthTuning();
        public DewTuning dew = new DewTuning();
        public RegrowthTuning regrowth = new RegrowthTuning();
        public PushTuning push = new PushTuning();
        public UpdraftTuning updraft = new UpdraftTuning();
        public LiveEventTuning liveEvents = new LiveEventTuning();
        public CrowTuning crow = new CrowTuning();
        public NoiseTuning noise = new NoiseTuning();
        public GustTuning gust = new GustTuning();
        public SafetyTuning safety = new SafetyTuning();

        private static RegenerationSettings _active;
        private static RegenerationSettings _fallback;

        public static RegenerationSettings Active
        {
            get
            {
                if (_active != null) return _active;
                if (_fallback == null)
                {
                    _fallback = CreateInstance<RegenerationSettings>();
                    _fallback.hideFlags = HideFlags.HideAndDontSave;
                }
                return _fallback;
            }
        }

        public static void SetActive(RegenerationSettings settings) => _active = settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _active = null;

        private void OnValidate()
        {
            hearth.revealRadius = Mathf.Max(0.5f, hearth.revealRadius);
            hearth.revealRiseTime = Mathf.Max(0.01f, hearth.revealRiseTime);
            hearth.revealFallTime = Mathf.Max(0.01f, hearth.revealFallTime);
            push.cellSize = Mathf.Max(0.5f, push.cellSize);
            push.iceSlideSpeed = Mathf.Max(0.1f, push.iceSlideSpeed);
            liveEvents.crumbleRestoreTime = Mathf.Max(0.5f, liveEvents.crumbleRestoreTime);
            if (dew.dewPerStage == null || dew.dewPerStage.Length == 0) dew.dewPerStage = new[] { 2, 5, 8, 11 };
        }
    }
}
