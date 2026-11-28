using UnityEngine;

namespace Velum.Player
{
    [CreateAssetMenu(fileName = "PlayerTuning", menuName = "Velum/Player/Tuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Giriş & Yumuşatma")]
        [Tooltip("Move input'u ne kadar sürede hedef değere ulaşır (s). 0.12 = ağırlık hissi.")]
        public float inputSmoothTime = 0.12f;

        [Header("Hareket Hızları (m/s) — Bölüm 16.1")]
        [Tooltip("Yürüme hızı (m/s). Kanon: ~1.8 m/s.")]
        public float walkSpeed = 1.8f;
        [Tooltip("Koşu hızı (m/s). Kanon: ~5.8 m/s.")]
        public float runSpeed = 5.8f;
        [Tooltip("Shift basılıyken yürümeden tam koşuya (Speed 0.3 → 1.0) geçiş süresi (s). Gövde momentumu toplama hissi — RDR2/TLOU ağırlık (K-18).")]
        public float accelerationTime = 0.65f;
        [Tooltip("Shift bırakılınca koşudan yürümeye (Speed 1.0 → 0.3) iniş süresi (s). Ani fren yerine adım adım yavaşlama (K-18).")]
        public float runToWalkTime = 0.4f;
        [Tooltip("Duruştan kalkışta ilk adımın ağırlık süresi (s). Bu sürede hız 0'dan yürümeye çıkar; A/D spam'inde karakter fırlamaz.")]
        public float startupTime = 0.15f;
        [Tooltip("Blend Tree'deki Walk eşiği (Speed parametresi). Controller'daki Walk threshold ile AYNI olmalı; hız↔animasyon eşlemesi buna dayanır.")]
        public float walkBlendThreshold = 0.3f;
        [Tooltip("Karakter gitmek istediği yöne ters bakarken (pivot) korunan hız oranı. 0.25 = hızın %25'i; gövde döndükçe 1'e çıkar.")]
        [Range(0f, 1f)] public float pivotMinSpeedFactor = 0.25f;
        [Tooltip("Yürüme hızının altındayken (kalkış, duruş, pivot) Locomotion animasyonunun en düşük oynatma hızı. Çok düşük = ağır çekim bacak, çok yüksek = ayak kayması.")]
        [Range(0.1f, 1f)] public float minLocomotionPlayRate = 0.4f;

        [Header("Depar (Shift basılı 3. kademe — K-18)")]
        [Tooltip("Depar hızı (m/s). 'Velum/Animation/Kubold Kurulum' SprintFwdLoop'un Average Velocity değerini yazar.")]
        public float sprintSpeed = 6.2f;
        [Tooltip("Blend Tree'deki Sprint eşiği (Speed). Controller ile AYNI olmalı; kurulum menüsü bu değeri kullanır.")]
        public float sprintBlendThreshold = 1.3f;
        [Tooltip("Shift basılı tam koşuya ulaştıktan sonra depara geçiş süresi (s). 0 = depar kapalı.")]
        public float sprintAccelerationTime = 1.6f;
        [Tooltip("Hareket ederken Shift bu süre (s) kesintisiz basılı tutulursa koşu kilitlenir; Shift bırakılsa da hareket girişi kesilene kadar koşulur. 0 = otomatik koşu kapalı.")]
        public float autoRunHoldTime = 3f;

        [Header("Pivot & Duruş Animasyonu (Kubold)")]
        [Tooltip("Keskin dönüşte 180° pivot klibinin oynaması için gereken en düşük hız (m/s). Altında sadece gövde döner.")]
        public float pivotAnimMinSpeed = 3.0f;
        [Tooltip("Pivot klibi oynarken 180° dönüşün süresi (s). Kurulum menüsü klip uzunluğundan hesaplar.")]
        public float pivotTurnDuration = 0.45f;

        [Header("Dönüş Hızları (Derece / Saniye) — Bölüm 11.3")]
        [Tooltip("Karakter dururken maksimum dönüş hızı.")]
        public float turnSpeedIdle = 360f;
        [Tooltip("Yürürken dönüş hızı.")]
        public float turnSpeedWalk = 300f;
        [Tooltip("Koşarken dönüş hızı.")]
        public float turnSpeedRun = 360f;
        [Tooltip("Keskin dönüşte pivot dönüş hızı çarpanı (ayak basıp hızlıca yeni yöne oturması için).")]
        public float sharpTurnSpeedMultiplier = 1.3f;
        [Tooltip("Keskin dönüş açısı eşiği (derece).")]
        public float sharpTurnAngleThreshold = 90f;

        [Header("Yerçekimi & Yere Yapışma — Bölüm 11.2")]
        [Tooltip("m/s² cinsinden yer çekimi. -9.81 havada yüzer hissi verir; kanon: -20.")]
        public float gravity = -20f;
        [Tooltip("Düz/eğimli zeminde ayakları yere yapıştırma hızı.")]
        public float groundStickVelocity = -2f;
        [Tooltip("Zemin LayerMask'i.")]
        public LayerMask groundLayer;

        [Header("Zemin Teması, Kenar Kayması & Snap")]
        [Tooltip("Kapsül tabanı ile zemin arasında bu kadar (m) boşluk varken hâlâ 'zeminde' sayılır. Büyük = havada iniş, kenarda asılı kalma; küçük = yokuşta zemin titremesi. Önerilen 0.05.")]
        public float groundContactTolerance = 0.05f;
        [Tooltip("Zemindeyken basamak/yokuş inişinde kapsülün zemine indirildiği (snap) en fazla düşüş (m). Bu kadar derin basamak/kaya çukuru kenarı da 'zemin' sayılır, kaydırmaz. stepOffset ile aynı tut: kaç cm çıkabiliyorsa o kadar insin. 0 = snap kapalı.")]
        public float groundSnapDistance = 0.35f;
        [Tooltip("Uçurum kenarında zemin temas noktası kapsül ekseninden yatayda en fazla bu kadar (m) uzakta olabilir; daha uzaksa (eksen boşluğun üstünde) karakter ayakta duramaz, dışa kayıp düşer. Küçük = kenardan erken düşer; büyük = boşluğun üstünde asılı kalır. Kapsül yarıçapının ~%40'ı.")]
        public float edgeStableDistance = 0.12f;
        [Tooltip("Uçurum köşesine ya da dik (slopeLimit üstü) yüzeye yaslanan kapsülün dışa/yokuş aşağı kayma hızı (m/s). 0 = kayma kapalı (eski davranış: köşede asılı kalır).")]
        public float edgeSlideSpeed = 2.5f;
        [Tooltip("Kenar kaymasının hızlanması ve sönmesi (m/s²). Küçük = kenarda kısa bir an tutunur (geri dönme şansı); büyük = anında kayar.")]
        public float edgeSlideAcceleration = 15f;
        [Tooltip("Havada inerken kapsül hareket yönündeki platform kenarına tünerse en fazla bu süre (s) düşüş durur ve kapsül kenarın üstüne kayar: kısa kalan atlayış kenarda asılı kalmaz/geri kaymaz. 0 = kapalı.")]
        public float airLandEdgeAssistTime = 0.3f;

        [Header("Zıplama — Bölüm 11.4")]
        [Tooltip("Koşarken zıplama yüksekliği (m).")]
        public float jumpHeightRun = 1.1f;
        [Tooltip("Dururken/yürürken zıplama yüksekliği (m).")]
        public float jumpHeightIdle = 0.9f;
        [Tooltip("Kenardan düşerken zıplama toleransı (s). Sayaç sağlam zeminin kaybedildiği kareden başlar (uçurum köşesine tünemek zemin sayılmaz). Kanon: 0.12.")]
        public float coyoteTime = 0.12f;
        [Tooltip("Yere inmeden önce basılan zıplamayı hatırlama süresi (s). Kanon: 0.12.")]
        public float jumpBufferTime = 0.12f;
        [Tooltip("Koşu hızı eşiği (Speed parametresine göre). Bu değerin üstü 'koşuyor' sayılır.")]
        public float runSpeedThreshold = 1.5f;
        [Tooltip("Bu hız üstünde koşarken input aniden kesilirse StopTrigger tetiklenir (Bölüm 11.3.6, kanon 0.8).")]
        public float stopSpeedThreshold = 0.8f;
        [Tooltip("Bu süreden kısa basılıp bırakılan hareket girişi 'tap' sayılır; hız eşiğine bakılmaksızın StopTrigger zorla tetiklenir (yarım adım / run-stop hissi).")]
        public float tapMaxHoldTime = 0.18f;
        [Tooltip("Havada geçen süre bu değeri aşmadan falling-idle animasyonuna geçilmez (s). Normal koşarak zıplamanın toplam hava süresinin (~0.66s) üzerinde tutulmalı ki düz zeminde küçük zıplamalarda asla tetiklenmesin, sadece gerçek uçurum düşüşlerinde devreye girsin. Kanon: 0.85.")]
        public float fallAnimDelay = 0.85f;
        [Tooltip("Space ile yapılan kontrollü zıplamada düşüş (FallingLoop) klibine geçmeden önce en az hava süresi (s). Uzun atlamalarda zıplama klibi inişe kadar korunur.")]
        public float jumpFallAnimDelay = 1.4f;
        [Tooltip("Kontrollü zıplamada kalkış noktasının bu kadar (m) altına düşülürse süre beklenmeden düşüş klibine geçilir (uçuruma atlama).")]
        public float jumpFallDropHeight = 3.5f;
        [Tooltip("Koşarken durma tetiklendiğinde (StopTrigger) karakterin momentumla ileri doğru kayarak durma süresi (s). Ayaklar yerinde sürtmesin diye köşede son hızdan sıfıra sönümlenir. Bu değer SetupLocomotionController.cs içindeki Stop→Idle geçiş süresiyle elle senkron tutulmalıdır.")]
        public float stopSlideDuration = 0.3f;
        [Tooltip("Zemin temasından (IsGrounded, kapsül gerçekten değiyor) TriggerLand'e kadar beklenen süre (s). " +
                 "Temas artık erken algılanmadığı için 0 önerilir; büyütmek inişi kare hızına bağlı geciktirir.")]
        public float canLandBuffer = 0f;
        [Tooltip("Zıplama/düşüş başladıktan sonra iniş sayılması için en az hava süresi (s). Engebede kısa temas kopmalarında iniş klibi/tozu tekrar tekrar tetiklenmesin.")]
        public float landMinAirTime = 0.1f;

        [Header("İniş Eşikleri — Bölüm 11.4")]
        [Tooltip("Bu yüksekliğin altında yumuşak iniş (hareket kesilmez).")]
        public float softLandHeight = 1.0f;
        [Tooltip("Bu yüksekliğin üstünde sert iniş (kontrol kilitlenir 0.35s).")]
        public float hardLandHeight = 3.0f;
        [Tooltip("Normal iniş hız çarpanı süresi (s).")]
        public float normalLandDuration = 0.15f;
        [Tooltip("Normal inişte hız çarpanı.")]
        public float normalLandSpeedMultiplier = 0.5f;
        [Tooltip("Sert iniş kontrol kilidi süresi (s). G08 sonrası kilit klip toparlanmasına bağlıdır (landRecoverHard); bu alan kullanılmaz.")]
        public float hardLandLockDuration = 0.35f;

        [Header("İniş toparlanma (G08: durum tabanlı kilit)")]
        [Tooltip("Normal iniş (1–3 m) klibinin hareket kilidinin bittiği normalize zaman. Kilit klibe bağlıdır, sabit saniye değil.")]
        [Range(0.1f, 1f)] public float landRecoverNormal = 0.55f;
        [Tooltip("Sert iniş (3 m+) klibinin hareket kilidinin bittiği normalize zaman.")]
        [Range(0.1f, 1f)] public float landRecoverHard = 0.75f;
        [Tooltip("Koşu zıplaması (W yok, durarak iniş) klibinin yürümeye izin verdiği normalize zaman.")]
        [Range(0.1f, 1f)] public float landRecoverRun = 0.45f;
        [Tooltip("Koşuya akan inişte (W var) hız çarpanı: ağırlığın 'çökmesi'.")]
        [Range(0.3f, 1f)] public float runLandSpeedDip = 0.85f;
        [Tooltip("Koşuya akan inişte hız çökmesinin süresi (s).")]
        public float runLandDipTime = 0.18f;
        [Tooltip("İniş anında kamera darbesi = düşüş hızı (m/s) × bu değer (en çok 0.2).")]
        [Range(0f, 0.05f)] public float landCameraJoltPerMps = 0.012f;
        [Tooltip("İniş kilidi durumuna bu sürede (s) girilmezse kilit bırakılır; asla kalıcı kilit olmaz.")]
        public float landRecoverEnterTimeout = 0.25f;
        [Tooltip("İniş kilidinin en uzun süresi (s). Aşılırsa bırakılır ve uyarı yazılır.")]
        public float landRecoverMaxTime = 2f;

        [Header("CharacterController")]
        [Tooltip("Basamak yüksekliği. Sadece zemindeyken geçerli; havada/kenardan kayarken motor 0 yapar (duvara zıplayınca kenara tırmanıp fırlamasın). Kanon: 0.35 m.")]
        public float stepOffset = 0.35f;
        [Tooltip("Max yürünebilir eğim. Bundan dik yüzeyde zemin sayılmaz, yokuş aşağı kayılır. Kanon: 40°.")]
        public float slopeLimit = 40f;
        [Tooltip("CharacterController skin genişliği (m). Unity önerisi: yarıçapın %10'u (r 0.3 → 0.03). Büyük skin karakteri yerden kaldırır ve kenar köşesine daha dıştan tutturur.")]
        public float skinWidth = 0.03f;
        [Tooltip("Kapsülü skin kadar yukarı al: CharacterController skin kadar havada durur, böylece kök (ayaklar) tam zemine basar. Kapatırsan ayaklar skin kadar havada görünür.")]
        public bool liftCapsuleBySkin = true;

        [Header("Kenar Algılama — Bölüm 11.6")]
        [Tooltip("Tutunulabilir yüzey katmanları (Kanon: Climbable; greybox için Default de açık).")]
        public LayerMask ledgeLayers = ~0;
        [Tooltip("Duvar ışınının ayaktan yüksekliği (m). Kanon: 1.3 (göğüs).")]
        public float ledgeWallRayHeight = 1.3f;
        [Tooltip("Duvar ışını mesafesi (m). Kanon: 0.6.")]
        public float ledgeWallRayDistance = 0.6f;
        [Tooltip("Duvar normalinin yataydan en fazla sapması (°). Kanon: 30.")]
        public float ledgeMaxWallAngle = 30f;
        [Tooltip("Tepe ışınının duvar içine giriş payı (m). Kanon: 0.3.")]
        public float ledgeTopRayInset = 0.3f;
        [Tooltip("Üst yüzey normalinin dikeyden en fazla sapması (°). Kanon: 25.")]
        public float ledgeMaxTopAngle = 25f;
        [Tooltip("Asılma için kenar üstünün ayaktan en düşük yüksekliği (m). Kanon: 1.4.")]
        public float ledgeHangMinHeight = 1.4f;
        [Tooltip("Asılma için kenar üstünün ayaktan en yüksek yüksekliği (m). Kanon: 2.3.")]
        public float ledgeHangMaxHeight = 2.3f;
        [Tooltip("Üst yüzeyde kapsül boşluk kontrolü yarıçapı (m). Kanon: 0.3.")]
        public float ledgeClearanceRadius = 0.3f;
        [Tooltip("Üst yüzeyde kapsül boşluk kontrolü yüksekliği (m). Kanon: 1.7.")]
        public float ledgeClearanceHeight = 1.7f;
        [Tooltip("Kenar yakalama bu dikey hızın altındayken açılır (m/s). Yükselirken tutunma yok.")]
        public float ledgeGrabMaxUpVelocity = 0.5f;
        [Tooltip("Kenarı bıraktıktan sonra yeniden tutunmaya kapalı süre (s).")]
        public float ledgeRegrabCooldown = 0.5f;
        [Tooltip("Havada bu yükseklikten (m, ayaktan) ledgeHangMinHeight'a kadar alçak kenar da yakalanır (Bölüm 11.6/16.1 low climb 0.5). 0 = kapalı.")]
        public float ledgeLowGrabMinHeight = 0.5f;
        [Tooltip("Alçak kenar yakalama için ayak altındaki zemin en az bu kadar uzak olmalı (m). Yere inmek üzereyken önündeki taşa yapışmaz.")]
        public float ledgeLowGrabMinGroundGap = 1f;
        [Tooltip("Kenarın içindeki duruş yüzeyi kenar üstünden en fazla bu kadar yükselebilir (m). Eğimli/tümsekli kaya üstü kabul edilir; tırmanma bu yüzeye oturur.")]
        public float ledgeMaxTopRise = 0.35f;

        [Header("Asılma & Tırmanma — Bölüm 11.6")]
        [Tooltip("Asılıyken kökün duvardan uzaklığı (m). Ayaklar ve göğüs taşa girmesin diye kanondan (0.3) geniş.")]
        public float hangWallOffset = 0.44f;
        [Tooltip("Asılıyken kök (transform) noktasının kenar üstünden aşağı mesafesi (m). Climb2m pozunda gövde köke göre aşağıda çizildiği için küçüktür. İlk asılmada ölçülüp Console'a yazılır.")]
        public float hangDropBelowLedge = 0.1f;
        [Tooltip("Kenara hizalanma süresi (s). Kısa olursa kenara 'snap' gibi yapışır. Kanon: 0.22.")]
        public float hangAlignTime = 0.22f;
        [Tooltip("Yerdeyken duvar önünde Space ile kenara uzanırken hizalanma süresi (s). Gövde 1.5–2 m yükseldiği için havadan yakalamadan uzun.")]
        public float hangFromGroundAlignTime = 0.35f;
        [Tooltip("Asılınca girişlerin kabul edilmesinden önceki bekleme (s). Zıplama tuşu basılı kalınca anında tırmanmayı önler.")]
        public float hangInputDelay = 0.2f;
        [Tooltip("Climb2m klibinde ellerin kenarı kavradığı normalize zaman (0–1). Asılma pozu bu karede dondurulur, tırmanma buradan devam eder.")]
        [Range(0f, 1f)] public float hangPoseNormalizedTime = 0.3f;
        [Tooltip("Tırmanma sonunda ayakların kenardan içeri gireceği mesafe (m).")]
        public float climbEndInset = 0.35f;
        [Tooltip("MatchTarget'ın kök hizalamasını bitirdiği normalize zaman (0–1).")]
        [Range(0f, 1f)] public float climbMatchEnd = 0.85f;
        [Tooltip("Bu normalize zamanda tırmanma biter ve kontrol geri verilir (0–1).")]
        [Range(0f, 1f)] public float climbExitNormalizedTime = 0.95f;
        [Tooltip("Asılıyken ellerin kenar boyunca birbirinden yarı uzaklığı (m).")]
        public float hangHandSpacing = 0.22f;
        [Tooltip("Asılıyken Space'e basılıp geri (S) gelmezse tırmanmadan önce beklenen süre (s). S ile Space aynı anda basılınca hangisi önce gelirse gelsin bırakma çalışsın. jumpBufferTime'dan küçük olmalı.")]
        public float hangDropGraceTime = 0.08f;
        [Tooltip("Asılma/tırmanma/itmede baş ve göğüs kemiğinin önündeki yüzeye en az uzaklığı (m). Kafa kutuya/bloğa giriyorsa artır.")]
        public float climbBodyClearance = 0.26f;
        [Tooltip("Tırmanırken ayak kemiklerinin önündeki yüzeye en az uzaklığı (m). Ayak ucu taşa giriyorsa artır.")]
        public float climbFootClearance = 0.1f;
        [Tooltip("Tırmanma bitiminden bu süre geçmeden süzülme açılamaz (s). Yukarı çıkış izlenmeden hemen süzülüşe geçilmesin. Kanon: 0.6.")]
        public float postClimbGlideLock = 0.6f;

        [Header("Süzülme — Bölüm 11.5")]
        [Tooltip("Süzülmede dikey terminal hız (m/s). Kanon: -1.8.")]
        public float glideFallSpeed = -1.8f;
        [Tooltip("Süzülmede ileri hedef hız (m/s). Kanon: 7.")]
        public float glideForwardSpeed = 7f;
        [Tooltip("Süzülmede hedef ileri hıza ulaşma ivmesi (m/s²). Kanon: 3.")]
        public float glideAcceleration = 3f;
        [Tooltip("Süzülmede dönüş hızı (°/s). Kanon: 70.")]
        public float glideTurnRate = 70f;
        [Tooltip("Girişte dikey hızın terminal hıza yumuşak inme süresi (s). Kanon: 0.25.")]
        public float glideEnterDamping = 0.25f;
        [Tooltip("Süzülme başlatmak için dikey hızın bu değerin altında olması gerekir (m/s). -0.5 = zirveden inişe geçer geçmez açılır.")]
        public float glideEnterMaxVerticalVelocity = -0.5f;
        [Tooltip("Zıplamadan bu süre geçmeden süzülme açılamaz (s). Kalkış karesinde kazara tetiklenmeyi önler.")]
        public float glideMinAirTime = 0.25f;
        [Tooltip("Süzülme başlatmak için zemine en az bu mesafe olmalı (m). Küçük kaya zıplamalarında açılmasın, uçurum kenarında açılsın.")]
        public float glideMinGroundDistance = 2.5f;
        [Tooltip("Tam yatışta gövde yatma parametresine ulaşan dönüş hızı oranı (0–1).")]
        [Range(0.1f, 1f)] public float glideBankResponse = 0.6f;

        [Header("İtme — Bölüm 11.7")]
        [Tooltip("İtmeye başlarken bloğun yüzüne hizalanma süresi (s). Başlama klibi (eller bloğa) bu sürede oynar.")]
        public float pushAlignTime = 0.4f;
        [Tooltip("İtme döngüsünün Wanderer üzerindeki ortalama ilerleme hızı (m/s, 1x oynatmada). Kurulum menüsü ölçer; bilgi amaçlı.")]
        public float pushClipSpeed = 0.23f;
        [Tooltip("İtme döngüsünün oynatma hızı. Blok hızı klibin hamlelerinden gelir: yaklaşık pushClipSpeed × bu (K-17).")]
        [Range(0.5f, 2f)] public float pushAnimRate = 1.3f;
        [Tooltip("İtme sırasında kökün (ayakların) blok yüzeyine yatay uzaklığı (m). Karakter öne eğildiğinde baş bloğa çarpmasın, kollar ileri uzansın.")]
        public float pushStandDistance = 0.62f;
        [Tooltip("El kemiğinin (bilek) blok yüzeyinden uzaklığı (m). Avuç yüzeye gömülüyorsa artır, havada kalıyorsa azalt. Parmak uçları ayrıca PlayerHandIK tarafından yüzeyin önünde tutulur. Kanon: 0.05.")]
        public float pushPalmOffset = 0.05f;
        [Tooltip("İtmede kafatası noktası ve göğüs kemiğinin blok yüzeyine en az uzaklığı (m). Duruş bunun altına inerse kalıcı olarak geri çekilir. Baş bloğa değiyorsa artır.")]
        public float pushBodyClearance = 0.12f;
        [Tooltip("Baş kemiğinden (boyun dibi) boyun ekseni boyunca kafatası/kapüşon önüne uzanan pay (m). Baş kontrolü bu noktadan yapılır.")]
        public float pushHeadExtent = 0.0f;
        [Tooltip("Blok tutulurken W (karakterin ileri girişi) bu değerin üstündeyse blok kayar (0–1).")]
        [Range(0.1f, 1f)] public float pushEngageInput = 0.5f;
        [Tooltip("Blok tutulurken S (karakterin geri girişi) bu değerin altına inerse blok bırakılır. E'ye tekrar basmak da bırakır.")]
        [Range(-1f, 0f)] public float pushReleaseDot = -0.5f;
        [Tooltip("E basışının tüketilmeden geçerli kaldığı süre (s). Duvara yürürken biraz erken basılan E kaçmasın.")]
        public float interactBufferTime = 0.15f;

        [Header("Lokomosyon Doğallığı — Yatış (Arch)")]
        [Tooltip("Gövde yatışının (Lean) dönüş hızını izleme yumuşatması (s). Küçük = sinirli, büyük = ağır.")]
        public float leanSmoothTime = 0.2f;
        [Tooltip("Yatış şiddeti çarpanı (0 = yatış kapalı, 1 = klibin tam yatışı).")]
        [Range(0f, 1f)] public float leanAmount = 1f;
        [Tooltip("WalkArchLoop klibinin gövde dönüş hızı (°/s). Bu hızda dönerken yatış tamdır. Kurulum menüsü ölçer.")]
        public float walkArchTurnRate = 60f;
        [Tooltip("RunArchLoop klibinin gövde dönüş hızı (°/s). Bu hızda dönerken yatış tamdır. Kurulum menüsü ölçer.")]
        public float runArchTurnRate = 90f;

        [Header("Yerinde Dönüş (In-Place Turn)")]
        [Tooltip("Dururken giriş yönü ile bakış arasındaki açı bunu aşarsa önce yerinde adımlayarak dönülür (°).")]
        public float inPlaceTurnMinAngle = 50f;
        [Tooltip("Bu açının üstünde 90° döngü yerine tek seferlik 180° dönüş klibi oynar (°).")]
        public float inPlaceTurn180MinAngle = 135f;
        [Tooltip("Kalan açı bunun altına inince yerinde dönüş biter ve yürüme başlar (°).")]
        public float inPlaceTurnEndAngle = 8f;
        [Tooltip("90° döngüsünde gövde dönüş hızı (°/s). Klip hızından büyükse klip hızlandırılır (ayak kaymaz).")]
        public float inPlaceTurnSpeed = 120f;
        [Tooltip("TurnLt90_Loop klibinin kendi dönüş hızı (°/s). Kurulum menüsü ölçer.")]
        public float idleTurnClipRate = 70f;
        [Tooltip("180° dönüş klibinde dönüşün süresi (s). Kurulum menüsü klip uzunluğundan hesaplar.")]
        public float turn180Duration = 0.8f;

        [Header("Idle Canlılık (Fidget)")]
        [Tooltip("Durduktan sonra ilk fidget'a kadar en kısa bekleme (s).")]
        public float idleFidgetMinDelay = 8f;
        [Tooltip("Durduktan sonra ilk fidget'a kadar en uzun bekleme (s). Her seferinde min–max arası rastgele.")]
        public float idleFidgetMaxDelay = 16f;
        [Tooltip("Controller'daki fidget klibi sayısı. Kurulum menüsü yazar.")]
        public int idleFidgetCount = 5;

        [Header("Çömelme (Crouch)")]
        [Tooltip("Çömelirken kapsül yüksekliği (m). Alçak tavanın altına girebilmek için ayakta boydan küçük.")]
        public float crouchCapsuleHeight = 1.1f;
        [Tooltip("Çömelerek yürüme hızı (m/s). Kurulum menüsü Crouch_WalkFwdLoop'un Average Velocity değerini yazar.")]
        public float crouchWalkSpeed = 1.2f;
        [Tooltip("Çömelerek yürürken dönüş hızı (°/s).")]
        public float crouchTurnSpeed = 240f;
        [Tooltip("Crouch_Turn90 klibinin kendi dönüş hızı (°/s). Kurulum menüsü ölçer.")]
        public float crouchTurnClipRate = 70f;
        [Tooltip("C basışının tüketilmeden geçerli kaldığı süre (s).")]
        public float crouchBufferTime = 0.15f;
        [Tooltip("Fanus açık + çömelikken en yüksek hız (m/s). Kırmızı gözcülerden korunurken minik hareket.")]
        public float hearthCreepSpeed = 0.55f;

        [Header("Kayma (Slide)")]
        [Tooltip("Kaymanın başlaması için gereken en düşük hız (m/s). Altında C sadece çömeltir.")]
        public float slideMinSpeed = 4f;
        [Tooltip("Kayarken kapsül yüksekliği (m). Alçak kaya deliğinden geçiş bu yüksekliğe göre tasarlanır.")]
        public float slideCapsuleHeight = 0.9f;
        [Tooltip("Kaymanın süresi (s). Kurulum menüsü Slide klibinin uzunluğundan hesaplar.")]
        public float slideDuration = 1.2f;
        [Tooltip("Kayma sonunda kalan hız (m/s). Giriş hızından buna doğrusal yavaşlar.")]
        public float slideEndSpeed = 1.5f;
        [Tooltip("Kayarken en fazla yön düzeltme hızı (°/s). Kayma ray değildir ama dönüş de değildir.")]
        public float slideTurnRate = 30f;

        [Header("Engel Aşma (Vault)")]
        [Tooltip("Aşılabilir engelin ayaktan en düşük yüksekliği (m). Altı zıplamayla geçilir.")]
        public float vaultMinHeight = 0.7f;
        [Tooltip("Aşılabilir engelin ayaktan en yüksek yüksekliği (m). Üstü kenara tutunmadır (1.4+).")]
        public float vaultMaxHeight = 1.3f;
        [Tooltip("Engel ışınının ayaktan yüksekliği (m). vaultMinHeight'tan küçük olmalı.")]
        public float vaultProbeHeight = 0.45f;
        [Tooltip("Space'e basıldığında engelin en fazla bu kadar önde olması gerekir (m).")]
        public float vaultDetectDistance = 1.4f;
        [Tooltip("Engelin en fazla kalınlığı (m). Daha kalınsa üstü platformdur, aşılmaz.")]
        public float vaultMaxDepth = 1.2f;
        [Tooltip("Engelin arka yüzünden iniş noktasına uzaklık (m).")]
        public float vaultLandDistance = 0.7f;
        [Tooltip("İniş zemini ayak seviyesinin en fazla bu kadar altında olabilir (m).")]
        public float vaultMaxDrop = 1.2f;
        [Tooltip("Karakterin engele bakış açısı toleransı (°).")]
        public float vaultMaxApproachAngle = 35f;
        [Tooltip("Vault1m klibinin çekildiği engel yüksekliği (m). Klip adı gereği 1.")]
        public float vaultClipObstacleHeight = 1f;
        [Tooltip("Klibin tepe anında gövde merkezinin engel üstünden yüksekliği (m). Kurulum menüsü ölçer.")]
        public float vaultBodyApexAboveTop = 0.35f;
        [Tooltip("Gövdenin engel üstünde tepe yaptığı normalize zaman (0–1). Kurulum menüsü ölçer.")]
        [Range(0f, 1f)] public float vaultApexNormalizedTime = 0.4f;
        [Tooltip("Ayakların iniş noktasına bastığı normalize zaman (0–1). Kurulum menüsü ölçer.")]
        [Range(0f, 1f)] public float vaultLandNormalizedTime = 0.7f;
        [Tooltip("Bu normalize zamanda vault biter ve kontrol geri verilir (0–1).")]
        [Range(0f, 1f)] public float vaultExitNormalizedTime = 0.85f;

        [Header("Dar Geçit (Narrow Passage)")]
        [Tooltip("Yan yan süzülme hızı (m/s). Kurulum menüsü klibin Average Velocity değerini yazar.")]
        public float narrowPassageSpeed = 0.6f;
        [Tooltip("Dar geçitte kapsül yarıçapı (m). Kaya aralığı en az bunun iki katı olmalı.")]
        public float narrowCapsuleRadius = 0.18f;
        [Tooltip("Geçidin eksenine ve yönüne hizalanma süresi (s).")]
        public float narrowAlignTime = 0.3f;
        [Tooltip("Klibin bakış yönü geçit yönünden sapıyorsa düzeltme açısı (°). Normalde 0.")]
        public float narrowYawOffset = 0f;

        [Header("Merdiven (Ladder)")]
        [Tooltip("Tırmanma hızı (m/s). Kurulum menüsü A_Ladder_Up_Loop'un dikey hızını yazar.")]
        public float ladderClimbSpeed = 0.8f;
        [Tooltip("Kökün (ayakların) merdiven yüzeyinden yatay uzaklığı (m).")]
        public float ladderWallOffset = 0.35f;
        [Tooltip("Merdivene alttan hizalanma süresi (s).")]
        public float ladderAlignTime = 0.25f;
        [Tooltip("Merdivene girmek için ileri girişin merdivene doğru en az oranı (0–1).")]
        [Range(0f, 1f)] public float ladderEnterDot = 0.5f;

        [Header("Etkileşim (Buton / Kol / Kapı / Alma)")]
        [Tooltip("Etkileşim noktasına hizalanma süresi (s).")]
        public float interactAlignTime = 0.12f;
        [Tooltip("Bu normalize zamanda etkileşim klibi biter ve kontrol geri verilir (0–1).")]
        [Range(0f, 1f)] public float interactExitNormalizedTime = 0.7f;
        [Tooltip("Tek seferlik eylemlerden (buton, kol, alma, fırlatma, merdiven, dar geçit) yürüyüş/duruşa geçiş süresi (s). Kısa olursa pozlar 'pat' diye birbirine geçer.")]
        public float actionExitFade = 0.22f;
        [Tooltip("Taş alırken taşın karakterin önünde duracağı mesafe (m). PickUp_RH klibinde sağ elin yere uzandığı nokta.")]
        public float pickUpReachForward = 0.45f;
        [Tooltip("Taş alırken taşın karakterin sağına kayıklığı (m). Sağ el klibi gövdenin sağına uzanır.")]
        public float pickUpReachSide = 0.18f;

        [Header("Etkileşim yaklaşması (G09)")]
        [Tooltip("E'ye basınca aday aranan en büyük yatay uzaklık (m): oyuncudan duruş noktasına.")]
        public float interactSearchRadius = 2.6f;
        [Tooltip("Hedefin karakter ya da kamera yönüne en çok açısı (°).")]
        public float interactSearchAngle = 75f;
        [Tooltip("Oyuncu ile duruş noktası arasındaki en büyük yükseklik farkı (m). Aynı kat sayılır.")]
        public float interactMaxHeightDelta = 0.8f;
        [Tooltip("Yaklaşma yürüyüşünde karakterin yöne dönüş hızı (°/s).")]
        public float approachTurnSpeed = 540f;
        [Tooltip("Duruş noktasına bu kadar yaklaşınca (m) varılmış sayılır.")]
        public float approachArriveDistance = 0.06f;
        [Tooltip("Hedefe bu mesafeden itibaren yürüyüş yavaşlar (m). Ayak kaymasın diye hız oranla düşer.")]
        public float approachSlowDistance = 1.2f;
        [Tooltip("Yavaşlamada yürüme hızının en düşük oranı (0–1).")]
        [Range(0.1f, 1f)] public float approachMinSpeedFactor = 0.35f;
        [Tooltip("Yaklaşma bu sürede (s) bitmezse eski davranışa düşülür; sonsuz yürüme yok. 2.6 m'lik en uzun yaklaşma ~2.7 s sürer, pay bırakıldı.")]
        public float approachTimeout = 4f;
        [Tooltip("Yolda bu süre (s) ilerleyemeyen kapsül takıldı sayılır.")]
        public float approachStuckTime = 0.4f;
        [Tooltip("Zemin bu kadar (m) aşağıdaysa kenar sayılır, yaklaşma durur. Karakter uçuruma yürümez.")]
        public float approachLedgeDrop = 0.6f;

        [Header("Fırlatma (Throw)")]
        [Tooltip("Taşın elden çıkış hızı (m/s). Hedef bu hızla ulaşılamayacak kadar uzaksa 45° atılır. 18 = yarığın karşı kıyısına rahat ulaşır.")]
        public float throwSpeed = 18f;
        [Tooltip("Nişan ışınının en uzun mesafesi (m).")]
        public float throwMaxDistance = 30f;
        [Tooltip("Nişanda gövdenin kamera yönüne dönüş hızı (°/s).")]
        public float throwAimTurnSpeed = 540f;
        [Tooltip("Nişanda yan adım hızı (m/s). Kurulum menüsü StrafeLeftLoop'un Average Velocity değerini yazar.")]
        public float strafeSpeed = 1.5f;
        [Tooltip("ThrowEndFar klibinde taşın elden çıktığı normalize zaman (0–1).")]
        [Range(0f, 1f)] public float throwReleaseNormalizedTime = 0.35f;
        [Tooltip("ThrowSingle1 (nişansız) klibinde taşın elden çıktığı normalize zaman (0–1).")]
        [Range(0f, 1f)] public float throwSingleReleaseNormalizedTime = 0.45f;
        [Tooltip("Bu normalize zamanda fırlatma klibi biter ve kontrol geri verilir (0–1).")]
        [Range(0f, 1f)] public float throwExitNormalizedTime = 0.7f;
        [Tooltip("Sol tık basışının tüketilmeden geçerli kaldığı süre (s).")]
        public float throwBufferTime = 0.15f;
        [Tooltip("ThrowSingle1'de hazırlığın (geri çekme) bittiği normalize zaman. 'Atış Bırakma Karesini Ölç' menüsü yazar.")]
        [Range(0f, 1f)] public float throwSingleWindupEndNormalizedTime = 0.25f;
        [Tooltip("ThrowEndFar'da hazırlığın (geri çekme) bittiği normalize zaman. 'Atış Bırakma Karesini Ölç' menüsü yazar.")]
        [Range(0f, 1f)] public float throwFarWindupEndNormalizedTime = 0.2f;

        [Header("Yeşil küre atışı hızı (K-28, G07)")]
        [Tooltip("Küre atış klibinin oynatma hızı çarpanı. 1 = klip hızı. Taş atışı her zaman 1'dir.")]
        [Range(0.5f, 2.5f)] public float orbThrowRate = 1.3f;
        [Tooltip("Nişansız hızlı küre atışında hazırlığın atlanan oranı (0 = hiç, 1 = tamamı). Nişanlı atışta atlama yoktur.")]
        [Range(0f, 1f)] public float orbQuickSkip = 0.6f;
        [Tooltip("Küre atış klibine giriş geçiş süresi (s). Taşta 0.15.")]
        public float orbEnterFade = 0.08f;
        [Tooltip("Küre bırakıldıktan sonra iptal penceresinin açıldığı normalize süre (bırakma anından itibaren). Pencerede hareket girişi atışı keser. Klipler ~3 s olduğundan 0.05 ≈ 0.12 s.")]
        [Range(0f, 0.6f)] public float orbRecoverAfterRelease = 0.05f;
        [Tooltip("Küre atış klibinin bitip kontrolün geri verildiği normalize zaman (taşta throwExitNormalizedTime). Elin dinlenme pozuna döndüğü yerden önce biter; orbExitFade ile Idle'a karışır.")]
        [Range(0.3f, 1f)] public float orbExitNormalizedTime = 0.6f;
        [Tooltip("İptal penceresinde hareket girişiyle yürümeye geçiş süresi (s).")]
        public float orbCancelFade = 0.15f;
        [Tooltip("Küre atışının sonunda (klip sonuna kadar oynayınca) Idle/Locomotion geçiş süresi (s). Global actionExitFade'e dokunmaz.")]
        public float orbExitFade = 0.18f;

        [Header("Respawn — Bölüm 13.1")]
        [Tooltip("Ekran tam karardıktan sonra ışınlanmadan önce bekleme (s).")]
        public float respawnHoldTime = 0.15f;
        [Tooltip("Ölüm alanına girdikten sonra kararmadan önce düşüşün izlendiği süre (s). Kamera boşluğun kenarında kalıp aşağı bakar.")]
        public float respawnFallWatchTime = 0.5f;
        [Tooltip("Düşüşte kararma süresi (s).")]
        public float respawnFadeOutTime = 0.4f;
        [Tooltip("Checkpoint'te açılma süresi (s).")]
        public float respawnFadeInTime = 0.6f;
    }
}
