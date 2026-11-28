using Unity.Cinemachine;
using UnityEngine;
using Velum.Core;
using Velum.Player;

namespace Velum.CameraControl
{
    public class ExploreCameraTarget : MonoBehaviour
    {
        [Header("Bağımlılıklar")]
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Transform _playerTransform;

        [Header("Hassasiyet & Açı Sınırları (Bölüm 12.2)")]
        [Tooltip("Fare dönüş hassasiyeti")]
        [SerializeField] private float _mouseSensitivity = 1.5f;
        [Tooltip("Sağ çubuk hassasiyeti. 1 = tam sapmada 180°/s. Menüden değiştirilir.")]
        [Range(0.2f, 4f)] [SerializeField] private float _stickSensitivity = 1f;
        [Tooltip("Çubuğun küçük hareketlerinde hassas nişan için tepki eğrisi (1 = doğrusal).")]
        [Range(1f, 3f)] [SerializeField] private float _stickExponent = 1.6f;

        [Tooltip("Yukarı bakış sınırı (derece, negatif). -20° altına inerse kamera zemine gömülür.")]
        [SerializeField] private float _minPitch = -20f;

        [Tooltip("Aşağı bakış sınırı (derece, pozitif). Kamera karakterin üstüne en fazla bu açıyla çıkar.")]
        [SerializeField] private float _maxPitch = 45f;

        [Tooltip("Varsayılan açı. +8° = kamera hafif yukarıdan aşağı bakar; ufuk ve alttaki sis aynı kadrajda (Bölüm 12.2 'hafif yukarıdan').")]
        [SerializeField] private float _defaultPitch = 8f;

        [Header("Otomatik Ufuk Hizalama (Bölüm 12.3 Kural 2)")]
        [Tooltip("Kullanıcı kaç saniye Look girişi vermezse kamera karakter yönüne hizalanır.")]
        [SerializeField] private float _autoAlignDelay = 2.5f;

        [Tooltip("Otomatik dönüş hızı (derece/saniye). Kanon: 20°/s")]
        [SerializeField] private float _autoAlignSpeed = 20f;

        [Header("Uçuruma Düşüş (Uncharted tarzı)")]
        [Tooltip("Karakter bu dikey hızın (m/s) altında düşüyorsa ve altında zemin yoksa kamera takibi bırakır, kenarda kalıp aşağı bakar.")]
        [SerializeField] private float _fallWatchSpeed = -6f;
        [Tooltip("Altında bu mesafede (m) zemin varsa normal düşüştür; kamera takip etmeye devam eder.")]
        [SerializeField] private float _fallWatchGroundDistance = 10f;
        [Tooltip("Düşüşü izlerken kameranın en fazla aşağı bakış açısı (°).")]
        [SerializeField] private float _fallMaxPitch = 75f;
        [Tooltip("Düşen karaktere dönüş yumuşaklığı (s).")]
        [SerializeField] private float _fallLookSmoothTime = 0.25f;
        [Tooltip("İzleme bitip (süzülme/tutunma) takip geri başlarken omuza dönüş yumuşaklığı (s).")]
        [SerializeField] private float _reattachSmoothTime = 0.3f;

        [Header("Sinematik İpucu")]
        [Tooltip("İpucu odağına dönüş yumuşaklığı (s). Fare/stick hareketi ipucunu hemen bırakır.")]
        [SerializeField] private float _hintTurnSmoothTime = 0.5f;
        [Tooltip("İpucunun ilk bu kadar saniyesinde (s) fare hareketi ipucunu bırakmaz: kamera odağa kilitlenir (öğretici anlar). 0 = kapalı.")]
        [SerializeField] private float _hintForceTime = 1f;

        [Header("Omuz Yüksekliği Ofseti")]
        [Tooltip("Kameranın odaklandığı karakter gövde noktası. Scene ekranından oklarla veya Transform'dan elle taşındığında otomatik eşitlenir.")]
        [SerializeField] private Vector3 _targetOffset = new Vector3(0f, 1.30f, 0f);

        public float MouseSensitivity { get => _mouseSensitivity; set => _mouseSensitivity = Mathf.Clamp(value, 0.2f, 4f); }
        public float StickSensitivity { get => _stickSensitivity; set => _stickSensitivity = Mathf.Clamp(value, 0.2f, 4f); }
        public bool InvertY { get; set; }
        public Vector3 TargetOffset
        {
            get => _targetOffset;
            set => _targetOffset = value;
        }

        public float DefaultPitch
        {
            get => _defaultPitch;
            set => _defaultPitch = Mathf.Clamp(value, _minPitch, _maxPitch);
        }

        private const float FallAimHeight = 1f;
        private const float MinAimHorizontal = 0.3f;
        private const float ReattachDoneDistance = 0.05f;

        private const float StickBaseSpeed = 180f;

        private const float MaxStickStep = 0.05f;

        private float _yaw;
        private float _pitch;
        private float _lastLookInputTime;

        private PlayerController _player;
        private bool _watchingFall;
        private bool _reattaching;
        private Vector3 _reattachVelocity;
        private float _yawVelocity;
        private float _pitchVelocity;

        private float _hintUntil;
        private float _hintForcedUntil;
        private Vector3 _hintFocus;
        private Transform _hintFollow;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (transform.parent != null && transform.localPosition.sqrMagnitude > 0.001f)
            {
                _targetOffset = transform.localPosition;
            }
        }
#endif

        private void Awake()
        {
            if (_playerTransform == null && transform.parent != null)
            {
                _playerTransform = transform.parent;
            }

            if (_input == null && _playerTransform != null)
            {
                _input = _playerTransform.GetComponent<PlayerInputReader>();
            }
            if (_playerTransform != null) _player = _playerTransform.GetComponent<PlayerController>();

            if (transform.parent != null && transform.localPosition.sqrMagnitude > 0.001f)
            {
                _targetOffset = transform.localPosition;
            }

            _mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Velum.MouseSensitivity", _mouseSensitivity), 0.2f, 4f);
            _stickSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Velum.StickSensitivity", _stickSensitivity), 0.2f, 4f);
            InvertY = PlayerPrefs.GetInt("Velum.InvertY", InvertY ? 1 : 0) == 1;

            if (_playerTransform != null)
            {
                _yaw = _playerTransform.eulerAngles.y;
            }
            else
            {
                _yaw = transform.eulerAngles.y;
            }
            _pitch = _defaultPitch;
            _lastLookInputTime = Time.time;
        }

        private void OnEnable()
        {
            VelumEvents.PlayerWarped += OnPlayerWarped;
            VelumEvents.KillVolumeEntered += OnKillVolume;
            VelumEvents.CinematicHintStarted += OnCinematicHint;
            VelumEvents.CinematicFollowStarted += OnCinematicFollow;
            GamePause.Changed += OnPauseChanged;
        }

        private void OnDisable()
        {
            VelumEvents.PlayerWarped -= OnPlayerWarped;
            VelumEvents.KillVolumeEntered -= OnKillVolume;
            VelumEvents.CinematicHintStarted -= OnCinematicHint;
            VelumEvents.CinematicFollowStarted -= OnCinematicFollow;
            GamePause.Changed -= OnPauseChanged;
        }

        private void OnPauseChanged(bool paused) => LockCursor(!paused);

        private void OnKillVolume()
        {
            if (!_watchingFall) BeginFallWatch();
        }

        private void OnCinematicFollow(Transform target, float duration, float forceTime)
        {
            if (target == null) return;
            OnCinematicHint(target.position, duration, 0f);
            _hintForcedUntil = Time.time + Mathf.Min(duration, forceTime);
            _hintFollow = target;
        }

        private void OnCinematicHint(Vector3 focus, float duration, float fov)
        {
            _hintFollow = null;
            _hintFocus = focus;
            _hintUntil = Time.time + duration;
            _hintForcedUntil = Time.time + Mathf.Min(duration, _hintForceTime);
            _yawVelocity = 0f;
            _pitchVelocity = 0f;
        }

        private void OnPlayerWarped(Vector3 delta, Quaternion rotation)
        {
            _watchingFall = false;
            _reattaching = false;
            _hintUntil = 0f;
            _hintForcedUntil = 0f;
            _hintFollow = null;
            _yaw = rotation.eulerAngles.y;
            _pitch = _defaultPitch;
            _lastLookInputTime = Time.time;
            if (_playerTransform != null) transform.position = _playerTransform.TransformPoint(_targetOffset);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            CinemachineCore.OnTargetObjectWarped(transform, delta);
        }

        private void Start()
        {
            LockCursor(!GamePause.IsPaused);
        }

        private void LateUpdate()
        {
            if (_watchingFall)
            {
                if (FallWatchEnded()) EndFallWatch();
                else
                {
                    TickFallWatch();
                    return;
                }
            }

            if (_playerTransform != null)
            {
                Vector3 follow = _playerTransform.TransformPoint(_targetOffset);
                if (_reattaching)
                {
                    transform.position = Vector3.SmoothDamp(transform.position, follow, ref _reattachVelocity, _reattachSmoothTime);
                    _reattaching = (transform.position - follow).sqrMagnitude > ReattachDoneDistance * ReattachDoneDistance;
                }
                else
                {
                    transform.position = follow;
                }
            }

            Vector2 lookInput = _input != null && !GamePause.IsPaused ? _input.LookInput : Vector2.zero;
            if (Time.time < _hintForcedUntil) lookInput = Vector2.zero;

            if (lookInput.sqrMagnitude > 0.001f)
            {
                _hintUntil = 0f;
                _lastLookInputTime = Time.time;

                if (_input != null && _input.LookFromGamepad)
                {
                    float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStickStep);
                    float yawHizi = CubukEgrisi(lookInput.x) * _stickSensitivity * StickBaseSpeed * dt;
                    float pitchHizi = CubukEgrisi(lookInput.y) * _stickSensitivity * StickBaseSpeed * dt;
                    _yaw += yawHizi;
                    if (InvertY) _pitch += pitchHizi; else _pitch -= pitchHizi;
                }
                else
                {
                    _yaw += lookInput.x * _mouseSensitivity * 0.1f;
                    if (InvertY) _pitch += lookInput.y * _mouseSensitivity * 0.1f; else _pitch -= lookInput.y * _mouseSensitivity * 0.1f;
                }
                _pitch = Mathf.Clamp(_pitch, _minPitch, _maxPitch);
            }
            else if (Time.time < _hintUntil)
            {
                _lastLookInputTime = Time.time;
                if (_hintFollow != null)
                {
                    if (_hintFollow.gameObject.activeInHierarchy) _hintFocus = _hintFollow.position;
                    else _hintUntil = 0f;
                }
                AimAt(_hintFocus, _maxPitch, _hintTurnSmoothTime);
            }
            else
            {
                bool isMoving = _input != null && _input.MoveInput.sqrMagnitude > 0.01f;
                if (isMoving && (Time.time - _lastLookInputTime) > _autoAlignDelay && _playerTransform != null)
                {
                    float targetYaw = _playerTransform.eulerAngles.y;
                    _yaw = Mathf.MoveTowardsAngle(_yaw, targetYaw, _autoAlignSpeed * Time.deltaTime);
                    _pitch = Mathf.MoveTowards(_pitch, _defaultPitch, (_autoAlignSpeed * 0.5f) * Time.deltaTime);
                }
            }

            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            if (ShouldWatchFall()) BeginFallWatch();
        }

        private float CubukEgrisi(float v)
        {
            float a = Mathf.Abs(v);
            return a <= 0.0001f ? 0f : Mathf.Sign(v) * Mathf.Pow(a, _stickExponent);
        }

        private bool ShouldWatchFall()
        {
            if (_player == null || _player.CurrentState != _player.AirborneStateInstance) return false;
            if (_player.Motor.VerticalVelocity > _fallWatchSpeed) return false;
            return _player.Probe.GroundDistance(_fallWatchGroundDistance) >= _fallWatchGroundDistance;
        }

        private bool FallWatchEnded()
        {
            if (_player == null) return true;
            PlayerState state = _player.CurrentState;
            return state != _player.AirborneStateInstance && state != _player.CinematicLockStateInstance;
        }

        private void BeginFallWatch()
        {
            _watchingFall = true;
            _hintUntil = 0f;
            _yawVelocity = 0f;
            _pitchVelocity = 0f;
        }

        private void EndFallWatch()
        {
            _watchingFall = false;
            _reattaching = true;
            _reattachVelocity = Vector3.zero;
            _lastLookInputTime = Time.time;
        }

        private void TickFallWatch()
        {
            if (_playerTransform != null)
                AimAt(_playerTransform.position + Vector3.up * FallAimHeight, _fallMaxPitch, _fallLookSmoothTime);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void AimAt(Vector3 point, float maxPitch, float smoothTime)
        {
            Vector3 dir = point - transform.position;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            float flatLength = flat.magnitude;
            if (flatLength > MinAimHorizontal)
            {
                float targetYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                _yaw = Mathf.SmoothDampAngle(_yaw, targetYaw, ref _yawVelocity, smoothTime);
            }
            float targetPitch = Mathf.Clamp(Mathf.Atan2(-dir.y, Mathf.Max(flatLength, 0.001f)) * Mathf.Rad2Deg, _minPitch, maxPitch);
            _pitch = Mathf.SmoothDampAngle(_pitch, targetPitch, ref _pitchVelocity, smoothTime);
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
