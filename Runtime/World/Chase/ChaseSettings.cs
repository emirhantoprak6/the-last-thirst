using UnityEngine;

namespace Velum.World
{
    [CreateAssetMenu(fileName = "ChaseSettings", menuName = "Velum/Chase Settings")]
    public class ChaseSettings : ScriptableObject
    {
        [Tooltip("Kovalama sistemi açık mı? Kapalıyken K tuşu ve başlatıcılar hiçbir şey yapmaz.")]
        public bool chaseEnabled = true;

        [Header("Doğuş (K-23: her yönden, telgraflı)")]
        [Tooltip("Doğuş telgrafı süresi (s), en az / en çok; her doğuşta arada rastgele seçilir. Duman bu sürede yerden kabarır " +
                 "ya da üstte toplanıp çöker, sonra harekete geçer. Oyuncuyu habersiz yakalamaz (S7).")]
        public Vector2 spawnTelegraphTime = new Vector2(0.6f, 1f);
        [Tooltip("Doğuş telgrafı başında kamera darbesi (0–1): duman görüş dışında doğsa da hissedilir.")]
        public float spawnJolt = 0.12f;
        [Tooltip("Duman çekirdeğinin oyuncunun ayak hizasından yüksekliği (m).")]
        public float hoverHeight = 1.1f;

        [Header("Doğuş yönü ağırlıkları (göreli olasılık, 0 = hiç)")]
        [Tooltip("Arkadan (yerden kabarır).")]
        public float weightBehind = 4f;
        [Tooltip("Sağdan (yerden kabarır).")]
        public float weightRight = 2f;
        [Tooltip("Soldan (yerden kabarır).")]
        public float weightLeft = 2f;
        [Tooltip("Üstten (yukarıda toplanır, çöker).")]
        public float weightAbove = 1f;
        [Tooltip("Aşağıdan (ayak hizasının altından kabarır).")]
        public float weightBelow = 1f;

        [Header("Doğuş mesafeleri")]
        [Tooltip("Arkadan: oyuncunun kaç metre arkasında doğar.")]
        public float spawnDistance = 14f;
        [Tooltip("Sağ/sol: oyuncunun kaç metre yanında doğar.")]
        public float sideDistance = 11f;
        [Tooltip("Sağ/sol: doğuş noktası bu kadar (m) geride kalır; duman çaprazdan gelir, önü kesmez.")]
        public float sideBackOffset = 3f;
        [Tooltip("Üstten: toplanma noktasının oyuncunun ayak hizasından yüksekliği (m).")]
        public float aboveHeight = 8f;
        [Tooltip("Üstten: toplanma noktası oyuncunun bu kadar (m) arkasında; tam tepeye düşmez.")]
        public float aboveBackOffset = 5f;
        [Tooltip("Üstten: telgrafta toplanırken kaç metre alçalır (çökme başlangıcı).")]
        public float aboveSinkDistance = 2f;
        [Tooltip("Aşağıdan: oyuncudan yatay uzaklık (m).")]
        public float belowDistance = 9f;
        [Tooltip("Aşağıdan: ayak hizasının kaç metre altından kabarmaya başlar.")]
        public float belowDepth = 4f;
        [Tooltip("Aşağıdan: yatay yön oyuncunun arkasından en çok bu açıyla (°) sapar; önden gelmez.")]
        [Range(0f, 90f)] public float belowSpreadAngle = 70f;

        [Header("Takip")]
        [Tooltip("Başlangıç takip hızı (m/s). Koşu ≈ 5.8, depar ≈ 6.2.")]
        public float baseSpeed = 5.2f;
        [Tooltip("Zamanla ulaşılan en yüksek takip hızı (m/s). Deparın hemen altı: durmak = yakalanmak.")]
        public float maxSpeed = 6.0f;
        [Tooltip("baseSpeed → maxSpeed geçiş süresi (s).")]
        public float rampTime = 18f;
        [Tooltip("Oyuncu bu mesafeden (m) uzaksa duman hızlanarak arayı kapatır (hep ensende).")]
        public float catchUpDistance = 18f;
        [Tooltip("Arayı kapatma hızı (m/s).")]
        public float catchUpSpeed = 9.5f;
        [Tooltip("Hız değişim ivmesi (m/s²).")]
        public float acceleration = 10f;
        [Tooltip("Oyuncunun izine nokta bırakma aralığı (m). Duman bu izi takip eder (uçurumda süzüldüysen o da süzülür).")]
        public float trailSpacing = 0.5f;
        [Tooltip("İz halkasının kapasitesi (nokta).")]
        public int trailCapacity = 512;
        [Tooltip("Bu mesafeden (m) yakınsa iz bırakılır, doğrudan oyuncuya gider.")]
        public float directSeekDistance = 7f;

        [Header("Ölüm atılışı (kilitlenme)")]
        [Tooltip("Duman oyuncuyu görünce kilitlenir ve bu süre (s) içinde göğsüne uçar. Telgraf bu sürenin içindedir.")]
        [Min(0.2f)] public float killDashTime = 2f;
        [Tooltip("Ölüm atılışının en düşük hızı (m/s). Kalan süre daha yavaş gerektirse bile bu hızın altına inmez.")]
        [Min(0.1f)] public float killDashMinSpeed = 8f;
        [Tooltip("Kilitlenme telgrafı (s): duman toplanıp şişer, sonra uçar. Toplam sürenin içinden sayılır.")]
        [Min(0f)] public float killDashTelegraph = 0.3f;

        [Header("Atılma (arcade)")]
        [Tooltip("Bu mesafeye (m) girince duman toplanır ve ileri atılır. Yana kaçarak sıyrılırsın.")]
        public float lungeTriggerDistance = 6f;
        [Tooltip("Atılmadan önce toplanma (uyarı) süresi (s).")]
        public float lungeTelegraphTime = 0.45f;
        [Tooltip("Toplanırken hız çarpanı.")]
        [Range(0f, 1f)] public float telegraphSpeedFactor = 0.3f;
        [Tooltip("Atılma süresi (s).")]
        public float lungeDuration = 0.35f;
        [Tooltip("Atılma hızı (m/s).")]
        public float lungeSpeed = 12f;
        [Tooltip("İki atılma arası bekleme (s).")]
        public float lungeCooldown = 2.6f;
        [Tooltip("Atılma yönü oyuncunun hareketini ne kadar önden kestirir (s).")]
        public float lungeLead = 0.2f;

        [Header("Yakalama")]
        [Tooltip("Yatay yakalama yarıçapı (m).")]
        public float catchRadius = 1.3f;
        [Tooltip("Dikey yakalama payı (m).")]
        public float catchHeight = 1.6f;

        [Header("Yok etme (K-28: yeşil küre, tek vuruş)")]
        [Tooltip("Küre çarpışma yarıçapı (m).")]
        public float orbHitRadius = 1.2f;
        [Tooltip("Yok edilince kamera darbesi (0–1).")]
        public float banishJolt = 0.45f;

        [Header("Renk (K-28: düşman kırmızı)")]
        [Tooltip("Çekirdek (#1A0F14).")]
        public Color coreColor = new Color(0.1020f, 0.0588f, 0.0784f);
        [Tooltip("Gövde (#A8452E).")]
        public Color bodyColor = new Color(0.6588f, 0.2706f, 0.1804f);
        [Tooltip("Kenar (#D2412C zinober).")]
        public Color rimColor = new Color(0.8235f, 0.2549f, 0.1725f);

        [Header("Bitiş")]
        [Tooltip("Kovalama süresi (s). Bu kadar dayanırsan duman dağılır. Tetikte süre verilmemişse kullanılır.")]
        public float chaseDuration = 18f;
        [Tooltip("Oyuncu bu mesafeye (m) kaçarsa duman dağılır.")]
        public float escapeDistance = 60f;
        [Tooltip("Duman, görüş menzilindeki oyuncuyu (örtü arkası, saklanma alanında çömelme) bu kadar saniye göremezse vazgeçip dağılır (K-23, K-36). 0 = vazgeçmez.")]
        public float hideGiveUpTime = 2.5f;
        [Tooltip("Dumanın görme profili (Settings/Sentinels/Algi_Duman.asset): görüş menzili ve engeller. Boşsa eski kural: yalnız saklanma alanındaki (HideZone) oyuncuyu bırakır.")]
        public Velum.World.Sentinels.PerceptionSettings sight;
        [Tooltip("Dağılma süresi (s).")]
        public float dissipateTime = 1.5f;

        [Header("Baskı (kamera darbesi)")]
        [Tooltip("Bu mesafeden (m) yakınken kamera kalp atışı gibi darbe alır.")]
        public float pulseDistance = 12f;
        [Tooltip("Uzakta darbe aralığı (s).")]
        public float pulseIntervalFar = 1.1f;
        [Tooltip("Dibindeyken darbe aralığı (s).")]
        public float pulseIntervalNear = 0.35f;
        [Tooltip("Uzakta darbe şiddeti (0–1).")]
        public float pulseStrengthFar = 0.05f;
        [Tooltip("Dibindeyken darbe şiddeti (0–1).")]
        public float pulseStrengthNear = 0.22f;
        [Tooltip("Yakalanınca kamera darbesi (0–1).")]
        public float caughtJolt = 0.6f;

        [Header("Duman (parçacık)")]
        [Tooltip("Gövde lekesi üretimi, oyuncu uzaktayken (adet/s).")]
        public float bodyRateFar = 28f;
        [Tooltip("Gövde lekesi üretimi, oyuncu dibindeyken (adet/s).")]
        public float bodyRateNear = 70f;
        [Tooltip("Hareket ettikçe arkada bırakılan leke (adet/m).")]
        public float bodyRateOverDistance = 4f;
        [Tooltip("Gövde lekesi boyu (m) en az / en çok.")]
        public Vector2 bodySize = new Vector2(1.0f, 2.4f);
        [Tooltip("Gövde lekesi ömrü (s) en az / en çok.")]
        public Vector2 bodyLifetime = new Vector2(0.9f, 1.5f);
        [Tooltip("Gövde kütlesinin yarıçapı (m).")]
        public float bodyRadius = 0.9f;
        [Tooltip("Kıvılcım/uzantı üretimi (adet/s) uzak / yakın.")]
        public Vector2 wispRate = new Vector2(18f, 60f);
        [Tooltip("Atılmada ve yakalamada fışkıran uzantı sayısı.")]
        public int burstCount = 45;

        private void OnValidate()
        {
            trailCapacity = Mathf.Max(32, trailCapacity);
            trailSpacing = Mathf.Max(0.1f, trailSpacing);
            spawnTelegraphTime.x = Mathf.Max(0.05f, spawnTelegraphTime.x);
            spawnTelegraphTime.y = Mathf.Max(spawnTelegraphTime.x, spawnTelegraphTime.y);
            lungeTelegraphTime = Mathf.Max(0.05f, lungeTelegraphTime);
            lungeDuration = Mathf.Max(0.05f, lungeDuration);
            orbHitRadius = Mathf.Max(0.3f, orbHitRadius);
            dissipateTime = Mathf.Max(0.1f, dissipateTime);
            rampTime = Mathf.Max(0.1f, rampTime);
            pulseDistance = Mathf.Max(0.5f, pulseDistance);
        }
    }
}
