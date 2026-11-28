using UnityEngine;

namespace Velum.Audio
{
    [CreateAssetMenu(fileName = "OyunSesAyarlari", menuName = "Velum/Ses/Oyun Sesleri")]
    public class GameSoundSettings : ScriptableObject
    {
        [Header("Karakter")]
        [Tooltip("Zıplama kumaş hışırtısı (HR01-03), rastgele.")]
        public AudioClip[] jump = new AudioClip[0];
        [Tooltip("Süzülme başında pelerin açılması (HR04-05), rastgele.")]
        public AudioClip[] cloakOpen = new AudioClip[0];
        [Tooltip("Kenara tutunma (HR07-09), rastgele.")]
        public AudioClip[] ledgeGrab = new AudioClip[0];
        [Tooltip("Yukarı çekilme (HR10-11), rastgele.")]
        public AudioClip[] climbUp = new AudioClip[0];
        [Tooltip("Çömelme kumaşı (HR12).")]
        public AudioClip crouch;
        [Tooltip("Ayağa kalkma kumaşı (HR13).")]
        public AudioClip stand;
        [Tooltip("Hareket sesleri (zıplama, tutunma, çömelme) seviyesi.")]
        [Range(0f, 1f)] public float moveVolume = 0.45f;

        [Header("Süzülme ve dar geçit döngüleri")]
        [Tooltip("Süzülme rüzgârı, yüksek katman (OR05). Hızla perdesi ve sesi artar.")]
        public AudioClip glideHigh;
        [Tooltip("Süzülme rüzgârı, bas katman (OR06).")]
        public AudioClip glideBass;
        [Tooltip("Süzülürken pelerin titremesi (HR06). Pelerin rüzgârıyla artar.")]
        public AudioClip cloakFlutter;
        [Tooltip("Süzülme döngülerinin toplam seviyesi.")]
        [Range(0f, 1f)] public float glideVolume = 0.5f;
        [Tooltip("Dar geçitte omuz sürtünmesi döngüsü (HR16). Yan adım hızıyla artar.")]
        public AudioClip narrowLoop;
        [Tooltip("Dar geçit döngüsü seviyesi.")]
        [Range(0f, 1f)] public float narrowVolume = 0.35f;

        [Header("Ölüm, doğma, checkpoint")]
        [Tooltip("Ölüm vuruşu A: parlak gitar (KM01). Ölümde B ile aynı anda çalar.")]
        public AudioClip deathStingA;
        [Tooltip("Ölüm vuruşu B: bas (KM02). Ölümde A ile aynı anda çalar.")]
        public AudioClip deathStingB;
        [Tooltip("Ölüm vuruşu A seviyesi. KM02 ile eşit algı için (en yüksek 300 ms RMS eşit).")]
        [Range(0f, 1f)] public float deathStingVolumeA = 0.80f;
        [Tooltip("Ölüm vuruşu B seviyesi. KM01 ile eşit algı için (en yüksek 300 ms RMS eşit).")]
        [Range(0f, 1f)] public float deathStingVolumeB = 0.69f;
        [Tooltip("Ölüm sesinin sıfıra sönme süresi (s).")]
        [Min(0f)] public float deathFadeOut = 2f;
        [Tooltip("Checkpoint'te yeniden doğma (HR18).")]
        public AudioClip respawn;
        [Tooltip("Checkpoint alındı (CV04).")]
        public AudioClip checkpoint;
        [Tooltip("Kuyuya iniş (CV05).")]
        public AudioClip wellDescent;
        [Tooltip("Bu olay seslerinin seviyesi.")]
        [Range(0f, 1f)] public float eventVolume = 0.6f;

        [Header("Fanus (F)")]
        [Tooltip("Fanus ışığı yanarken hafif uğultu döngüsü (FN03).")]
        public AudioClip hearthHum;
        [Tooltip("Uğultu seviyesi.")]
        [Range(0f, 1f)] public float hearthHumVolume = 0.2f;
        [Tooltip("Boss arenasında bas-çek fanus dolunca tek seferlik 'hazır' sesi (FN01 tiz ve kısık). Boşsa sessiz.")]
        public AudioClip hearthReady;
        [Tooltip("'Hazır' sesinin seviyesi. Gerçek fanus açılışından (aksiyon sesi) belirgin biçimde kısık kalmalı.")]
        [Range(0f, 1f)] public float hearthReadyVolume = 0.7f;
        [Tooltip("'Hazır' sesinin perdesi. 1 = açılış sesiyle aynı; yükseldikçe daha ince bir 'çın' olur ve açılış sesinden ayrışır.")]
        [Range(0.5f, 2f)] public float hearthReadyPitch = 1.35f;
        [Tooltip("Boss arenasında F'ye basınca (darbe) çalan güçlü fanus sesi (FN01). İki katman: derin + parlak. Boşsa yalnız aksiyon sesi çalar.")]
        public AudioClip hearthPulse;
        [Tooltip("Darbe sesinin seviyesi. Klip kısık kayıtlı olduğundan 1'e yakın tutulur.")]
        [Range(0f, 1f)] public float hearthPulseVolume = 1f;
        [Tooltip("Darbe sesinin derin katmanının perdesi (parlak katman bunun 1.5 katı olur). Küçüldükçe daha ağır.")]
        [Range(0.4f, 1.5f)] public float hearthPulsePitch = 0.8f;

        [Header("Q tarama")]
        [Tooltip("Dalga ping'leri (QT02, QT03). Sırayla çalar.")]
        public AudioClip[] scanPings = new AudioClip[0];
        [Tooltip("Dalga bir gözcüye değdi, silüeti belirdi (QT04).")]
        public AudioClip scanReveal;
        [Tooltip("Q bırakılınca sönüş (QT05).")]
        public AudioClip scanEnd;
        [Tooltip("Tarama seviyesi (sessiz ve tuhaf kalmalı).")]
        [Range(0f, 1f)] public float scanVolume = 0.35f;

        [Header("Yeşil küre")]
        [Tooltip("Avuçta küre belirmesi (KR01).")]
        public AudioClip orbPalm;
        [Tooltip("Nişan alırken avuç uğultusu döngüsü (FN03 daha tiz çalınır).")]
        public AudioClip orbPalmHum;
        [Tooltip("Avuç uğultusunun perdesi.")]
        [Range(0.5f, 2f)] public float orbPalmHumPitch = 1.5f;
        [Tooltip("Fırlatma (KR03-04), rastgele.")]
        public AudioClip[] orbThrow = new AudioClip[0];
        [Tooltip("Küre dumana çarptı (KR06).")]
        public AudioClip orbHitSmoke;
        [Tooltip("Küre dumanı dağıttı (DM05), çarpmayla aynı anda.")]
        public AudioClip smokeDissipate;
        [Tooltip("Küre duman dışı bir yere çarptı (KR07).")]
        public AudioClip orbHitOther;
        [Tooltip("Kıvılcım doldu (KR08).")]
        public AudioClip orbRefill;
        [Tooltip("Küre seslerinin seviyesi.")]
        [Range(0f, 1f)] public float orbVolume = 0.6f;

        [Tooltip("Taş fırlatma sesi.")]
        public AudioClip stoneThrow;
        [Tooltip("Taş fırlatma sesi seviyesi (0–1).")]
        [Range(0f, 1f)] public float stoneThrowVolume = 0.6f;

        [Header("Dünya")]
        [Tooltip("Kol çekme (CV02).")]
        public AudioClip lever;
        [Tooltip("Düğme / basınç plakası (CV03).")]
        public AudioClip button;
        [Tooltip("Mekanizma kapısı (CV01).")]
        public AudioClip door;
        [Tooltip("İtilen taş yerine oturdu (HR15).")]
        public AudioClip blockSettle;
        [Tooltip("Taş itilirken döngüde çalan sürtünme sesi (MZ11). Müzik değildir.")]
        public AudioClip blockPushLoop;
        [Tooltip("Taş itilirken döngü seviyesi (0–1).")]
        [Range(0f, 1f)] public float blockPushVolume = 0.5f;
        [Tooltip("Atılan taş çarptı (CV07). Perde rastgele değişir.")]
        public AudioClip stoneImpact;
        [Tooltip("Çöken taş titremeye başladı (HR14 kısa, kalın).")]
        public AudioClip crumbleShake;
        [Tooltip("Çöken taş düştü (CV06).")]
        public AudioClip crumbleFall;
        [Tooltip("Dünya seslerinin seviyesi.")]
        [Range(0f, 1f)] public float worldVolume = 0.7f;
        [Tooltip("Dünya sesleri 3D: bu mesafeye kadar tam ses (m).")]
        [Min(0.1f)] public float worldMinDistance = 3f;
        [Tooltip("Dünya sesleri 3D: bu mesafede sessiz (m).")]
        [Min(0.5f)] public float worldMaxDistance = 40f;

        [Header("Dumanların Efendisi")]
        [Tooltip("Uyku nefesi döngüsü (EF01).")]
        public AudioClip efendiSleep;
        [Tooltip("Uyanıyor (EF02).")]
        public AudioClip efendiWake;
        [Tooltip("Arıyor, hırıltı döngüsü (EF03).")]
        public AudioClip efendiSearch;
        [Tooltip("Seni gördü, korku vuruşu (EF06).")]
        public AudioClip efendiSpotted;
        [Tooltip("Efendi seviyesi.")]
        [Range(0f, 1f)] public float efendiVolume = 0.8f;
        [Tooltip("Efendi 3D: bu mesafeye kadar tam ses (m).")]
        [Min(0.1f)] public float efendiMinDistance = 6f;
        [Tooltip("Efendi 3D: bu mesafede sessiz (m).")]
        [Min(0.5f)] public float efendiMaxDistance = 70f;
        [Tooltip("Arama sırasında farkındalık bu değeri geçince 'seni gördü' çalar.")]
        [Range(0f, 1f)] public float efendiSpottedAwareness = 0.9f;

        [Header("Çizgi roman vuruşu (Spider-Verse)")]
        [Tooltip("Parlak gitar vuruşu (KM01): küre dumanı vurdu, kaçış bitti, taş düştü.")]
        public AudioClip accentHit;
        [Tooltip("Bas vuruşu (KM02): kovalama başladı, tehlike girdi.")]
        public AudioClip accentDanger;
        [Tooltip("Vuruş seviyesi.")]
        [Range(0f, 1f)] public float accentVolume = 0.55f;
        [Tooltip("İki vuruş arası en az süre (s). Üst üste binip gürültü olmasın.")]
        [Min(0f)] public float accentCooldown = 3.0f;
        [Tooltip("Vuruş anında müziğin kısa çöküşü (0 = yok, 1 = tam sessiz). Sonra geri kalkar.")]
        [Range(0f, 1f)] public float accentMusicDip = 0.55f;
        [Tooltip("Müziğin vuruştan sonra geri kalkma süresi (s).")]
        [Min(0.05f)] public float accentDipRecover = 0.6f;
        [Tooltip("Çizgi roman sesi (Big Impact, yeşil küre vb.) tetiklendiğinde diğer oyun sesleriyle eş-zamanlı çalma ihtimali (0-1). 0.5 = %50 şans.")]
        [Range(0f, 1f)] public float accentMixChance = 0.5f;

        [Header("Menü")]
        [Tooltip("Menü tıkı (UI01).")]
        public AudioClip uiClick;
        [Tooltip("Üstüne gelince (UI01 daha tiz ve kısık).")]
        public AudioClip uiHover;
        [Tooltip("Duraklat aç/kapat (UI03).")]
        public AudioClip uiPause;
        [Tooltip("Menü sesleri seviyesi.")]
        [Range(0f, 1f)] public float uiVolume = 0.5f;
        [Tooltip("Ana menü müziği (MZ07). Başlık ekranında çalar, oyuna geçince yavaşça söner.")]
        public AudioClip menuMusic;
        [Tooltip("Ana menü müziği seviyesi.")]
        [Range(0f, 1f)] public float menuMusicVolume = 0.5f;
    }
}
