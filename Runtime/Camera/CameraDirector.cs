using Unity.Cinemachine;
using UnityEngine;
using Velum.Core;
using Velum.Player;
using Velum.World;

namespace Velum.CameraControl
{
    [RequireComponent(typeof(CinemachineCamera))]
    [RequireComponent(typeof(CinemachineThirdPersonFollow))]
    public class CameraDirector : MonoBehaviour
    {
        [Header("Bağımlılıklar")]
        [SerializeField] private PlayerController _player;
        [SerializeField] private ExploreCameraTarget _cameraTarget;
        [Tooltip("Rüzgâr ve itme titremesi için. Boşsa titreme uygulanmaz.")]
        [SerializeField] private CinemachineBasicMultiChannelPerlin _noise;

        [Header("İmza Lens (K-32)")]
        [Tooltip("Oyunun tek geniş açısı. Kilitliyse profil ve ipucu FOV'ları yok sayılır. Boşsa eski profil FOV'ları geçerli.")]
        [SerializeField] private SignatureLens _lens;

        [Header("Yer Profilleri (hıza göre sürekli karışır)")]
        [SerializeField] private CameraProfile _idle;
        [SerializeField] private CameraProfile _walk;
        [SerializeField] private CameraProfile _run;

        [Header("Durum Profilleri")]
        [SerializeField] private CameraProfile _jump;
        [SerializeField] private CameraProfile _glide;
        [SerializeField] private CameraProfile _ledge;
        [SerializeField] private CameraProfile _climbUp;
        [SerializeField] private CameraProfile _push;
        [Tooltip("Dar kaya yarığı: omuz üstü yakın takip, adım attıkça kaya sürtünme titremesi. Boşsa yer profili kullanılır.")]
        [SerializeField] private CameraProfile _narrowPassage;
        [Tooltip("Buton, kol, kapı, taş alma ve nişansız fırlatma: karakterin dibine giren sinematik açı. Boşsa kadraj değişmez.")]
        [SerializeField] private CameraProfile _interact;
        [Tooltip("Taş nişanı (sağ tık): sağ omuz üstü dar kadraj. Boşsa etkileşim profili kullanılır.")]
        [SerializeField] private CameraProfile _aim;
        [Tooltip("Yeşil küre nişanı (sağ tık, K-28): hafif zoom. Boşsa taş nişanı profili (_aim) kullanılır.")]
        [SerializeField] private CameraProfile _orbAim;

        [Header("Aksiyon Katmanı (K-32: olay anında omuza yaklaşır ve titrer)")]
        [Tooltip("Aksiyon tepe kadrajı (yakın omuz + titreme). Boşsa aksiyon katmanı kapalı.")]
        [SerializeField] private CameraProfile _action;
        [Tooltip("Küçük duman bu mesafedeyken (m) aksiyon en düşük kovalama düzeyinde başlar.")]
        [SerializeField] private float _chaseFarDistance = 18f;
        [Tooltip("Küçük duman bu mesafeye (m) girince aksiyon tam (1).")]
        [SerializeField] private float _chaseNearDistance = 4f;
        [Tooltip("Kovalama başlar başlamaz (duman uzaktayken) aksiyon düzeyi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _chaseBaseLevel = 0.45f;
        [Tooltip("Dumanların Efendisi oyuncuyu fark etmişken aksiyon düzeyi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _masterAlertLevel = 0.6f;
        [Tooltip("Efendi'ye küre isabetinde anlık aksiyon darbesi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _masterHitPulse = 0.8f;
        [Tooltip("Darbenin (CameraJolt, isabet) sönme süresi (s).")]
        [SerializeField] private float _pulseDecayTime = 1.4f;
        [Tooltip("Aksiyona giriş süresi (s, 0→1). Kısa: tehlike gelince kamera hemen omuza atlar.")]
        [SerializeField] private float _actionRiseTime = 0.35f;
        [Tooltip("Aksiyondan çıkış süresi (s, 1→0). Uzun: tehlike geçince kamera yavaşça geri açılır.")]
        [SerializeField] private float _actionFallTime = 2.2f;

        [Header("Dar Geçit Adım Titremesi")]
        [Tooltip("Dar geçitte dururken titremenin oranı (0–1). Yan adım hızlandıkça CP_NarrowPassage genliğine çıkar.")]
        [Range(0f, 1f)] [SerializeField] private float _narrowIdleNoiseScale = 0.2f;

        [Header("Sinematik İpucu")]
        [Tooltip("İpucu FOV'una giriş/çıkış yumuşaklığı (s).")]
        [SerializeField] private float _hintFovSmoothTime = 0.6f;

        [Header("Kapalı Alan (InteriorZone içinde yer ve zıplama profillerinin yerine geçer)")]
        [Tooltip("Mağara/tünel/tapınak kadrajı. Boşsa kapalı alanda kamera değişmez.")]
        [SerializeField] private CameraProfile _interior;

        [Header("Rüzgâr Katmanı (WindState.Strength ile yer profillerinin üstüne karışır)")]
        [SerializeField] private CameraProfile _wind;

        [Tooltip("Titremenin açılıp sönme yumuşaklığı (s). ~2 katı sürede tamamen söner.")]
        [SerializeField] private float _noiseSmoothTime = 0.75f;

        [Header("İtme Eforu (CP_Push gürültüsünü ölçekler)")]
        [Tooltip("Blok dururken (sadece tutarken) itme titremesinin oranı (0–1). 0 = tutarken kamera sakin.")]
        [Range(0f, 1f)] [SerializeField] private float _pushHoldNoiseScale = 0.3f;
        [Tooltip("Blok bu hıza (m/s) ulaşınca titreme CP_Push genliğine tam çıkar.")]
        [SerializeField] private float _pushFullNoiseSpeed = 0.35f;

        private CinemachineCamera _camera;
        private CinemachineThirdPersonFollow _follow;

        private Frame _target;
        private float _distanceVelocity;
        private float _fovVelocity;
        private Vector3 _offsetVelocity;
        private float _noiseAmplitudeVelocity;
        private float _noiseAmplitude;
        private float _noiseFrequencyVelocity;
        private CameraProfile _stateNoise;
        private float _stateNoiseScale;
        private float _hintUntil;
        private float _hintFov;
        private float _actionLevel;
        private float _pulse;

        private struct Frame
        {
            public float Distance;
            public float Fov;
            public Vector3 Shoulder;
            public float Pitch;
            public float DistanceSmooth;
            public float FovSmooth;
            public float OffsetSmooth;

            public static Frame From(CameraProfile p) => new Frame
            {
                Distance = p.CameraDistance,
                Fov = p.FieldOfView,
                Shoulder = p.ShoulderOffset,
                Pitch = p.DefaultPitch,
                DistanceSmooth = p.DistanceSmoothTime,
                FovSmooth = p.FovSmoothTime,
                OffsetSmooth = p.OffsetSmoothTime
            };

            public static Frame Lerp(in Frame a, in Frame b, float t) => new Frame
            {
                Distance = Mathf.Lerp(a.Distance, b.Distance, t),
                Fov = Mathf.Lerp(a.Fov, b.Fov, t),
                Shoulder = Vector3.Lerp(a.Shoulder, b.Shoulder, t),
                Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t),
                DistanceSmooth = Mathf.Lerp(a.DistanceSmooth, b.DistanceSmooth, t),
                FovSmooth = Mathf.Lerp(a.FovSmooth, b.FovSmooth, t),
                OffsetSmooth = Mathf.Lerp(a.OffsetSmooth, b.OffsetSmooth, t)
            };
        }

        private void Awake()
        {
            _camera = GetComponent<CinemachineCamera>();
            _follow = GetComponent<CinemachineThirdPersonFollow>();
            if (_noise == null) _noise = GetComponent<CinemachineBasicMultiChannelPerlin>();

            if (_player == null || _idle == null || _walk == null || _run == null)
            {
                Debug.LogError("[CameraDirector] PlayerController veya yer profilleri atanmadı! 'Velum > Setup Explore Camera' menüsünü çalıştır.", this);
                enabled = false;
                return;
            }

            _target = Frame.From(_idle);
            SnapToTarget();
        }

        private void OnEnable()
        {
            VelumEvents.PlayerWarped += OnPlayerWarped;
            VelumEvents.CinematicHintStarted += OnCinematicHint;
            VelumEvents.CameraJolt += OnJolt;
            VelumEvents.SmokeMasterHit += OnSmokeMasterHit;
        }

        private void OnDisable()
        {
            VelumEvents.PlayerWarped -= OnPlayerWarped;
            VelumEvents.CinematicHintStarted -= OnCinematicHint;
            VelumEvents.CameraJolt -= OnJolt;
            VelumEvents.SmokeMasterHit -= OnSmokeMasterHit;
        }

        private void OnJolt(float strength) => _pulse = Mathf.Max(_pulse, Mathf.Clamp01(strength * Velum.Core.CameraShakeScale.Value));

        private void OnSmokeMasterHit(Vector3 position, int remaining) => _pulse = Mathf.Max(_pulse, _masterHitPulse);

        private void OnPlayerWarped(Vector3 delta, Quaternion rotation)
        {
            _hintUntil = 0f;
            _actionLevel = 0f;
            _pulse = 0f;
            _target = Frame.From(_idle);
            SnapToTarget();
        }

        private void OnCinematicHint(Vector3 focus, float duration, float fov)
        {
            _hintUntil = Time.time + duration;
            _hintFov = fov;
        }

        private void Update()
        {
            UpdateActionLevel();
            ResolveTarget();

            float dt = Time.deltaTime;
            _follow.CameraDistance = Mathf.SmoothDamp(_follow.CameraDistance, _target.Distance, ref _distanceVelocity, _target.DistanceSmooth, Mathf.Infinity, dt);
            if (LensLocked) _camera.Lens.FieldOfView = _lens.VerticalFov;
            else _camera.Lens.FieldOfView = Mathf.SmoothDamp(_camera.Lens.FieldOfView, _target.Fov, ref _fovVelocity, _target.FovSmooth, Mathf.Infinity, dt);
            _follow.ShoulderOffset = Vector3.SmoothDamp(_follow.ShoulderOffset, _target.Shoulder, ref _offsetVelocity, _target.OffsetSmooth, Mathf.Infinity, dt);

            if (_cameraTarget != null) _cameraTarget.DefaultPitch = _target.Pitch;

            UpdateNoise(dt);
        }

        private void ResolveTarget()
        {
            PlayerState state = _player.CurrentState;
            _stateNoise = null;

            if (state == _player.CinematicLockStateInstance) return;

            bool interior = _interior != null && InteriorState.IsInside;

            CameraProfile stateProfile = null;
            if (state == _player.AirborneStateInstance) stateProfile = interior ? _interior : _jump;
            else if (state == _player.GlideStateInstance) stateProfile = _glide;
            else if (state == _player.LedgeHangStateInstance) stateProfile = _ledge;
            else if (state == _player.ClimbUpStateInstance) stateProfile = _climbUp;
            else if (state == _player.PushStateInstance) stateProfile = _push;
            else if (state == _player.NarrowPassageStateInstance) stateProfile = _narrowPassage;
            else if (state == _player.InteractStateInstance) stateProfile = _interact;
            else if (state == _player.ThrowStateInstance)
                stateProfile = _player.ThrowStateInstance.IsAiming && _aim != null ? _aim : _interact;
            else if (state == _player.OrbCastStateInstance && _player.OrbCastStateInstance.IsAiming)
            {
                CameraProfile orbAim = _orbAim != null ? _orbAim : _aim;
                stateProfile = orbAim != null ? orbAim : _interact;
            }

            if (stateProfile != null)
            {
                _target = Frame.From(stateProfile);
                _stateNoise = stateProfile;
                _stateNoiseScale = StateNoiseScale(state);
            }
            else
            {
                _target = interior ? Frame.From(_interior) : GroundFrame();
            }

            if (!IsAiming(state)) ApplyAction();
            ApplyHint();
        }

        private bool LensLocked => _lens != null && _lens.Locked;

        private bool IsAiming(PlayerState state)
        {
            if (state == _player.ThrowStateInstance) return _player.ThrowStateInstance.IsAiming;
            if (state == _player.OrbCastStateInstance) return _player.OrbCastStateInstance.IsAiming;
            return false;
        }

        private void ApplyAction()
        {
            if (_action == null || _actionLevel <= 0f) return;

            Frame action = Frame.From(_action);
            if (action.Distance > _target.Distance) action.Distance = _target.Distance;
            _target = Frame.Lerp(_target, action, _actionLevel);
        }

        private void UpdateActionLevel()
        {
            float dt = Time.unscaledDeltaTime;
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt / Mathf.Max(_pulseDecayTime, 0.01f));

            if (_action == null)
            {
                _actionLevel = 0f;
                return;
            }

            float target = _pulse;
            if (ChaseState.Active)
            {
                float distance = Vector3.Distance(_player.transform.position, ChaseState.ChaserPosition);
                float near = Mathf.InverseLerp(_chaseFarDistance, _chaseNearDistance, distance);
                target = Mathf.Max(target, Mathf.Lerp(_chaseBaseLevel, 1f, near));
            }
            if (SmokeMaster.AnyAlerted) target = Mathf.Max(target, _masterAlertLevel);

            float time = target > _actionLevel ? _actionRiseTime : _actionFallTime;
            _actionLevel = Mathf.MoveTowards(_actionLevel, target, dt / Mathf.Max(time, 0.01f));
        }

        private float StateNoiseScale(PlayerState state)
        {
            if (state == _player.PushStateInstance) return PushEffort();
            if (state == _player.NarrowPassageStateInstance)
            {
                float full = _player.Tuning.narrowPassageSpeed;
                float t = full > 0.0001f ? Mathf.Clamp01(_player.CurrentHorizontalSpeed / full) : 1f;
                return Mathf.Lerp(_narrowIdleNoiseScale, 1f, t);
            }
            return 1f;
        }

        private void ApplyHint()
        {
            if (LensLocked || Time.time >= _hintUntil) return;
            _target.Fov = _hintFov;
            _target.FovSmooth = _hintFovSmoothTime;
        }

        private Frame GroundFrame()
        {
            PlayerTuning tuning = _player.Tuning;
            float speed = _player.CurrentHorizontalSpeed;

            Frame frame = speed <= tuning.walkSpeed
                ? Frame.Lerp(Frame.From(_idle), Frame.From(_walk), Mathf.InverseLerp(0f, tuning.walkSpeed, speed))
                : Frame.Lerp(Frame.From(_walk), Frame.From(_run), Mathf.InverseLerp(tuning.walkSpeed, tuning.runSpeed, speed));

            if (_wind != null && WindState.Strength > 0f)
            {
                frame = Frame.Lerp(frame, Frame.From(_wind), WindState.Strength);
            }

            return frame;
        }

        private float PushEffort()
        {
            float t = _pushFullNoiseSpeed > 0.0001f ? Mathf.Clamp01(_player.CurrentHorizontalSpeed / _pushFullNoiseSpeed) : 1f;
            return Mathf.Lerp(_pushHoldNoiseScale, 1f, t);
        }

        private void UpdateNoise(float dt)
        {
            if (_noise == null) return;

            float targetAmplitude = 0f;
            float targetFrequency = _noise.FrequencyGain;

            if (_wind != null && WindState.Strength > 0f)
            {
                targetAmplitude = _wind.NoiseAmplitude * WindState.Strength;
                targetFrequency = _wind.NoiseFrequency;
            }

            if (_stateNoise != null)
            {
                float stateAmplitude = _stateNoise.NoiseAmplitude * _stateNoiseScale;
                if (stateAmplitude > targetAmplitude)
                {
                    targetAmplitude = stateAmplitude;
                    targetFrequency = _stateNoise.NoiseFrequency;
                }
            }

            if (_action != null && _actionLevel > 0f && !IsAiming(_player.CurrentState))
            {
                float actionAmplitude = _action.NoiseAmplitude * _actionLevel;
                if (actionAmplitude > targetAmplitude)
                {
                    targetAmplitude = actionAmplitude;
                    targetFrequency = _action.NoiseFrequency;
                }
            }

            _noiseAmplitude = Mathf.SmoothDamp(_noiseAmplitude, targetAmplitude, ref _noiseAmplitudeVelocity, _noiseSmoothTime, Mathf.Infinity, dt);
            if (_noiseAmplitude < 0.0005f && targetAmplitude <= 0f) _noiseAmplitude = 0f;

            _noise.FrequencyGain = Mathf.SmoothDamp(_noise.FrequencyGain, targetFrequency, ref _noiseFrequencyVelocity, _noiseSmoothTime, Mathf.Infinity, dt);
            _noise.AmplitudeGain = _noiseAmplitude;
        }

        public void ResnapAfterCutscene()
        {
            _hintUntil = 0f;
            _actionLevel = 0f;
            _pulse = 0f;
            ResolveTarget();
            SnapToTarget();
        }

        private void SnapToTarget()
        {
            _follow.CameraDistance = _target.Distance;
            _camera.Lens.FieldOfView = LensLocked ? _lens.VerticalFov : _target.Fov;
            _follow.ShoulderOffset = _target.Shoulder;
            _distanceVelocity = 0f;
            _fovVelocity = 0f;
            _offsetVelocity = Vector3.zero;
            if (_cameraTarget != null) _cameraTarget.DefaultPitch = _target.Pitch;
        }
    }
}
