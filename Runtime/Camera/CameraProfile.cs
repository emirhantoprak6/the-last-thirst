using UnityEngine;

namespace Velum.CameraControl
{
    [CreateAssetMenu(menuName = "Velum/Camera Profile", fileName = "CP_New")]
    public class CameraProfile : ScriptableObject
    {
        [Header("Kadraj")]
        [Tooltip("Kameranın omuz noktasının arkasındaki mesafesi (m).")]
        [SerializeField] private float _cameraDistance = 4.2f;

        [Tooltip("Dikey görüş açısı (derece).")]
        [SerializeField] private float _fieldOfView = 60f;

        [Tooltip("Omuz pivotu (karakter yerel uzayı). X sağ omuz, Y yukarı.")]
        [SerializeField] private Vector3 _shoulderOffset = new Vector3(0.40f, 0.30f, 0f);

        [Tooltip("Otomatik hizalamanın döndüğü pitch (derece). + = yukarıdan aşağı bakar, - = aşağıdan yukarı bakar. Oyuncunun fare açısını asla zorla değiştirmez.")]
        [SerializeField] private float _defaultPitch = 8f;

        [Header("Geçiş (SmoothDamp süresi, s)")]
        [Tooltip("Mesafe bu profile ne kadar yumuşak otursun. Hedefe ~2 katı sürede ulaşır.")]
        [SerializeField] private float _distanceSmoothTime = 0.5f;

        [Tooltip("FOV geçiş yumuşaklığı. Mesafeden biraz yavaş olursa zoom hissi vermez.")]
        [SerializeField] private float _fovSmoothTime = 0.6f;

        [Tooltip("Omuz ofseti geçiş yumuşaklığı.")]
        [SerializeField] private float _offsetSmoothTime = 0.4f;

        [Header("Kamera Gürültüsü")]
        [Tooltip("Bu profil tam etkindeyken gürültü genliği. Rüzgâr profilinde WindState.Strength ile, itme profilinde blok hızıyla ölçeklenir. 0 = titreme yok.")]
        [SerializeField] private float _noiseAmplitude;

        [Tooltip("Gürültü frekansı. Düşük = ağır, organik salınım; yüksek = ucuz sarsıntı.")]
        [SerializeField] private float _noiseFrequency = 0.6f;

        public float CameraDistance => _cameraDistance;
        public float FieldOfView => _fieldOfView;
        public Vector3 ShoulderOffset => _shoulderOffset;
        public float DefaultPitch => _defaultPitch;
        public float DistanceSmoothTime => _distanceSmoothTime;
        public float FovSmoothTime => _fovSmoothTime;
        public float OffsetSmoothTime => _offsetSmoothTime;
        public float NoiseAmplitude => _noiseAmplitude;
        public float NoiseFrequency => _noiseFrequency;
    }
}
