using UnityEngine;

namespace Velum.JarHarness
{
    [CreateAssetMenu(fileName = "JarHarnessPhysicsProfile", menuName = "Velum/JarHarness/Fizik Profili")]
    public class JarHarnessPhysicsProfileSO : ScriptableObject
    {
        [Header("Ağırlık / Atalet")]
        [Tooltip("Etkin kütle hissi. Büyük = daha ağır sarkma ve daha gecikmeli toparlanma (The Last of Us ağırlığı).")]
        [Range(0.2f, 4f)] public float massFactor = 1.6f;
        [Tooltip("Dünya-aşağı sarkmanın yay frekansı (Hz). Düşük = ağır, salınan kese.")]
        [Range(0.8f, 5f)] public float posFrequency = 1.9f;
        [Tooltip("Dünya-aşağı sarkmanın sönümü. 0.3 = birkaç salınım, 0.9 = neredeyse kritik.")]
        [Range(0.2f, 1.2f)] public float posDamping = 0.75f;
        [Tooltip("En fazla aşağı sarkma (m). İnişte 2-5 cm hedeflenir.")]
        [Range(0f, 0.1f)] public float maxSagMeters = 0.04f;
        [Tooltip("Aşağı hızın (m/s) tam sarkmaya eşlendiği değer. Küçük = hafif inişte de belirgin sarkma.")]
        [Range(0.5f, 15f)] public float sagSpeedRef = 4f;

        [Header("Salınım (Açısal Sarkaç)")]
        [Tooltip("Açısal salınımın yay frekansı (Hz). Düşük = ağır sarkaç.")]
        [Range(0.8f, 5f)] public float rotFrequency = 1.7f;
        [Tooltip("Açısal salınımın sönümü.")]
        [Range(0.15f, 1.2f)] public float rotDamping = 0.6f;
        [Tooltip("İleri/geri gövde ivmesi başına eğilme (°/(m/s²)). Tepki ters görünürse işaretini çevir.")]
        [Range(-3f, 3f)] public float pitchGain = 0.9f;
        [Tooltip("Yan gövde ivmesi başına yana eğilme (°/(m/s²)). Tepki ters görünürse işaretini çevir.")]
        [Range(-3f, 3f)] public float rollGain = 0.7f;
        [Tooltip("Frende (geri ivme) öne kapanma çarpanı. Ani duruşta kavanoz sırta doğru kapanır.")]
        [Range(1f, 3f)] public float brakeBias = 1.6f;
        [Tooltip("Kalkışta (ileri ivme) geriye kalma çarpanı. Koşu klibi zaten öne eğilir; düşük tut.")]
        [Range(0.2f, 1.5f)] public float launchBias = 0.6f;
        [Tooltip("Dönüş (yaw) hızı başına kavanozun gecikmesi (°/(°/s)). Hızlı dönüşte kavanoz dışa savrulur. Tepki ters görünürse işaretini çevir.")]
        [Range(-1.5f, 1.5f)] public float turnLagGain = 0.35f;
        [Tooltip("Dönüş hızı başına dışa yatma (°/(°/s)). Merkezkaç hissi. Tepki ters görünürse işaretini çevir.")]
        [Range(-1.5f, 1.5f)] public float turnRollGain = 0.3f;

        [Header("Asimetrik Sırt Koruması (Anti-Clipping)")]
        [Tooltip("SIRTA DOĞRU (içeri) eğilme sınırı (°). delta.x'in o yöndeki değeri; küçük tut ki kavanoz sırta girmesin (örn. -2). clamp = min/max alınır.")]
        [Range(-20f, 5f)] public float limitPitchIntoBack = -2f;
        [Tooltip("DIŞA DOĞRU eğilme sınırı (°). Daha geniş tut: kavanoz arkaya rahat açılsın (örn. +18). clamp = min/max alınır.")]
        [Range(5f, 45f)] public float limitPitchOutward = 18f;
        [Tooltip("Yana yatma sınırı (°, simetrik).")]
        [Range(3f, 35f)] public float limitRoll = 12f;
        [Tooltip("Yaw (burulma) sınırı (°, simetrik).")]
        [Range(2f, 25f)] public float limitYaw = 8f;
        [Tooltip("Sınırın yumuşak girildiği bant genişliği (°). SmoothStep ile duvar yumuşatılır.")]
        [Range(0.5f, 8f)] public float softClampWidth = 3f;
        [Tooltip("Sınıra çarpınca açısal hızın ters dönüp sönümlendiği oran. 0 = sekme yok, 0.4 = belirgin tok çarpma.")]
        [Range(0f, 0.6f)] public float bounceFactor = 0.3f;

        [Header("Adım Ritmi (Locomotion Micro-Motion)")]
        [Tooltip("Duruşta adım frekansı (Hz).")]
        [Range(0.4f, 2f)] public float baseStepFrequency = 1f;
        [Tooltip("Tam hızda adım frekansı (Hz).")]
        [Range(1f, 3f)] public float maxStepFrequency = 1.9f;
        [Tooltip("Adım frekansının maksimuma ulaştığı yatay hız (m/s).")]
        [Range(1f, 10f)] public float cadenceMaxSpeed = 5f;
        [Tooltip("Her adımda yana mikro salınım (°).")]
        [Range(0f, 10f)] public float stepRollDegrees = 2.2f;
        [Tooltip("Her adımda yukarı-aşağı mikro sıçrama (m).")]
        [Range(0f, 0.02f)] public float stepBounceMeters = 0.006f;
        [Tooltip("Adım titreşiminin fizik salınımına karışma oranı (0 = sadece fizik, 1 = güçlü ritim).")]
        [Range(0f, 1f)] public float stepBlend = 0.6f;
        [Tooltip("Bu yatay hızın (m/s) altında adım ritmi kapanır.")]
        [Range(0f, 1f)] public float stepMinSpeed = 0.15f;

        [Header("Duruş Nefesi (Idle Micro-Motion)")]
        [Tooltip("Duruşta Perlin tabanlı mikro salınım genliği (°).")]
        [Range(0f, 3f)] public float idleDegrees = 0.7f;
        [Tooltip("Duruşta mikro konum salınımı (m).")]
        [Range(0f, 0.01f)] public float idleMeters = 0.002f;
        [Tooltip("Duruş salınımı hızı (Hz). Nefes gibi yavaş.")]
        [Range(0.05f, 1f)] public float idleFrequency = 0.22f;
        [Tooltip("Duruş salınımının karışma oranı (0 = kapalı).")]
        [Range(0f, 1f)] public float idleBlend = 0.5f;
        [Tooltip("Hareket başlayınca duruş salınımının kapanma süresi (s).")]
        [Range(0.05f, 1f)] public float idleFadeTime = 0.35f;

        [Header("İniş Darbesi")]
        [Tooltip("Bu düşüş hızının (m/s) üstünde iniş darbesi uygulanır.")]
        [Range(0f, 15f)] public float landMinSpeed = 4f;
        [Tooltip("Eşik üstündeki her m/s için ek aşağı sarkma (m).")]
        [Range(0f, 0.02f)] public float landSagPerSpeed = 0.004f;
        [Tooltip("İnişte en fazla ek sarkma (m).")]
        [Range(0f, 0.08f)] public float landMaxSag = 0.03f;
        [Tooltip("İnişte kavanozun öne kapanma darbesi (°, sırta doğru).")]
        [Range(0f, 12f)] public float landPitchKick = 4f;
        [Tooltip("Space kalkışında geriye gerilme darbesi (°).")]
        [Range(0f, 12f)] public float takeoffPitchKick = 3f;

        [Header("Alt Parça İkincil Fiziği (İç Obje / Kayış)")]
        [Tooltip("Alt parçaların (kavanoz içi, kayış ucu) faz gecikmeli salınımı açık mı?")]
        public bool enableSubParts = true;
        [Tooltip("Faz gecikmesi (s). 0.1 = alt parça ana gövdeden ~100 ms geriden gelir.")]
        [Range(0.02f, 0.3f)] public float subPartDelay = 0.1f;
        [Tooltip("Alt parça yayının frekansı (Hz). Ana gövdeden daha yumuşak olmalı.")]
        [Range(0.4f, 4f)] public float subPartFrequency = 1.2f;
        [Tooltip("Alt parça yayının sönümü.")]
        [Range(0.2f, 1.2f)] public float subPartDamping = 0.7f;
        [Tooltip("Alt parça salınımının ana gövdeye oranı (0-1).")]
        [Range(0f, 1f)] public float subPartScale = 0.55f;
    }
}
