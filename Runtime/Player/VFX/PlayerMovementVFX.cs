using UnityEngine;

namespace Velum.Player.VFX
{
    public class PlayerMovementVFX : MonoBehaviour
    {
        [Header("Bağımlılıklar")]
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerMotor _motor;

        [Header("Parçacık Sistemleri")]
        [Tooltip("Yürürken ve koşarken ayaklardan kalkan beyaz anime duman/toz.")]
        [SerializeField] private ParticleSystem _footDustPS;

        [Tooltip("Yüksek hızda koşarken ayakların arkasından süzülen rüzgar / hız çizgileri (Speedlines).")]
        [SerializeField] private ParticleSystem _speedLinesPS;

        [Tooltip("Zıplamadan veya yüksekten yere inildiğinde yayılan zemin tozu halkası.")]
        [SerializeField] private ParticleSystem _landBurstPS;

        [Header("Trails FX (Sarı Koşu İzi)")]
        [Tooltip("İz bu hızın (m/s) ÜSTÜNE çıkınca açılır. Koşu hızına (PlayerTuning.runSpeed) yakın tut ki sadece tam koşuda çıksın.")]
        [SerializeField] private float _trailOnSpeed = 4.8f;
        [Tooltip("İz bu hızın (m/s) ALTINA düşünce kapanır. Açılma eşiğinden düşük olmalı; eşikte titreyip aç/kapa yapmayı önler.")]
        [SerializeField] private float _trailOffSpeed = 4.2f;
        [Tooltip("İzin karakterin sırtının kaç metre arkasından başlayacağı.")]
        [SerializeField] private float _trailGapDistance = 1f;
        [Tooltip("İz açılıp kapandığında Console'a tek satır log düşer (sadece Editor). Ayar bitince kapat.")]
        [SerializeField] private bool _logTrailToggles = true;

        [Header("Hız Eşikleri (m/s)")]
        [Tooltip("Bu hızın altında ayak tozu çıkmaz.")]
        [SerializeField] private float _minWalkSpeed = 0.8f;

        [Tooltip("Bu hızın üzerinde hız çizgileri devreye girer.")]
        [SerializeField] private float _minSprintSpeed = 3.6f;

        [Tooltip("Maksimum hız (koşu referansı).")]
        [SerializeField] private float _maxRunSpeed = 5.8f;

        [Header("Emisyon Hızları (Parçacık / Saniye)")]
        [SerializeField] private float _walkDustRate = 8f;
        [SerializeField] private float _runDustRate = 24f;
        [SerializeField] private float _sprintSpeedLinesRate = 18f;

        private ParticleSystem.EmissionModule _dustEmission;
        private ParticleSystem.EmissionModule _speedLinesEmission;
        private ITrailToggle _trail;

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<PlayerController>();
            if (_motor == null) _motor = GetComponent<PlayerMotor>();

            if (_footDustPS != null) _dustEmission = _footDustPS.emission;
            if (_speedLinesPS != null) _speedLinesEmission = _speedLinesPS.emission;

            _trail = GetComponent<ITrailToggle>();
        }

        private void Start()
        {
            if (_trail == null)
            {
                Debug.LogWarning("[PlayerMovementVFX] Aynı objede TrailsFXBridge (ITrailToggle) yok; sarı iz hiç açılmayacak. " +
                                 "Menü: Velum/VFX/Setup Subtle Golden Trail.", this);
                return;
            }

            if (_controller != null && _controller.Tuning != null)
                _trail.ConfigureGap(_trailGapDistance, _controller.Tuning.runSpeed);
        }

        private void LateUpdate()
        {
            if (_motor == null || _controller == null) return;

            bool isGrounded = _motor.IsGrounded;

            float currentSpeed = _controller.CurrentHorizontalSpeed;

            if (_footDustPS != null)
            {
                if (isGrounded && currentSpeed >= _minWalkSpeed)
                {
                    float speedT = Mathf.InverseLerp(_minWalkSpeed, _maxRunSpeed, currentSpeed);
                    float targetRate = Mathf.Lerp(_walkDustRate, _runDustRate, speedT);

                    _dustEmission.enabled = true;
                    _dustEmission.rateOverTime = targetRate;

                    if (!_footDustPS.isPlaying) _footDustPS.Play();
                }
                else
                {
                    _dustEmission.enabled = false;
                }
            }

            if (_speedLinesPS != null)
            {
                if (isGrounded && currentSpeed >= _minSprintSpeed)
                {
                    float sprintT = Mathf.InverseLerp(_minSprintSpeed, _maxRunSpeed, currentSpeed);
                    float targetRate = Mathf.Lerp(4f, _sprintSpeedLinesRate, sprintT);

                    _speedLinesEmission.enabled = true;
                    _speedLinesEmission.rateOverTime = targetRate;

                    if (!_speedLinesPS.isPlaying) _speedLinesPS.Play();
                }
                else
                {
                    _speedLinesEmission.enabled = false;
                }
            }

            if (_trail != null)
            {
                bool sharpTurn = _controller.CurrentState == _controller.GroundedStateInstance
                                 && _controller.GroundedStateInstance.IsSharpTurning;

                if (sharpTurn)
                {
                    if (_trail.Active)
                    {
                        _trail.Active = false;
                        _trail.ClearTrail();
                        LogTrail("OFF (pivot, iz silindi)", currentSpeed);
                    }
                }
                else if (!_trail.Active && currentSpeed >= _trailOnSpeed)
                {
                    _trail.Active = true;
                    LogTrail("ON", currentSpeed);
                }
                else if (_trail.Active && currentSpeed < _trailOffSpeed)
                {
                    _trail.Active = false;
                    LogTrail("OFF", currentSpeed);
                }
            }
        }

        private void LogTrail(string state, float speed)
        {
#if UNITY_EDITOR
            if (_logTrailToggles)
                Debug.Log($"[TrailsFX] Trail {state} - Hız: {speed:F2} m/s (cc.velocity: {_motor.HorizontalSpeed:F2} m/s)", this);
#endif
        }

        public void PlayLandBurst(float fallHeight)
        {
            if (_landBurstPS == null) return;

            int count = fallHeight > 2.0f ? 22 : 10;
            _landBurstPS.Emit(count);
        }

        public void PlaySkidBurst()
        {
            if (_footDustPS == null) return;
            _footDustPS.Emit(8);
        }

        public void SetReferences(ParticleSystem footDust, ParticleSystem speedLines, ParticleSystem landBurst)
        {
            _footDustPS = footDust;
            _speedLinesPS = speedLines;
            _landBurstPS = landBurst;

            if (_footDustPS != null) _dustEmission = _footDustPS.emission;
            if (_speedLinesPS != null) _speedLinesEmission = _speedLinesPS.emission;
        }
    }
}
