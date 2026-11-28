using UnityEngine;

namespace Velum.Audio
{
    [CreateAssetMenu(fileName = "VelumAudioSettings", menuName = "Velum/Ses Ayarları")]
    public class VelumAudioSettings : ScriptableObject
    {
        [Tooltip("Rüzgâr zemini (döngü).")]
        public AudioClip ambienceWind;

        [Tooltip("Dumanın kendi döngü sesi (adım vb.).")]
        public AudioClip smokeLoop;

        [Tooltip("Atılma anı (tek sefer, opsiyonel).")]
        public AudioClip smokeLunge;

        [Tooltip("Küreyle yok edilme (tek sefer, opsiyonel).")]
        public AudioClip smokeBanish;

        [Tooltip("Rüzgâr seviyesi.")]
        [Range(0f, 1f)] public float ambienceVolume = 0.35f;

        [Tooltip("Duman sesi seviyesi.")]
        [Range(0f, 1f)] public float smokeLoopVolume = 1.0f;

        [Tooltip("Duman doğunca sesi bu sürede girer (s).")]
        [Min(0.05f)] public float smokeFadeInTime = 1.5f;

        [Tooltip("Dağılınca sesi bu sürede söner (s).")]
        [Min(0.05f)] public float smokeFadeOutTime = 1.0f;

        [Tooltip("3D: bu mesafeye kadar tam ses (m).")]
        [Min(0.1f)] public float smokeMinDistance = 2f;

        [Tooltip("3D: bu mesafede sessiz (m).")]
        [Min(0.1f)] public float smokeMaxDistance = 35f;

        [Tooltip("Ek yakınlık çarpanı; 0 = uzak, 1 = dibinde.")]
        public AnimationCurve smokeProximityBoost = new AnimationCurve(
            new Keyframe(0f, 0.6f), new Keyframe(1f, 1.0f));

        [Header("Müzik (an müziği): yalnız MusicCue tetikleyince çalar, checkpoint müziği yok")]
        [Tooltip("Kovalama başlangıcı vuruşu (DM08). Kovalama müziği yok; bu vuruş + çizgi roman basıyla açılır.")]
        public AudioClip chaseStartHit;
        [Tooltip("Kovalama vuruşu seviyesi.")]
        [Range(0f, 1f)] public float chaseStartHitVolume = 0.7f;
        [Tooltip("Ortam (rüzgâr/mağara) zemini değişirken çapraz geçiş süresi (s).")]
        [Min(0.1f)] public float ambienceCrossfade = 5f;
        [Tooltip("Rüzgâr zemini oyun başında sessizden bu sürede (s) açılır.")]
        [Min(0.05f)] public float ambienceFadeIn = 4f;
        [Tooltip("Rüzgâr döngüsü her turun başında açılır, sonunda bu sürede (s) kısılır; döngü dikişi kesik duyulmaz. 0 = kapalı.")]
        [Min(0f)] public float ambienceLoopFade = 1.5f;

        [Header("Düşman yakınken müzik (TLOU2): çok yavaş söner, alttan alttan kalır")]
        [Tooltip("Bu yarıçapta canlı bir duman varsa müzik yavaşça kısılır (m).")]
        [Min(0f)] public float musicQuietRadius = 35f;
        [Tooltip("Bu yarıçapta Efendi varsa müzik yavaşça kısılır (m).")]
        [Min(0f)] public float musicMasterRadius = 40f;
        [Tooltip("Düşman yakınken müziğin kalacağı oran (0–1). 0.06 = zar zor duyulur; 0 = tamamen kapanır.")]
        [Range(0f, 1f)] public float musicThreatLevel = 0.06f;
        [Tooltip("Düşman yakınken müziğin o orana inme süresi (s). Uzun = oyuncu fark etmeden söner.")]
        [Min(0.1f)] public float musicThreatFadeTime = 14f;
        [Tooltip("Kovalama sırasında müziğin kalacağı oran (0–1). 0 = sus; duman nefesi ve vuruşlar konuşur.")]
        [Range(0f, 1f)] public float musicChaseLevel = 0f;
        [Tooltip("Kovalama başlayınca müziğin o orana inme süresi (s).")]
        [Min(0.1f)] public float musicChaseFadeTime = 4f;
        [Tooltip("Tehdit geçince müziğin geri gelme süresi (s).")]
        [Min(0.1f)] public float musicRecoverTime = 12f;
        [Tooltip("Gerilim zemini: duman yaklaştıkça yavaşça girer, duman ölünce/uzaklaşınca söner. Yumuşak müzik yerine bu çalar.")]
        public AudioClip musicTension;
        [Tooltip("Gerilim zemininin en yüksek seviyesi (0–1). Sert olmasın: düşük tut.")]
        [Range(0f, 1f)] public float musicTensionLevel = 0.3f;
        [Tooltip("Duman yaklaşırken gerilimin yükselme süresi (s).")]
        [Min(0.1f)] public float musicTensionRise = 8f;
        [Tooltip("Duman uzaklaşınca/ölünce gerilimin sönme süresi (s).")]
        [Min(0.1f)] public float musicTensionFall = 10f;
        [Tooltip("Bir karşılaşmada gerilim en fazla bu kadar kez girer. Bekleme süresi dolunca sayaç sıfırlanır.")]
        [Range(1, 5)] public int musicTensionMaxPlays = 2;
        [Tooltip("Bu kadar (s) hiç düşman görülmezse karşılaşma biter, gerilim sayacı sıfırlanır; sonraki gözcüde yeniden çalar.")]
        [Min(1f)] public float musicTensionWindow = 40f;
        [Tooltip("Müzik tam sesteyken filtre tavanı (Hz).")]
        [Range(1000f, 22000f)] public float musicDistanceCutoff = 12000f;
        [Tooltip("Müzik düşman yüzünden kısıldıkça bu frekansa (Hz) kadar boğulur: uzaktan, duvarın arkasından gelir gibi.")]
        [Range(200f, 8000f)] public float musicThreatCutoff = 900f;
        [Tooltip("Oyunun genel ses seviyesi (AudioListener). Her şey birlikte kısılır; menüdeki Ana ses bunun üstüne çarpılır.")]
        [Range(0f, 1f)] public float listenerVolume = 0.6f;

        [Header("Duman nefesi (yakınlık)")]
        [Tooltip("Küçük dumanların döngü sesi (yenidumansesi-loop). Yaklaştıkça artar, uzaklaştıkça söner. Boşsa sessiz.")]
        public AudioClip smokeBreathLoop;
        [Tooltip("Nefesin tam ses seviyesi. Dosya adındaki not: çok az olacak.")]
        [Range(0f, 1f)] public float smokeBreathVolume = 0.35f;
        [Tooltip("Nefesin duyulmaya başladığı mesafe (m). Bu uzaklıkta sessiz.")]
        [Min(0.5f)] public float smokeBreathFar = 25f;
        [Tooltip("Nefesin tam sese çıktığı mesafe (m).")]
        [Min(0.1f)] public float smokeBreathNear = 4f;
        [Tooltip("Yakınlık eğrisi: 0 = uzak (sessiz), 1 = dibinde (tam). Ease-in; yaklaştıkça hızla yükselir.")]
        public AnimationCurve smokeBreathCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2.5f, 0f));

        [Header("Gözcü dumanlar (13B)")]
        [Tooltip("Kırmızı gözcünün döngü sesi (boşsa sessiz). Şüphe arttıkça perdesi yükselir.")]
        public AudioClip sentinelIdleLoop;

        [Tooltip("Siyah gözcünün döngü sesi (boşsa sessiz).")]
        public AudioClip sentinelBlackIdleLoop;

        [Tooltip("Tespit edince çığlık (tek sefer, boşsa sessiz).")]
        public AudioClip sentinelAlert;

        [Tooltip("Atılma telgrafı: atılma hazırlığı başlarken kabarma (tek sefer, boşsa sessiz).")]
        public AudioClip sentinelLunge;

        [Tooltip("Atılma vuruşu: duman ileri fırladığı an (tek sefer, boşsa sessiz).")]
        public AudioClip sentinelStrike;

        [Tooltip("Gözcü sesi seviyesi.")]
        [Range(0f, 1f)] public float sentinelVolume = 0.8f;

        [Tooltip("Gözcü 3D: bu mesafeye kadar tam ses (m).")]
        [Min(0.1f)] public float sentinelMinDistance = 3f;

        [Tooltip("Gözcü 3D: bu mesafede sessiz (m).")]
        [Min(0.1f)] public float sentinelMaxDistance = 30f;
    }
}
