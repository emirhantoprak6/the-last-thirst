using UnityEngine;

namespace Velum.Player
{
    [CreateAssetMenu(fileName = "CloakTuning", menuName = "Velum/Player/Cloak Tuning")]
    public class CloakTuning : ScriptableObject
    {
        [Header("Bağlantı (sahnede Gizmo ile kalibre et)")]
        [Tooltip("Pivotun boyun kemiğine göre dikey kayması (m). Negatif = aşağı. Pivot pelerinin omuz dikiş hattında olmalı.")]
        public float pivotUpOffset = -0.08f;
        [Tooltip("Pivotun boyun kemiğine göre geriye kayması (m). Pelerinin sırttaki yüzeyine yakın olmalı.")]
        public float pivotBackOffset = 0.08f;
        [Tooltip("Humanoid boyun kemiği bulunamazsa pivotun karakter kökünden yüksekliği (m).")]
        public float fallbackPivotHeight = 1.4f;
        [Tooltip("Pivotun altında bükülmenin başladığı derinlik (m). Bunun üstü omza yapışık kalır.")]
        public float bendStartDepth = 0.08f;
        [Tooltip("Pivottan pelerin eteğine uzunluk (m). Pelerin ~1.2 m.")]
        public float cloakLength = 1.2f;
        [Tooltip("Bükülme eğrisi üssü. 1 = düz levha gibi döner, 2 = üst sakin, etek çok hareketli.")]
        [Range(0.5f, 3f)] public float bendCurve = 1.6f;
        [Tooltip("Pivot düzleminin bu kadar önündeki (m, negatif = önde) kumaş sabit kalır; gövde/bacak içine girmeyi önler.")]
        public float backMaskStart = -0.12f;

        [Header("Eylemsizlik — yay/sönüm")]
        [Tooltip("Geri/yan savrulma yayının doğal frekansı (Hz). Düşük = ağır, ıslak kumaş; yüksek = hafif, sert.")]
        [Range(0.3f, 5f)] public float swingFrequency = 1.6f;
        [Tooltip("Sönüm oranı. 1 = salınımsız durur, 0.3–0.4 = durunca bir-iki kez yaylanıp sarkar.")]
        [Range(0.05f, 1.5f)] public float swingDamping = 0.38f;
        [Tooltip("Kanat açılma yayının frekansı (Hz).")]
        [Range(0.3f, 8f)] public float spreadFrequency = 2.5f;
        [Tooltip("Kanat açılma yayının sönüm oranı.")]
        [Range(0.05f, 1.5f)] public float spreadDamping = 0.6f;
        [Tooltip("Hız ölçümünü yumuşatma süresi (s). Adım sarsıntısını süzer.")]
        [Range(0.01f, 0.3f)] public float velocitySmoothTime = 0.08f;
        [Tooltip("Bu hızın üstündeki konum sıçraması ışınlanma sayılır, fizik sıfırlanır (m/s).")]
        public float teleportSpeed = 40f;

        [Header("Hava akımı → savrulma")]
        [Tooltip("Hava hızının yarı etkiye ulaştığı değer (m/s). Koşu ~5.8 m/s.")]
        public float airSpeedReference = 6f;
        [Tooltip("En fazla geriye savrulma (derece). 90 = yatay.")]
        [Range(0f, 88f)] public float maxBackAngle = 75f;
        [Tooltip("En fazla öne savrulma (derece). Küçük tut: etek bacakların içine girmesin.")]
        [Range(0f, 30f)] public float maxForwardAngle = 10f;
        [Tooltip("En fazla yana savrulma (derece).")]
        [Range(0f, 60f)] public float maxSideAngle = 30f;
        [Tooltip("İvmenin ters yöne yaylanma etkisi (derece / m/s²). Ani kalkış ve fren buradan gelir.")]
        [Range(0f, 5f)] public float accelerationKick = 1.4f;
        [Tooltip("Bu ivmenin üstü kesilir (m/s²); ani adım sarsıntısı patlamasın.")]
        public float maxAcceleration = 25f;
        [Tooltip("Dönüşte eteğin geride kalma oranı (derece yan savrulma / derece/s dönüş).")]
        [Range(0f, 0.5f)] public float yawLag = 0.09f;
        [Tooltip("Düşerken eteğin kalkması (derece / m/s düşüş hızı).")]
        [Range(0f, 10f)] public float fallLift = 4f;
        [Tooltip("Yükselirken eteğin aşağı bastırılması (derece / m/s). Asla öne geçmez, sadece sarkmaya çeker.")]
        [Range(0f, 10f)] public float riseSag = 3f;
        [Tooltip("Düşerken yanların açılması (derece, tam düşüş hızında).")]
        [Range(0f, 45f)] public float fallSpread = 14f;
        [Tooltip("fallSpread'in tam uygulandığı düşüş hızı (m/s).")]
        public float fallSpreadSpeed = 9f;

        [Header("Süzülüş — GlideOpen (Bölüm 11.5)")]
        [Tooltip("Süzülüşte en az geri savrulma (derece). Pelerin kanat gibi arkaya yatar.")]
        [Range(0f, 88f)] public float glidePitch = 62f;
        [Tooltip("Süzülüşte yanların iki yana açılma açısı (derece).")]
        [Range(0f, 80f)] public float glideSpread = 40f;
        [Tooltip("Süzülüşte yanal gerilme oranı (0.25 = %25 daha geniş kanat silüeti).")]
        [Range(0f, 1f)] public float glideWiden = 0.25f;
        [Tooltip("Kanat yan maskesinin tam olduğu yatay mesafe (m). Merkezden bu kadar uzaktaki kumaş tam açılır.")]
        public float wingHalfWidth = 0.3f;
        [Tooltip("Süzülüşte dalga genlik çarpanı. Kanon: ×3.")]
        public float glideWaveMultiplier = 3f;

        [Header("Rüzgâr — WindBack (Bölüm 11.8)")]
        [Tooltip("WindState gücü 1 iken pelerine çarpan hava hızı (m/s).")]
        public float windAirSpeed = 14f;
        [Tooltip("Rüzgâr karşıdan eserken en az geri savrulma (derece). ~80 = yatay dalgalanma.")]
        [Range(0f, 88f)] public float windBackPitch = 80f;
        [Tooltip("Rüzgârda dalga genlik çarpanı.")]
        public float windWaveMultiplier = 2.5f;

        [Header("Dalgalanma (flutter)")]
        [Tooltip("Durgunken dalga genliği (m). Hafif nefes alma.")]
        public float waveAmplitude = 0.012f;
        [Tooltip("Hava hızı başına ek genlik (m / m/s).")]
        public float waveAmplitudePerSpeed = 0.005f;
        [Tooltip("Dalga genliği üst sınırı (m).")]
        public float maxWaveAmplitude = 0.11f;
        [Tooltip("Durgunken dalga frekansı (Hz).")]
        public float waveFrequency = 0.6f;
        [Tooltip("Hava hızı başına ek frekans (Hz / m/s). Hızlandıkça çırpınma sıklaşır.")]
        public float waveFrequencyPerSpeed = 0.3f;
        [Tooltip("Etek boyunca dalga boyu (m).")]
        public float waveLength = 0.7f;
        [Tooltip("Yan yöndeki dalga sıklığı (rad/m). 0 = tüm genişlik aynı fazda.")]
        public float waveSideFrequency = 3f;
    }
}
