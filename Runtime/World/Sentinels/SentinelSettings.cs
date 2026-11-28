using System;
using UnityEngine;

namespace Velum.World.Sentinels
{
    public enum SentinelType
    {
        Red,
        Black
    }

    [CreateAssetMenu(fileName = "SentinelSettings", menuName = "Velum/Gözcü/Gözcü Ayarı")]
    public class SentinelSettings : ScriptableObject
    {
        [Serializable]
        public struct MoveProfile
        {
            [Tooltip("Atılım sırasındaki hız (m/s).")]
            public float dartSpeed;
            [Tooltip("Bir atılımın süresi (s).")]
            public float dartDuration;
            [Tooltip("Atılımlar arası duraktaki süre (s).")]
            public float pauseDuration;
            [Tooltip("Duraktaki hız (m/s). Genelde 0: süzülür, nefes alır.")]
            public float pauseSpeed;

            public float AverageSpeed
            {
                get
                {
                    float total = dartDuration + pauseDuration;
                    return total <= 0.0001f ? dartSpeed : (dartSpeed * dartDuration + pauseSpeed * pauseDuration) / total;
                }
            }

            public MoveProfile(float dartSpeed, float dartDuration, float pauseDuration, float pauseSpeed = 0f)
            {
                this.dartSpeed = dartSpeed;
                this.dartDuration = dartDuration;
                this.pauseDuration = pauseDuration;
                this.pauseSpeed = pauseSpeed;
            }
        }

        public const float PlayerRunSpeed = 3.41f;
        public const float PlayerSprintSpeed = 5.96f;

        [Header("Tür ve algı")]
        [Tooltip("Kırmızı: ana tür (fanus koruması işler). Siyah: lider (fanusa aldırmaz).")]
        public SentinelType type = SentinelType.Red;
        [Tooltip("Görme / duyma profili (Settings/Sentinels/Algi_Kirmizi.asset ya da Algi_Siyah.asset). Boşsa kodla varsayılan kurulur.")]
        public PerceptionSettings perception;

        [Header("Görünüm")]
        [Tooltip("Q dinlemede duman içinde göz modeli çıkar. Kapalıysa göz hiç oluşmaz: Q'ya basmadan çıplak gözle görünen düz kırmızı duman (gözsüz varyant, H7).")]
        public bool hasEyeView = true;

        [Header("Devriye alanı")]
        [Tooltip("Sakin gözcü oyuncuyu yalnız devriye rotasına (rota yoksa durduğu yere) bu kadar (m) yakınken duyar; görüş sınırsız. Kovalama başlayınca sınır yoktur. 0 = sınırsız.")]
        public float territoryRadius = 14f;

        [Header("Süzülme")]
        [Tooltip("Zeminden süzülme yüksekliği (m). Kırmızı 1.4, siyah 1.7.")]
        public float hoverHeight = 1.4f;
        [Tooltip("Süzülme yüksekliğinin zemine uyma hızı (1/s).")]
        public float hoverFollow = 6f;
        [Tooltip("Duraklarda süzülmenin nefes genliği (m).")]
        public float breathAmplitude = 0.07f;
        [Tooltip("Zemin aramasında yok sayılan katmanlar.")]
        public LayerMask groundMask = ~((1 << 2) | (1 << 10));

        [Header("Hız (atılım yürüyüşü)")]
        [Tooltip("Devriye: rotada yürürken. Ortalama 1.6 m/s (kırmızı), 2.0 (siyah).")]
        public MoveProfile patrol = new MoveProfile(4.5f, 0.30f, 0.55f);
        [Tooltip("Araştırma: gürültüye, son görülen yere, kuşatmaya giderken. Ortalama 2.4 (kırmızı), 3.0 (siyah).")]
        public MoveProfile investigate = new MoveProfile(5.0f, 0.30f, 0.30f);
        [Tooltip("Kovalama. Ortalama 3.1 m/s (kırmızı, oyuncu koşusu 3.41'in altı), 4.2 (siyah, koşu ile depar 5.96 arası).")]
        public MoveProfile chase = new MoveProfile(5.5f, 0.35f, 0.27f);
        [Tooltip("Odak sırasında korunan oyuncuya süzülme: tek düz hız, atılım yok.")]
        public MoveProfile focusApproach = new MoveProfile(1.4f, 1f, 0f);

        [Header("Dönüş")]
        [Tooltip("Gövde dönüş hızı (°/sn). Kırmızı 120, siyah 170.")]
        public float turnSpeed = 120f;
        [Tooltip("Kovalamada gövde dönüş hızı (°/sn). Yüksek = köşelerde takılmaz.")]
        public float chaseTurnSpeed = 360f;
        [Tooltip("Kovalamada yön hatası bu açının (°) üstünde yavaşlamaya başlar. 70 = köşelerde hız korunur.")]
        public float chaseSlowTurnAngle = 70f;
        [Tooltip("Kovalamada yön hatası bu açıda (°) hız sıfıra iner. 170 = yalnız neredeyse tam geri dönüşte durur.")]
        public float chaseStopTurnAngle = 170f;
        [Tooltip("Yol köşesine bu kadar (m) kala yay çizerek dönmeye başlar.")]
        public float cornerRadius = 1.5f;
        [Tooltip("Yön hatası bu açının (°) üstünde yavaşlamaya başlar; ani 180° dönüş olmaz.")]
        public float slowTurnAngle = 35f;
        [Tooltip("Yön hatası bu açıda (°) neredeyse durup döner.")]
        public float stopTurnAngle = 125f;
        [Tooltip("Hedefe bu kadar (m) kala varmış sayılır.")]
        public float arriveDistance = 0.45f;
        [Tooltip("Gözün (kafanın) dönüş hızı (°/sn): tarama ve bakış.")]
        public float gazeTurnSpeed = 240f;

        [Header("Yol")]
        [Tooltip("NavMesh üzerinde en yakın nokta aranırken en çok bu kadar (m) uzağa bakılır.")]
        public float navSampleRange = 4f;
        [Tooltip("Kovalamada yolu yeniden hesaplama aralığı (s).")]
        public float chaseRepathInterval = 0.3f;
        [Tooltip("Yol köşeleri arası engel taramasının küre yarıçapı (m).")]
        public float avoidRadius = 0.4f;
        [Tooltip("Ajanlar arası en küçük ayrışma mesafesi (m).")]
        public float separationDistance = 1.8f;
        [Tooltip("Ayrışma itme hızı (m/s) mesafe sıfırken.")]
        public float separationSpeed = 2.4f;
        [Tooltip("NavMesh'ten bu kadar (m) uzağa düşerse en yakın NavMesh noktasına geri çekilir.")]
        public float offMeshSnapDistance = 1.6f;

        [Header("Tarama (rota noktasında durup bakma)")]
        [Tooltip("Rota noktasındaki bekleme süresi çarpanı. Kırmızı 1, siyah ≈ 0.59 (3.25 / 5.5 sn).")]
        public float dwellScale = 1f;
        [Tooltip("Bekleme süresine eklenen rastgele sapma, ± (s). Kırmızı 0.5, siyah 0.25.")]
        public float dwellJitter = 0.5f;
        [Tooltip("Bir tarama turunun süresi (s): sağa git, bekle, sola git, bekle. Kırmızı 3.2, siyah 1.6.")]
        public float scanPeriod = 3.2f;
        [Tooltip("Taramanın uçlarında bekleme (s). Gerçekten bakıyormuş gibi.")]
        public float scanEndHold = 0.6f;

        [Header("Odak")]
        [Tooltip("Şüphelenince odak süresi (s). Varsayılan 2.5 (K-36 madde 4).")]
        public float focusDuration = 2.5f;
        [Tooltip("Fanus açıkken kaçıncı fark edilişte fanus artık korumaz (2 = ikinci kez fark edince öldürür).")]
        public int fanusluFarkOlumSayisi = 2;
        [Tooltip("Korunan oyuncuya en çok bu kadar (m) yaklaşır.")]
        public float focusApproachDistance = 3f;
        [Tooltip("Odak biter bitmez yeniden odaklanmamak için bekleme (s).")]
        public float focusCooldown = 1.5f;

        [Header("Alarm")]
        [Tooltip("Tespit ile kovalama arasındaki tepki süresi (s). Haksız ani ölümü önler.")]
        public float alertDuration = 0.45f;
        [Tooltip("Tespitten sonra kilitlenen ölüm atılışının toplam süresi (s). Telgraf bu sürenin içindedir.")]
        [Min(0.2f)] public float killDashTime = 2f;
        [Tooltip("Ölüm atılışının en düşük hızı (m/s). Kalan süre daha yavaş gerektirse bile bu hızın altına inmez.")]
        [Min(0.1f)] public float killDashMinSpeed = 8f;
        [Tooltip("Ölüm atılışının telgraf süresi (s): kilitlenip şişer, sonra uçar. Toplam sürenin içinden sayılır.")]
        [Min(0f)] public float killDashTelegraph = 0.3f;
        [Tooltip("Alarmda kamera darbesi (0–1).")]
        public float alertJolt = 0.15f;
        [Tooltip("Alarm haberinin gruba ulaşma gecikmesi (s). Kovan zihni değil.")]
        public float squadNewsDelay = 0.6f;

        [Header("Kovalama")]
        [Tooltip("En çok bu kadar (s) kovalar; 0 = sınırsız (siyah). Kırmızı 10.")]
        public float chaseDuration = 10f;
        [Tooltip("Oyuncuyu bu kadar (s) görmezse ve tahmin noktasına varırsa aramaya geçer. Kırmızı 2, siyah 3.")]
        public float loseSightTime = 2f;
        [Tooltip("Görüş kesilince son hız vektörü bu kadar (s) ileri uzatılıp tahmin noktası bulunur.")]
        public float predictTime = 1.5f;
        [Tooltip("Kovalama süre sınırına (chaseDuration) ulaşıp vazgeçince bu kadar (s) yeniden alarma geçmez; oyuncu 'dibinde' (nearSenseRadius) değilse. Oyuncu hâlâ görünür olsa bile hemen yeniden kovalamasın.")]
        public float giveUpCooldown = 4f;
        [Tooltip("Atılma başlatma mesafesi (m).")]
        public float lungeRange = 2.4f;
        [Tooltip("Saldırı jetonu başkasındayken oyuncuyu bu mesafede (m) yandan çevreler.")]
        public float flankDistance = 4f;
        [Tooltip("Çevreleme açısı (°): oyuncu → gözcü doğrusundan sapma.")]
        public float flankAngle = 80f;

        [Header("Atılma")]
        [Tooltip("Telgraf süresi (s): geri çekilip şişer. Oyuncunun kaçması için pay.")]
        public float lungeTelegraph = 0.35f;
        [Tooltip("Atılma süresi (s).")]
        public float lungeStrike = 0.25f;
        [Tooltip("Telgrafın sonunda oyuncu atılma menzilinin bu katından uzaktaysa ıskalar.")]
        public float lungeMissFactor = 1.4f;
        [Tooltip("Yakalama yarıçapı (m, yatay).")]
        public float catchRadius = 1.0f;
        [Tooltip("Yakalama dikey payı (m, göğüs ile çekirdek arası).")]
        public float catchHeight = 1.8f;
        [Tooltip("Yakınlık ölümü (m, yatay): gözcü bu kadar yaklaşınca fanusu açık olmayan oyuncu ölür. 0 = kapalı. Saklanma alanında çömelen oyuncu bundan etkilenmez.")]
        public float proximityKillRadius = 1f;
        [Tooltip("Atılmadan sonra yeniden atılmadan önce bekleme (s).")]
        public float lungeCooldown = 1.2f;
        [Tooltip("Yakalayınca kamera darbesi (0–1).")]
        public float caughtJolt = 0.55f;

        [Header("Arama")]
        [Tooltip("Arama süresi (s). Kırmızı 6, siyah 10.")]
        public float searchDuration = 6f;
        [Tooltip("Bir arama noktasında bu kadar (s) bakınca bir sonraki noktaya geçer.")]
        public float searchLegTime = 3.5f;
        [Tooltip("Araştırma noktasında tarama süresi (s).")]
        public float investigateScanTime = 3f;
        [Tooltip("Arama noktası adaylarının son bilinen konuma en çok uzaklığı (m).")]
        public float searchRadius = 10f;

        [Header("Yeşil küre (K-28)")]
        [Tooltip("Küre çarpışma yarıçapı (m). Kırmızı 1.6, siyah 2.0.")]
        public float orbHitRadius = 1.6f;
        [Tooltip("Vuruşta zaman donması (gerçek s).")]
        public float hitStopTime = 0.06f;
        [Tooltip("Donma sırasında zaman ölçeği.")]
        public float hitStopScale = 0.1f;

        [Header("Ürkme (lider vurulunca kırmızılar)")]
        [Tooltip("Ürkme süresi (s).")]
        public float shakenDuration = 6f;
        [Tooltip("Ürkmüşken hız çarpanı.")]
        public float shakenSpeedFactor = 0.7f;
        [Tooltip("Ürkmüşken farkındalık dolum çarpanı.")]
        public float shakenAwarenessFactor = 0.6f;

        [Header("Diriliş")]
        [Tooltip("Oyuncu ölüp dirilince algının dolmadığı lütuf süresi (s).")]
        public float respawnGrace = 3f;

        [Header("Ses (diegetik telgraf)")]
        [Tooltip("Şüphe arttıkça döngü sesinin perde aralığı: 1.0 (sakin) → bu değer (tespite yakın).")]
        public float idlePitchMax = 1.25f;

        public float AverageChaseSpeed => chase.AverageSpeed;

        private void OnValidate()
        {
            float avg = chase.AverageSpeed;
            if (type == SentinelType.Red && avg >= PlayerRunSpeed)
                Debug.LogWarning($"[SentinelSettings] {name}: kırmızı kovalama ortalaması {avg:F2} m/s, oyuncu koşusu {PlayerRunSpeed} m/s'nin altında olmalı.", this);
            if (type == SentinelType.Black && (avg <= PlayerRunSpeed || avg >= PlayerSprintSpeed))
                Debug.LogWarning($"[SentinelSettings] {name}: siyah kovalama ortalaması {avg:F2} m/s, koşu ({PlayerRunSpeed}) ile depar ({PlayerSprintSpeed}) arasında olmalı.", this);
        }
    }
}
