using System.Collections.Generic;
using UnityEngine;

namespace Velum.Interaction
{
    [RequireComponent(typeof(Rigidbody))]
    public partial class PushableBlock : MonoBehaviour
    {
        private static readonly List<PushableBlock> _all = new List<PushableBlock>();

        public static IReadOnlyList<PushableBlock> All => _all;

        [Header("Kurulum")]
        [Tooltip("İtme tarafı. Konumu = etkileşim alanının merkezi (yer seviyesi, yüzün önünde), mavi ok (Z) bloğun içine (itme yönüne) bakar. Oyuncunun duruş mesafesi PlayerTuning.pushStandDistance'tır.")]
        [SerializeField] private Transform _pushFace;
        [Tooltip("Bloğun oturacağı nokta.")]
        [SerializeField] private PushSnapTarget _snapTarget;

        [Header("Hareket (Bölüm 11.7)")]
        [Tooltip("Blok hız üst sınırı (m/s). Asıl hız itme klibinin hamlelerinden gelir (K-17).")]
        [SerializeField] private float _slideSpeed = 0.9f;
        [Tooltip("Hedefe bu mesafe kala yavaşlamaya başlar (m). Kanon: 0.3.")]
        [SerializeField] private float _easeOutDistance = 0.3f;
        [Tooltip("Hızın üst sınıra 0'dan çıkma süresi (s). Küçük = blok hamleleri keskin izler, büyük = taş daha ağır/yumuşak.")]
        [SerializeField] private float _accelerationTime = 0.35f;

        [Header("Etkileşim alanı (Bölüm 11.7.2)")]
        [Tooltip("PushFace önündeki alanın derinliği (m). Geniş tutulur: oyuncu milimetrik durmak zorunda kalmaz, PushState hizalar.")]
        [SerializeField] private float _zoneDepth = 2.2f;
        [Tooltip("PushFace önündeki alanın genişliği (m).")]
        [SerializeField] private float _zoneWidth = 2.5f;
        [Tooltip("Oyuncunun bloğa bakış açısı toleransı (°).")]
        [SerializeField] private float _maxFacingAngle = 65f;

        [Header("Yarım kalan itme")]
        [Tooltip("Blok hedefe bu mesafeden (m) yakınsa ve oyuncu itmiyorsa kendiliğinden hedefe süzülüp oturur. 0 = kapalı. Oyuncu bloğu \"sona gelmiş\" sanıp bırakınca kapı açılmama hatasını önler.")]
        [SerializeField, Min(0f)] private float _otomatikTamamlaMesafe = 0.25f;
        [Tooltip("Otomatik tamamlama süzülme hızı (m/s).")]
        [SerializeField, Min(0.05f)] private float _otomatikTamamlaHiz = 0.35f;

        [Header("Gizlenme")]
        [Tooltip("Açıksa oyuncu bu bloğu iterken Gözcü, kovalayan duman ve Efendi onu göremez (yalnız 02E düşen taş).")]
        [SerializeField] private bool _itilirkenGizler;

        [Header("Çözüldükten sonra")]
        [Tooltip("Oturunca geçeceği layer (Bölüm 11.7.4: Climbable). Boşsa değişmez.")]
        [SerializeField] private string _solvedLayerName = "Climbable";

        [Header("Geri bildirim (opsiyonel)")]
        [Tooltip("İtme sırasında oynayan toz parçacığı.")]
        [SerializeField] private ParticleSystem _dust;
        [Tooltip("İtme sırasında döngüde çalan taş sürtünme sesi.")]
        [SerializeField] private AudioSource _scrapeLoop;

        private const float FaceTolerance = 0.25f;

        private Rigidbody _rb;
        private Vector3 _goal;
        private float _driveSpeed;
        private float _speed;
        private float _faceDepth;
        private Vector3 _start;
        private float _startDistance;
        private float _sonHareketZamani;
        private bool _itildi;

        public bool IsSolved { get; private set; }
        public Transform PushFace => _pushFace;
        public Vector3 PushDirection { get; private set; }
        public float SlideSpeed => _slideSpeed;
        public bool ItilirkenGizler => _itilirkenGizler;

        public float Progress01 => IsSolved ? 1f : (_mode == PushMode.SingleTarget && _startDistance > 0.001f ? Mathf.Clamp01(1f - Vector3.Distance(_rb.position, _goal) / _startDistance) : 0f);

        public float RemainingDistance => IsSolved ? 0f : (_mode == PushMode.SingleTarget && _rb != null ? Vector3.Distance(_rb.position, _goal) : 0f);

        public float LastActiveTime => _sonHareketZamani;
        public Vector3 StartPosition => _start;

        public Vector3 SurfacePoint => _mode == PushMode.SingleTarget ? _pushFace.position + PushDirection * _faceDepth : GridSurfacePoint;

        public float CurrentSpeed => _speed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (GetComponent<Collider>() == null)
                Debug.LogError("[PushableBlock] Collider yok: blok içinden geçilir. Velum/Onarım/Mekanizma Collider Onar.", this);
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (GetComponent<PushableAura>() == null) gameObject.AddComponent<PushableAura>();

            if (_mode != PushMode.SingleTarget)
            {
                AwakeGrid();
                return;
            }

            if (_pushFace == null || _snapTarget == null)
            {
                Debug.LogError("[PushableBlock] PushFace ve SnapTarget atanmalı.", this);
                enabled = false;
                return;
            }

            _goal = _snapTarget.transform.position;
            _start = _rb.position;
            _startDistance = Vector3.Distance(_start, _goal);
            _sonHareketZamani = -1f;
            Vector3 dir = Vector3.ProjectOnPlane(_goal - _rb.position, Vector3.up);
            PushDirection = dir.sqrMagnitude > 0.0001f ? dir.normalized : _pushFace.forward;
            _faceDepth = MeasureFaceDepth();
        }

        private float MeasureFaceDepth()
        {
            var col = GetComponent<Collider>();
            var ray = new Ray(_pushFace.position + Vector3.up * 0.5f, PushDirection);
            if (col != null && col.Raycast(ray, out RaycastHit hit, 5f)) return hit.distance;
            Debug.LogWarning("[PushableBlock] PushFace'ten blok yüzeyi bulunamadı; PushFace yüzeyin önünde ve bloğa bakmalı.", this);
            return 0f;
        }

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        public bool CanPushFrom(Vector3 playerPosition, Vector3 playerForward)
        {
            if (_mode != PushMode.SingleTarget) return CanPushFromGrid(playerPosition, playerForward);
            if (IsSolved || !enabled) return false;

            Vector3 local = _pushFace.InverseTransformPoint(playerPosition);
            bool inZone = local.z <= FaceTolerance && local.z >= -_zoneDepth && Mathf.Abs(local.x) <= _zoneWidth * 0.5f;
            if (!inZone) return false;

            return Vector3.Angle(Vector3.ProjectOnPlane(playerForward, Vector3.up), PushDirection) <= _maxFacingAngle;
        }

        public bool TryGetApproach(Vector3 playerPos, float standDistance, out Vector3 stand, out Quaternion rotation)
        {
            stand = default;
            rotation = default;
            if (IsSolved || !enabled) return false;

            Vector3 dir;
            Vector3 surface;
            if (_mode == PushMode.SingleTarget)
            {
                dir = PushDirection;
                surface = SurfacePoint;
            }
            else
            {
                if (!GridApproachDirection(playerPos, out dir, out surface)) return false;
            }

            if (Vector3.Dot(Vector3.ProjectOnPlane(playerPos - surface, Vector3.up), -dir) < -0.3f) return false;

            stand = surface - dir * standDistance;
            rotation = Quaternion.LookRotation(dir, Vector3.up);
            return true;
        }

        public void Drive(float speed)
        {
            if (_mode != PushMode.SingleTarget)
            {
                DriveGrid(speed);
                return;
            }
            _driveSpeed = IsSolved ? 0f : Mathf.Max(0f, speed);
            if (_driveSpeed > 0.01f) { _itildi = true; _sonHareketZamani = Time.time; }
        }

        private void FixedUpdate()
        {
            if (_mode != PushMode.SingleTarget)
            {
                FixedUpdateGrid();
                return;
            }
            if (IsSolved) return;

            float remaining = Vector3.Distance(_rb.position, _goal);
            float target = Mathf.Min(_driveSpeed, _slideSpeed);

            if (_itildi && _driveSpeed <= 0.01f && _otomatikTamamlaMesafe > 0f && remaining < _otomatikTamamlaMesafe)
                target = _otomatikTamamlaHiz;
            if (_easeOutDistance > 0.0001f && remaining < _easeOutDistance)
                target *= Mathf.Max(0.15f, remaining / _easeOutDistance);

            float rate = _slideSpeed / Mathf.Max(0.01f, _accelerationTime);
            _speed = Mathf.MoveTowards(_speed, target, rate * Time.fixedDeltaTime);

            UpdateFeedback(_speed > 0.05f);

            if (_speed <= 0f) return;

            _sonHareketZamani = Time.time;
            Vector3 next = Vector3.MoveTowards(_rb.position, _goal, _speed * Time.fixedDeltaTime);
            _rb.MovePosition(next);

            if ((next - _goal).sqrMagnitude < 0.0001f) Solve();
        }

        private void Solve()
        {
            IsSolved = true;
            _driveSpeed = 0f;
            _speed = 0f;
            UpdateFeedback(false);

            int layer = string.IsNullOrEmpty(_solvedLayerName) ? -1 : LayerMask.NameToLayer(_solvedLayerName);
            if (layer >= 0) gameObject.layer = layer;

            _snapTarget.NotifySnapped();
        }

        public void ApplySolvedInstant()
        {
            if (IsSolved || _mode != PushMode.SingleTarget || _rb == null || !enabled) return;
            _rb.position = _goal;
            transform.position = _goal;
            IsSolved = true;
            _driveSpeed = 0f;
            _speed = 0f;
            int layer = string.IsNullOrEmpty(_solvedLayerName) ? -1 : LayerMask.NameToLayer(_solvedLayerName);
            if (layer >= 0) gameObject.layer = layer;
        }

        private void UpdateFeedback(bool moving)
        {
            if (_dust != null)
            {
                if (moving && !_dust.isPlaying) _dust.Play();
                else if (!moving && _dust.isPlaying) _dust.Stop();
            }
            if (_scrapeLoop != null)
            {
                if (moving && !_scrapeLoop.isPlaying) _scrapeLoop.Play();
                else if (!moving && _scrapeLoop.isPlaying) _scrapeLoop.Stop();
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_pushFace == null) return;
            Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.5f);
            Gizmos.matrix = _pushFace.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 0.75f, -_zoneDepth * 0.5f), new Vector3(_zoneWidth, 1.5f, _zoneDepth));
            Gizmos.matrix = Matrix4x4.identity;
            if (_snapTarget != null) Gizmos.DrawLine(transform.position, _snapTarget.transform.position);
        }
#endif
    }
}
