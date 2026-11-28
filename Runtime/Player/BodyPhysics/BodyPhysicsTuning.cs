using UnityEngine;

namespace Velum.Player
{
    [CreateAssetMenu(fileName = "BodyPhysicsTuning", menuName = "Velum/Player/Body Physics Tuning")]
    public class BodyPhysicsTuning : ScriptableObject
    {
        [Header("Durum Ağırlıkları (0 = kapalı, 1 = tam)")]
        [Tooltip("Yerde yürüme/koşu/duruşta gövde ataleti ve iniş tepkisi ağırlığı.")]
        [Range(0f, 1f)] public float groundedWeight = 1f;
        [Tooltip("Havada (zıplama/düşüş) ağırlık. Havada yatay hız sabit olduğundan çoğunlukla iniş/kalkış darbesi görünür.")]
        [Range(0f, 1f)] public float airborneWeight = 1f;
        [Tooltip("Çömelme/gizlenmede ağırlık. Gizli geçişte gövde sakin kalsın diye düşük.")]
        [Range(0f, 1f)] public float crouchWeight = 0.6f;
        [Tooltip("Kaymada ağırlık.")]
        [Range(0f, 1f)] public float slideWeight = 0.5f;
        [Tooltip("Süzülmede ağırlık. Yatış animasyonu (GlideBank) ve pelerin zaten tepki verir; düşük tut.")]
        [Range(0f, 1f)] public float glideWeight = 0.3f;
        [Tooltip("Tepkinin açılma süresi (s). Kapanma anlıktır: asılma/tırmanma gibi durumlarda eller kenarda kalsın.")]
        public float stateBlendInTime = 0.2f;

        [Header("Gövde Ataleti")]
        [Tooltip("Gövde ataleti açık mı? Kapalıyken animasyon birebir oynar.")]
        public bool inertiaEnabled = true;
        [Tooltip("Gövde yayının frekansı (Hz). Düşük = ağır, gecikmeli gövde; yüksek = sert, hızlı toparlanma.")]
        [Range(0.5f, 6f)] public float inertiaFrequency = 2.2f;
        [Tooltip("Gövde yayının sönümü. 1 = salınımsız durur, 0.4 = bir kez hafif sallanıp oturur (doğal his).")]
        [Range(0.1f, 1.5f)] public float inertiaDamping = 0.5f;
        [Tooltip("Frende (geri ivme) ivme başına öne savrulma (°/(m/s²)). Ani duruş ve duvara çarpma burada okunur.")]
        public float brakeGain = 0.8f;
        [Tooltip("Kalkışta (ileri ivme) ivme başına arkaya kalma (°/(m/s²)). Koşu klibi zaten öne eğilir; düşük tut.")]
        public float launchGain = 0.25f;
        [Tooltip("Yan ivme başına dışa savrulma (°/(m/s²)). Kavisli koşu animasyonu içe yatar; yüksek değer o yatışı yer.")]
        public float sideGain = 0.15f;
        [Tooltip("Ölçülen ivmenin üst sınırı (m/s²). Çarpışma/snap gürültüsünün gövdeyi savurmasını önler.")]
        public float maxAcceleration = 25f;
        [Tooltip("En fazla öne/arkaya eğilme (°).")]
        [Range(0f, 30f)] public float maxPitch = 10f;
        [Tooltip("En fazla yana eğilme (°).")]
        [Range(0f, 20f)] public float maxRoll = 5f;
        [Tooltip("Kök hızının yumuşatma süresi (s). Adım titremesini süzer.")]
        public float velocitySmoothTime = 0.06f;
        [Tooltip("Bundan hızlı (m/s) kök hareketi ışınlanma sayılır; tepki sıfırlanır.")]
        public float teleportSpeed = 30f;

        [Header("Kemik Dağılımı")]
        [Tooltip("Eğilmenin Spine kemiğine düşen payı; kalan Chest'e (UpperChest varsa ikisine bölünür).")]
        [Range(0f, 1f)] public float spineShare = 0.45f;
        [Tooltip("Başın gövde eğilmesini geri alma oranı. 1 = bakış tamamen sabit, 0 = baş gövdeyle eğilir.")]
        [Range(0f, 1f)] public float headStabilize = 0.65f;
        [Tooltip("Kolların gövde eğilmesine göre sallanma oranı. Ani duruşta eller öne savrulur.")]
        [Range(0f, 2f)] public float armSwingGain = 0.8f;

        [Header("İniş / Kalkış Darbesi")]
        [Tooltip("Bu iniş hızının (m/s) altında darbe yok. Düz zeminde zıplama inişi ~6 m/s.")]
        public float landMinSpeed = 5f;
        [Tooltip("Eşik üstündeki her m/s için gövdenin öne bükülme tepesi (°).")]
        public float landFlexPerSpeed = 1.4f;
        [Tooltip("İnişte en fazla öne bükülme (°).")]
        [Range(0f, 30f)] public float maxLandFlex = 14f;
        [Tooltip("Darbe yayının frekansı (Hz). İniş gövde salınımından hızlı toparlanır.")]
        [Range(1f, 8f)] public float landFrequency = 3.2f;
        [Tooltip("Darbe yayının sönümü.")]
        [Range(0.1f, 1.5f)] public float landDamping = 0.6f;
        [Tooltip("İnişte bükülme derecesi başına kolların yana açılması (°/°). Denge refleksi.")]
        public float landArmFlare = 1.2f;
        [Tooltip("Space ile kalkışta gövdenin geriye gerilmesi (°). 0 = kapalı.")]
        [Range(0f, 10f)] public float takeoffStretch = 3f;

        [Header("Ayak Zemin IK")]
        [Tooltip("Ayak zemin IK'sı açık mı? Basamak/kaya/yokuşta ayaklar zemine oturur, kalça iner.")]
        public bool footIKEnabled = true;
        [Tooltip("Yerde ayak IK ağırlığı.")]
        [Range(0f, 1f)] public float groundedFootWeight = 1f;
        [Tooltip("Çömelmede ayak IK ağırlığı.")]
        [Range(0f, 1f)] public float crouchFootWeight = 1f;
        [Tooltip("Bu hızın (m/s) altında ayak IK tam açık.")]
        public float footFullWeightSpeed = 2.2f;
        [Tooltip("Bu hızın (m/s) üstünde ayak IK kapalı. Koşu/deparda bacak klibi birebir kalır (parkur hassasiyeti).")]
        public float footZeroWeightSpeed = 4.5f;
        [Tooltip("Ayak ışınının kök üstünden başladığı yükseklik (m).")]
        public float footRayUp = 0.5f;
        [Tooltip("Ayak ışınının kök altına inebildiği derinlik (m).")]
        public float footRayDown = 0.6f;
        [Tooltip("Ayağın en fazla yükseltilmesi (m). stepOffset ile aynı mertebede.")]
        public float maxStepUp = 0.35f;
        [Tooltip("Ayağın ve kalçanın en fazla indirilmesi (m). Fazlası bacağı gerer.")]
        public float maxStepDown = 0.35f;
        [Tooltip("Animasyonda taban kök düzleminden bu kadar (m) yüksekte olana kadar ayak 'basıyor' sayılır.")]
        public float plantHeight = 0.05f;
        [Tooltip("Basma ağırlığının sıfıra indiği ek yükseklik (m). Havadaki ayak klibin yayında kalır.")]
        public float plantFade = 0.12f;
        [Tooltip("Ayağın zemin eğimine en fazla dönmesi (°).")]
        [Range(0f, 45f)] public float maxFootAngle = 30f;
        [Tooltip("Ayak yüksekliği yumuşatma süresi (s).")]
        public float footSmoothTime = 0.05f;
        [Tooltip("Kalça inişi yumuşatma süresi (s).")]
        public float pelvisSmoothTime = 0.08f;
        [Tooltip("Ayak IK açılma/kapanma süresi (s) (hız ve zemin değişimi için).")]
        public float footBlendTime = 0.15f;

        public float WeightFor(BodyReactionProfile profile)
        {
            switch (profile)
            {
                case BodyReactionProfile.Grounded: return groundedWeight;
                case BodyReactionProfile.Airborne: return airborneWeight;
                case BodyReactionProfile.Crouch: return crouchWeight;
                case BodyReactionProfile.Slide: return slideWeight;
                case BodyReactionProfile.Glide: return glideWeight;
                default: return 0f;
            }
        }

        public float FootWeightFor(BodyReactionProfile profile)
        {
            switch (profile)
            {
                case BodyReactionProfile.Grounded: return groundedFootWeight;
                case BodyReactionProfile.Crouch: return crouchFootWeight;
                default: return 0f;
            }
        }
    }
}
