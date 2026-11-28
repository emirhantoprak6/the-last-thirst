using UnityEngine;

namespace Velum.CameraControl
{
    [CreateAssetMenu(menuName = "Velum/Camera/Signature Lens", fileName = "CL_Imza")]
    public class SignatureLens : ScriptableObject
    {
        [Tooltip("İmza yatay görüş açısı (derece), referans ekran oranında. K-32: 100–120 arası, varsayılan 110.")]
        [Range(100f, 120f)] [SerializeField] private float _horizontalFov = 110f;

        [Tooltip("Yatay FOV'un ölçüldüğü ekran oranı (genişlik/yükseklik). 16:9 = 1.7778. Dikey açı bu orandan bir kez hesaplanır.")]
        [SerializeField] private float _referenceAspect = 16f / 9f;

        [Tooltip("Açıkken profillerin ve sinematik ipucunun FOV değeri yok sayılır; lens hiç değişmez. Kapalıyken eski profil FOV'ları geçerli.")]
        [SerializeField] private bool _locked = true;

        public bool Locked => _locked;
        public float HorizontalFov => _horizontalFov;

        public float VerticalFov
        {
            get
            {
                float aspect = Mathf.Max(_referenceAspect, 0.1f);
                float halfH = _horizontalFov * 0.5f * Mathf.Deg2Rad;
                return 2f * Mathf.Atan(Mathf.Tan(halfH) / aspect) * Mathf.Rad2Deg;
            }
        }
    }
}
