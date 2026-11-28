using UnityEngine;

namespace Velum.World.Sentinels
{
    [CreateAssetMenu(fileName = "PerceptionSettings", menuName = "Velum/Gözcü/Algı Ayarı")]
    public class PerceptionSettings : ScriptableObject
    {
        public static PerceptionSettings CreateRuntimeDefault(bool hearthProtection)
        {
            var settings = CreateInstance<PerceptionSettings>();
            settings.hearthProtection = hearthProtection;
            settings.hideFlags = HideFlags.HideAndDontSave;
            return settings;
        }

        [Header("Görüş")]
        [Tooltip("Görüş mesafesi (m). Ötesi hiç görülmez.")]
        public float sightRange = 18f;
        [Tooltip("Çevre görüş konisinin yarım açısı (°). Bu açıda oyuncu çevre çarpanıyla görülür.")]
        [Range(5f, 180f)] public float sightHalfAngle = 50f;
        [Tooltip("Merkez görüş konisinin yarım açısı (°). Bu açıda tam görülür.")]
        [Range(5f, 180f)] public float focusHalfAngle = 20f;
        [Tooltip("Çevre konide görme çarpanı (0–1).")]
        [Range(0f, 1f)] public float peripheralFactor = 0.35f;
        [Tooltip("Bu yarıçapta (m) açıdan bağımsız hisseder: dibinden ayakta geçilmez.")]
        public float nearSenseRadius = 2.5f;
        [Tooltip("Görüşü kesen katmanlar. Engel olup olmadığına SightOccluders karar verir; bu yalnız ışın maskesi.")]
        public LayerMask sightMask = ~(1 << 2);
        [Tooltip("Baş / göğüs / kalça ışınlarının ağırlığı. Yarım siper yavaş fark edilmek demektir.")]
        public Vector3 pointWeights = new Vector3(0.4f, 0.4f, 0.2f);

        [Header("Dolma hızı (saniyede farkındalık artışı)")]
        [Tooltip("Temel dolma hızı (1/s).")]
        public float baseRate = 1f;
        [Tooltip("Mesafe eğrisi: x = mesafe / görüş mesafesi (0–1), y = çarpan. Yakın = hızlı.")]
        public AnimationCurve distanceCurve = new AnimationCurve(new Keyframe(0f, 2.4f), new Keyframe(0.111f, 2.1f), new Keyframe(0.333f, 1.7f), new Keyframe(0.667f, 0.63f), new Keyframe(0.889f, 0.45f), new Keyframe(1f, 0.3f));
        [Tooltip("Ayakta duruş çarpanı.")]
        public float standingFactor = 1f;
        [Tooltip("Çömelik duruş çarpanı. Çömelen oyuncu daha zor fark edilir.")]
        public float crouchedFactor = 0.65f;
        [Tooltip("Süzülen oyuncunun fark edilme çarpanı. 0.5 = fark edilme olasılığı yarıya iner.")]
        [Range(0f, 1f)] public float glideFactor = 0.5f;
        [Tooltip("Duruyor (hız ≈ 0) hareket çarpanı.")]
        public float stillFactor = 0.5f;
        [Tooltip("Sürünüyor (çömelik ve yavaş) hareket çarpanı.")]
        public float creepFactor = 0.7f;
        [Tooltip("Sürünme sayılan en yüksek hız (m/s).")]
        public float creepMaxSpeed = 0.9f;
        [Tooltip("Yürüyor hareket çarpanı.")]
        public float walkFactor = 1f;
        [Tooltip("Koşuyor hareket çarpanı.")]
        public float runFactor = 1.6f;
        [Tooltip("Depar hareket çarpanı.")]
        public float sprintFactor = 2.2f;
        [Tooltip("Fanus açık + ayakta ve kıpırdıyor: ışık fener gibi dikkat çeker.")]
        public float lightStandingFactor = 2f;
        [Tooltip("Fanus açık + çömelik ve kıpırdıyor: ışık dikkat çeker ama ayakta kadar değil.")]
        public float lightCrouchedFactor = 1.5f;
        [Tooltip("Açıksa F basılı + kıpırtısız (ayakta ya da çömelik) oyuncu süresiz görülmez; açık alanda, düşman yanındayken bile. Bir adım atarsa görülür.")]
        public bool hearthProtection = true;
        [Tooltip("Açıksa (yalnız Efendi, boss dışı) çömelik oyuncu fanus ışığı kapalıyken ya da ışık Efendi'ye ulaşmıyorken hiç görülmez (K-23: Ctrl çömel-gizlen). Işık ona ulaşırsa görülür. Bu modda fanus koruması (hearthProtection) işlemez. Ayakta oyuncu etkilenmez. Gözcü profillerinde kapalı kalır.")]
        public bool crouchHidesInDark = false;
        [Tooltip("Işığın Efendi'ye ulaştığı sayılan ek mesafe (m): fanus ışık yarıçapına eklenir (Efendi'nin gövde büyüklüğü). Yalnız 'crouchHidesInDark' açıkken işler.")]
        [Min(0f)] public float lightReachBonus = 2f;
        [Tooltip("2026-11-26 (yalnız Efendi, boss dışı): açıksa ÇÖMELİK + fanus açık oyuncu hareket halindeyken bile görülmez; AYAKTA + fanus açık oyuncu görülür (ışık ele verir, kıpırtısız olsa da). Bu modda hearthProtection ve crouchHidesInDark işlemez.")]
        public bool crouchHearthHides = false;

        [Header("Duyma")]
        [Tooltip("Gürültü yarıçapı çarpanı. Siyah koşuyu 2 kat uzaktan duyar.")]
        public float hearingMultiplier = 1f;
        [Tooltip("Arada engel varsa duyma yarıçapı çarpanı.")]
        [Range(0f, 1f)] public float hearingOccludedFactor = 0.5f;
        [Tooltip("Bir gürültünün eklediği şüphe (0–1).")]
        public float noiseSuspicion = 0.45f;
        [Tooltip("Gürültü tek başına farkındalığı en çok bu değere çıkarır: sesle yakalanmaz, şüphelenilir.")]
        [Range(0f, 1f)] public float noiseAwarenessCap = 0.95f;

        [Header("Farkındalık")]
        [Tooltip("Bu değerde şüphe: Odak başlar.")]
        [Range(0f, 1f)] public float suspicionThreshold = 0.3f;
        [Tooltip("Bu değerde tespit: kovalama başlar.")]
        public float detectThreshold = 1f;
        [Tooltip("Oyuncuyu görmezken farkındalığın saniyedeki düşüşü.")]
        public float awarenessDecay = 0.25f;
        [Tooltip("Fanus korumasının geçerli olması için oyuncunun kıpırtısız sayıldığı en yüksek hız (m/s). Odakta da kullanılır.")]
        public float stillThreshold = 0.12f;
        [Tooltip("Odak kıpırtısız bitince farkındalığın indiği değer.")]
        public float focusGiveUpAwareness = 0.1f;

        [Header("Performans")]
        [Tooltip("Algı tick hızı (Hz).")]
        public float tickRate = 10f;
        [Tooltip("Bu mesafeden uzak ajanlar yavaş tick'ler (m).")]
        public float farDistance = 60f;
        [Tooltip("Uzak ajanların tick hızı (Hz).")]
        public float farTickRate = 2f;
    }
}
