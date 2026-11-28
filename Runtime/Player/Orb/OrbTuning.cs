using System;
using System.Collections.Generic;
using UnityEngine;

namespace Velum.Player
{
    [CreateAssetMenu(fileName = "OrbTuning", menuName = "Velum/Orb Tuning")]
    public class OrbTuning : ScriptableObject
    {
        [Header("Atış")]
        [Tooltip("Kürenin uçuş hızı (m/s). Düz çizgi, yerçekimi yok.")]
        public float projectileSpeed = 28f;
        [Tooltip("Menzil (m); sonra söner.")]
        public float maxDistance = 40f;
        [Tooltip("Çarpışma yarıçapı (m).")]
        public float projectileRadius = 0.25f;
        [Tooltip("İki atış arası (s). Avuçtaki küre bu sürede yeniden büyür.")]
        public float cooldown = 0.6f;
        [Tooltip("Atış gürültüsü (m). Efendi duyar.")]
        public float castNoiseRadius = 6f;
        [Tooltip("Küreyi durduran katmanlar. Oyuncu katmanı kodda ayrıca çıkarılır.")]
        public LayerMask blockers = Physics.DefaultRaycastLayers;

        [Header("Kıvılcım (K-28b)")]
        [Tooltip("Avuçta taşınan en çok kıvılcım. Her atış 1 harcar.")]
        public int maxSparks = 3;
        [Tooltip("Kayıt yoksa oyuna bu kadar kıvılcımla başlanır (tutorial'daki 2).")]
        public int startSparks = 2;
        [Tooltip("Açıksa gizli (çömelmiş ya da saklanma alanında) durunca süreyle kıvılcım dolar. G8: kapalı.")]
        public bool hideRechargeEnabled = false;
        [Tooltip("Gizli (çömelmiş ya da saklanma alanında) bu kadar (s) durulunca 1 kıvılcım dolar. Yalnız gizlenme dolumu açıkken geçerli.")]
        public float hideRechargeTime = 2.5f;
        [Tooltip("Boss arenasında: arenaya girişte, ölüp doğunca ve stok 0 olup bekleme bitince verilen kıvılcım sayısı (2026-11-26: 1; 2 veriyordu). Gizlenmek gerekmez.")]
        public int bossClip = 1;
        [Tooltip("Boss arenasında dolum beklemeleri (s), sırayla döner: 10, 15, 10, 15… Spam yapılamaz.")]
        public float[] bossReloadTimes = { 10f, 15f };

        [Header("Yeşil küre hakkı (tutorial dışı, toplam 3)")]
        [Tooltip("Hak verilen checkpoint sıraları: oyuncu bu kadar FARKLI checkpoint'e değince hak verilir. 2026-11-20: 10. (Monolight kuş geçişi önü) ve 25. (Mesa balkonu) iptal, yalnız 45. kaldı.")]
        public int[] grantAtCheckpointCounts = { };
        [Tooltip("Hediye tavanı: her hediye (checkpoint, sinematik, hak) yalnız +1 verir ve stok bu sayıyı aşmaz.")]
        [Min(1)] public int grantFillTo = 1;
        [Tooltip("Gizli geçiş ödülü açık mı. Kapalı: dumanın yanından geçmek kıvılcım vermez.")]
        public bool stealthPassEnabled = false;

        [Header("Takılma yardımı (M2/M4)")]
        [Tooltip("Aynı checkpoint'te kaç ölümde teselli küresi verilir.")]
        [Min(1)] public int takilmaOlumEsigi = 4;
        [Tooltip("Oyun boyunca en fazla kaç teselli küresi verilir.")]
        [Min(0)] public int takilmaKureHakki = 2;
        [Tooltip("Takıldın yazısı kaçıncı ölümde (aynı checkpoint) çıkar.")]
        [Min(1)] public int takilmaNotuEsigi = 3;

        [Header("Düşman ödülü (2026-11-26)")]
        [Tooltip("Yeşil küreyle bu kadar Gözcü / küçük duman öldürünce +1 küre (tavan grantFillTo; tavandaysa sayaç bekler). Öğretici duman, Efendi ve boss sayılmaz; arenada kapalı. 0 = kapalı.")]
        [Min(0)] public int dusmanOduluEsigi = 3;

        [Header("Gizli geçiş ödülü (G8)")]
        [Tooltip("Bir dumanın bu kadar (m) yakınına girmeden geçiş başlamaz.")]
        public float stealthPassNear = 10f;
        [Tooltip("Dumanın yanından fark edilmeden bu kadar (m) uzaklaşınca geçiş sayılır.")]
        public float stealthPassFar = 25f;
        [Tooltip("Kaç gizli geçişte 1 kıvılcım verilir.")]
        public int stealthPassesPerSpark = 2;

        [Header("Yeşil güç (rastgele armağan)")]
        [Tooltip("Açıksa oyuncuya rastgele aralıklarla +1 kıvılcım gelir ve belinde yeşil parçacık dolanır. G8: kapalı.")]
        public bool giftEnabled = false;
        [Tooltip("Yeşil güç en erken bu kadar (s) sonra gelir.")]
        public float giftMinInterval = 20f;
        [Tooltip("Yeşil güç en geç bu kadar (s) sonra gelir.")]
        public float giftMaxInterval = 40f;
        [Tooltip("Checkpoint'e her varışta kıvılcım en az bu sayıya tamamlanır.")]
        [Min(0)] public int checkpointMinSparks = 0;
        [Tooltip("Yeşil parçacık efektinin süresi (s).")]
        public float giftEffectTime = 2.5f;
        [Tooltip("Belin etrafında dolanan halkanın yarıçapı (m).")]
        public float giftRingRadius = 0.45f;
        [Tooltip("Belin etrafındaki dolanma hızı (rad/s).")]
        public float giftOrbitSpeed = 3.5f;

        [Header("Nişan yardımı")]
        [Tooltip("Bu açıdaki (°) hedefe hafifçe döner. 0 = kapalı.")]
        public float assistAngle = 8f;
        [Tooltip("En çok dönüş hızı (°/s).")]
        public float assistTurnRate = 90f;
        [Tooltip("Atış anında ekran ortasından bu açıdaki (°) dumana doğrudan nişan alınır (mıknatıs). 0 = kapalı.")]
        public float aimMagnetAngle = 12f;

        [Header("Avuç")]
        [Tooltip("Avuç küresinin bağlı olduğu parmak kemiği (sağ el altında aranır). Küre bu kemiğe yapışık durur, hiç şaşmaz. Boşsa eski el çapası kullanılır.")]
        public string palmKemigi = "c_middle1.r";
        [Tooltip("Kürenin (Core) kemiğe göre yerel konumu (m). Play'de Hierarchy'de EL_AYARI_YesilKure'ye (ya da PalmOrb/Core'a) World Placement yapıştırınca otomatik yazılır.")]
        public Vector3 palmKemikOfset = new Vector3(0.03f, 0.03f, -0.03f);
        [Tooltip("Core'un kemiğe göre yerel dönüşü. EL_AYARI_YesilKure ile otomatik yazılır.")]
        public Quaternion palmKemikDonus = Quaternion.identity;
        [Tooltip("Core'un yerel ölçeği (World Placement'taki scale). 1 = palmSize boyu.")]
        public Vector3 palmCoreOlcek = Vector3.one;
        [Tooltip("Açıksa nişan (sağ tık basılı) süresince küre her seferinde oyuncuya göre aynı noktada (palmSabitKonum) durur. Kapalıysa her zaman kemikteki EL_AYARI noktasında.")]
        public bool palmSabit = true;
        [Tooltip("Nişandaki sabit küre konumu, oyuncu köküne göre yerel (x sağ, y yukarı, z ileri; m). 2026-11-20 Emirhan'ın Core konumu (Homestead'de dünya 0.082, 0.933, 9.064).")]
        public Vector3 palmSabitKonum = new Vector3(0.082f, 0.83f, -0.436f);
        [Tooltip("Küre gövde ekseninden (oyuncu kökü) yatayda en az bu kadar (m) uzak durur; sağa-sola yürürken kıyafete girmez. 0 = kapalı.")]
        public float palmGovdeBosluk = 0.32f;
        [Tooltip("Sağ el kemiğine göre yerel konum (taşın tutuşuyla aynı).")]
        public Vector3 palmOffset = new Vector3(0.08f, 0.04f, 0.02f);
        [Tooltip("Avuç içi yönü, sağ el kemiği yerel uzayında (birim vektör). 'Atış Bırakma Karesini Ölç' menüsü kemiklerden hesaplar.")]
        public Vector3 palmNormalLocal = new Vector3(0f, -1f, 0f);
        [Tooltip("Küre avuç içinden bu kadar (m) uzakta süzülür (avucun içine gömülmez).")]
        public float palmHoverDistance = 0.11f;
        [Tooltip("Avuç küresinin ele yetişme süresi (s). El hızlı gidince küre bir tık geriden gelir.")]
        public float palmFollowTime = 0.045f;
        [Tooltip("Avuç küresinin dikey salınım genliği (m).")]
        public float palmBobAmplitude = 0.008f;
        [Tooltip("Avuç küresinin salınım hızı (Hz).")]
        public float palmBobHz = 1.6f;
        [Tooltip("Fırlatılan kürenin ilk karelerde elin hareket yönüne uyum süresi (s). Sonra hedefe düz uçar.")]
        public float launchAlignTime = 0.08f;
        [Tooltip("İlk karede el hareket yönünün nişan yönüne karışma oranı (0 = hiç, 1 = tamamen el yönü).")]
        [Range(0f, 1f)] public float launchHandDirInfluence = 0.35f;
        [Tooltip("Avuçtaki kürenin çapı (m). Kıvılcım sayısına göre ölçeklenir (sayaç yok, boy sayar).")]
        public float palmSize = 0.22f;
        [Tooltip("Avuçta doğma süresi (s).")]
        public float palmGrowTime = 0.18f;

        [Header("Görüntü")]
        [Tooltip("Uçan kürenin çapı (m).")]
        public float projectileSize = 0.35f;
        [Tooltip("Metre başına iz lekesi.")]
        public float trailRatePerMeter = 6f;
        [Tooltip("İz lekesi ömrü (s).")]
        public float trailLifetime = 0.35f;
        [Tooltip("İz lekesi çapı (m).")]
        public float trailSize = 0.22f;
        [Tooltip("Çarpınca saçılan leke sayısı.")]
        public int impactBurst = 18;
        [Tooltip("Kalp (#FFF4DC).")]
        public Color coreColor = new Color(1f, 0.9569f, 0.8627f);
        [Tooltip("Gövde (#8DB64C).")]
        public Color bodyColor = new Color(0.5529f, 0.7137f, 0.2980f);
        [Tooltip("Kenar (#2E6A3E).")]
        public Color rimColor = new Color(0.1804f, 0.4157f, 0.2431f);

        [Header("Işık")]
        [Tooltip("Küre ışığı (#8DB64C).")]
        public Color lightColor = new Color(0.5529f, 0.7137f, 0.2980f);
        [Tooltip("Avuç ışığı şiddeti.")]
        public float palmLightIntensity = 1.2f;
        [Tooltip("Avuç ışığı menzili (m).")]
        public float palmLightRange = 1.5f;
        [Tooltip("Uçan küre ışığı şiddeti.")]
        public float projectileLightIntensity = 2.5f;
        [Tooltip("Uçan küre ışığı menzili (m).")]
        public float projectileLightRange = 4f;

        [Header("Kamera")]
        [Tooltip("Duman vurulunca kamera darbesi (0–1).")]
        public float hitJolt = 0.25f;

        [Header("Taş el ayarları")]
        [Tooltip("Taş başına elde duruş (c_middle1.r kemiğine göre yerel). Play'de EL_AYARI_Tas_* nesnesine ya da elde tutulan taşa World Placement yapıştırınca otomatik yazılır. Kaydı olmayan taş eski hesapla durur.")]
        public List<TasElAyari> tasElAyarlari = new List<TasElAyari>();
        [Tooltip("Açıksa kendi kaydı olmayan TÜM taşlar elde 'Tüm taşlar' değerleriyle durur.")]
        public bool tasHepsiAcik;
        [Tooltip("Kendi kaydı olmayan tüm taşların elde duruşu (c_middle1.r kemiğine göre yerel). 'tas' adı kullanılmaz.")]
        public TasElAyari tasHepsi = new TasElAyari { tas = "HEPSİ" };

        public TasElAyari TasAyariBul(string anahtar)
        {
            TasElAyari tam = TasAyariBulTam(anahtar);
            if (tam != null) return tam;
            return tasHepsiAcik ? tasHepsi : null;
        }

        public TasElAyari TasAyariBulTam(string anahtar)
        {
            if (string.IsNullOrEmpty(anahtar)) return null;
            for (int i = 0; i < tasElAyarlari.Count; i++)
                if (tasElAyarlari[i] != null && tasElAyarlari[i].tas == anahtar) return tasElAyarlari[i];
            return null;
        }

        private void OnValidate()
        {
            projectileSpeed = Mathf.Max(1f, projectileSpeed);
            maxDistance = Mathf.Max(1f, maxDistance);
            projectileRadius = Mathf.Max(0.05f, projectileRadius);
            cooldown = Mathf.Max(0.05f, cooldown);
            maxSparks = Mathf.Max(1, maxSparks);
            startSparks = Mathf.Clamp(startSparks, 0, Mathf.Max(1, maxSparks));
            hideRechargeTime = Mathf.Max(0.5f, hideRechargeTime);
            bossClip = Mathf.Clamp(bossClip, 1, Mathf.Max(1, maxSparks));
            stealthPassNear = Mathf.Max(0.5f, stealthPassNear);
            stealthPassFar = Mathf.Max(stealthPassNear + 1f, stealthPassFar);
            stealthPassesPerSpark = Mathf.Max(1, stealthPassesPerSpark);
            takilmaOlumEsigi = Mathf.Max(1, takilmaOlumEsigi);
            takilmaKureHakki = Mathf.Max(0, takilmaKureHakki);
            takilmaNotuEsigi = Mathf.Max(1, takilmaNotuEsigi);
            giftMinInterval = Mathf.Max(1f, giftMinInterval);
            giftMaxInterval = Mathf.Max(giftMinInterval, giftMaxInterval);
            giftEffectTime = Mathf.Max(0.5f, giftEffectTime);
            giftRingRadius = Mathf.Max(0.1f, giftRingRadius);
            palmSize = Mathf.Max(0.05f, palmSize);
            palmGrowTime = Mathf.Max(0.05f, palmGrowTime);
            if (palmNormalLocal.sqrMagnitude < 0.0001f) palmNormalLocal = Vector3.down;
            palmNormalLocal.Normalize();
            palmHoverDistance = Mathf.Max(0f, palmHoverDistance);
            palmFollowTime = Mathf.Max(0.001f, palmFollowTime);
            palmBobAmplitude = Mathf.Max(0f, palmBobAmplitude);
            launchAlignTime = Mathf.Max(0f, launchAlignTime);
            projectileSize = Mathf.Max(0.05f, projectileSize);
            trailRatePerMeter = Mathf.Max(0f, trailRatePerMeter);
            trailLifetime = Mathf.Max(0.05f, trailLifetime);
            trailSize = Mathf.Max(0.05f, trailSize);
            impactBurst = Mathf.Max(0, impactBurst);
        }
    }

    [Serializable]
    public class TasElAyari
    {
        [Tooltip("Taşın adı ve ilk konumu (aynı adlı taşlar konumla ayrılır).")]
        public string tas;
        [Tooltip("Taş kökünün kemiğe göre yerel konumu (m).")]
        public Vector3 konum;
        [Tooltip("Taş kökünün kemiğe göre yerel dönüşü.")]
        public Quaternion donus = Quaternion.identity;
        [Tooltip("Taş kökünün eldeki yerel ölçeği (World Placement'taki scale).")]
        public Vector3 olcek = Vector3.one;
    }
}
