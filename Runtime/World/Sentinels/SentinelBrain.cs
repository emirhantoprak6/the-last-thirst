using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using Velum.Core;
using Velum.World;
using Velum.World.Chase;

namespace Velum.World.Sentinels
{
    public enum SentinelState
    {
        Patrol,
        Scan,
        Focus,
        Investigate,
        Alert,
        Chase,
        Lunge,
        KillDash,
        Search,
        Return,
        Shaken,
        Banished
    }

    public enum LungePhase
    {
        None,
        Telegraph,
        Strike
    }

    public sealed class SentinelBrain : MonoBehaviour, IOrbTarget
    {
        private static readonly ProfilerMarker BrainMarker = new ProfilerMarker("Gozcu.Beyin");

        [Tooltip("Gözcü ayarı (Settings/Sentinels/Gozcu_Kirmizi.asset ya da Gozcu_Siyah.asset).")]
        [SerializeField] private SentinelSettings _settings;
        [Tooltip("Devriye rotası. Boşsa olduğu yerde durup tarar.")]
        [SerializeField] private SentinelRoute _route;
        [Tooltip("Grup. Boşsa üst objelerden aranır; yoksa tek kişilik grup kurulur.")]
        [SerializeField] private SentinelSquad _squad;
        [Tooltip("Görünüm kökü (13C). Kapatılınca (Düşmanları Kapat, dağılma) bu obje gizlenir. Boş olabilir.")]
        [SerializeField] private GameObject _visualRoot;
        [Tooltip("Görünüm ayarı (Settings/Sentinels/SentinelLook_*.asset). 12 fps adım, renk, ölçek. Boşsa 12 fps varsayılan kullanılır.")]
        [SerializeField] private SentinelLook _look;
        [Tooltip("Ses ayarları (Settings/Tuning/VelumAudioSettings.asset). Boşsa gözcü sessiz kalır.")]
        [SerializeField] private Velum.Audio.VelumAudioSettings _audioSettings;

        [Tooltip("Kovalamanın ilk saniyelerinde atılım arası durak yok (sn). Fark edilince oyuncuya kesintisiz atılır; 0 = kapalı.")]
        [SerializeField, Min(0f)] private float _fastChaseWindow = 2.5f;
        [Tooltip("Hızlı kovalama penceresindeki hız çarpanı. Fark edilince oyuncuya kısa sürede ulaşmak için.")]
        [SerializeField, Min(1f)] private float _fastChaseSpeedScale = 2f;
        [Tooltip("Oyuncuyu görürken sabit kovalama hızı (m/s). Depardan (5.96) biraz hızlı.")]
        [SerializeField, Min(1f)] private float _seenChaseSpeed = 6.5f;
        [Tooltip("Küreyle vurulunca dumanın çekilip yok olma süresi (sn).")]
        [SerializeField, Min(0.3f)] private float _withdrawTime = 1.6f;

        private const float MinLungeVerticalSlack = 3.2f;
        private const float StationaryScanSeconds = 1e9f;

        private SentinelPerception _perception;
        private SentinelMotor _motor;
        private SentinelSmokeView _smokeView;
        private SentinelState _state;
        private float _stateTime;
        private KillDash _killDash;
        private bool _present = true;
        private bool _started;
        private bool _killed;
        private bool _dead;
        private bool _holdsToken;

        private Vector3 _startPos;
        private float _startYaw;
        private int _routeTarget;
        private int _routeDirection = 1;

        private float _perceptionElapsed;
        private float _gazeYaw;
        private float _gazeTarget;
        private float _focusCooldown;
        private float _lungeCooldown;
        private float _giveUpTimer;
        private float _repathTimer;
        private float _chaseClock;
        private float _scanDuration;
        private float _scanCenterYaw;
        private float _scanArc;
        private float _scanFlip = 1f;
        private Vector3 _focusTarget;
        private Vector3 _investigatePoint;
        private bool _cordon;
        private bool _investigateArrived;
        private float _investigateScan;
        private float _searchLeg;
        private bool _searchArrived;
        private float _shakenLookTimer;
        private float _shakenLookYaw;
        private float _banishedTime;
        private LungePhase _lungePhase;
        private Vector3 _strikeDir;
        private float _strikeSpeed;
        private bool _flankLeft;

        public static event Action<SentinelBrain, SentinelState, SentinelState> StateChanged;

        public static event Action<SentinelBrain, Vector3> OrbHit;

        public static event Action<SentinelBrain> Caught;

        public SentinelSettings Settings => _settings;
        public SentinelType Type => _settings.type;
        public SentinelState State => _state;
        public float StateTime => _stateTime;
        public SentinelPerception Perception => _perception;
        public SentinelMotor Motor => _motor;
        public SentinelRoute Route => _route;
        public SentinelSquad Squad => _squad;

        public float Awareness => _perception != null ? _perception.Awareness : 0f;
        public Vector3 Eye => transform.position;
        public Vector3 Ground => _motor != null ? _motor.Ground : transform.position;
        public float BodyYaw => _motor != null ? _motor.Yaw : transform.eulerAngles.y;
        public float GazeYaw => _gazeYaw;
        public Vector3 GazeDirection => new Vector3(Mathf.Sin(_gazeYaw * Mathf.Deg2Rad), 0f, Mathf.Cos(_gazeYaw * Mathf.Deg2Rad));
        public bool IsDarting => _motor != null && _motor.Darting;
        public LungePhase LungeStage => _lungePhase;

        public float LungeProgress
        {
            get
            {
                if (_lungePhase == LungePhase.Telegraph) return Mathf.Clamp01(_stateTime / Mathf.Max(0.01f, _settings.lungeTelegraph));
                if (_lungePhase == LungePhase.Strike) return Mathf.Clamp01(_stateTime / Mathf.Max(0.01f, _settings.lungeStrike));
                return 0f;
            }
        }
        public float BanishedTime => _banishedTime;
        public bool Present => _present;

        public float Revealed { get; set; }
        public SentinelLook Look => _look;
        public bool HoldsAttackToken => _holdsToken;
        public bool IsDead => _dead;
        public Vector3 StartPosition => _startPos;
        public bool NavMeshAvailable => _motor != null && _motor.NavMeshAvailable;
        public LayerMask SightMask => _perception != null ? _perception.Settings.sightMask : (LayerMask)(~(1 << 2));
        public bool IsChasing => _present && (_state == SentinelState.Chase || _state == SentinelState.Lunge || _state == SentinelState.KillDash);
        public bool Killed => _killed;

        public bool CanReceiveNews
            => _present && !_killed && (_state == SentinelState.Patrol || _state == SentinelState.Scan || _state == SentinelState.Return
                || _state == SentinelState.Investigate || _state == SentinelState.Search);

        public bool OrbTargetable => _present && _state != SentinelState.Banished && !(_state == SentinelState.Lunge && _lungePhase == LungePhase.Strike);
        public Vector3 OrbPosition => transform.position;
        public float OrbHitRadius => _settings != null ? _settings.orbHitRadius : 1.6f;

        public void Configure(SentinelSettings settings, SentinelRoute route, SentinelSquad squad = null, GameObject visualRoot = null,
            Velum.Audio.VelumAudioSettings audioSettings = null)
        {
            _settings = settings;
            _route = route;
            if (squad != null) _squad = squad;
            if (visualRoot != null) _visualRoot = visualRoot;
            if (audioSettings != null) _audioSettings = audioSettings;
            if (_perception != null) BuildRuntime();
        }

        private void Awake() => BuildRuntime();

        private void BuildRuntime()
        {
            if (_settings == null)
            {
                Debug.LogWarning("[SentinelBrain] SentinelSettings atanmamış; varsayılan kırmızı ayar kuruldu.", this);
                _settings = ScriptableObject.CreateInstance<SentinelSettings>();
            }
            PerceptionSettings sight = _settings.perception;
            if (sight == null)
            {
                Debug.LogWarning($"[SentinelBrain] {_settings.name} içinde algı profili boş; varsayılan kuruldu.", this);
                sight = PerceptionSettings.CreateRuntimeDefault(_settings.type == SentinelType.Red);
            }
            _perception = new SentinelPerception(sight);
            _motor = new SentinelMotor(transform, _settings);
            if (_squad == null) _squad = GetComponentInParent<SentinelSquad>(true);
            if (_squad == null) _squad = gameObject.AddComponent<SentinelSquad>();
            _squad.Register(this);
            var audio = GetComponent<SentinelAudio>();
            if (audio == null) audio = gameObject.AddComponent<SentinelAudio>();
            audio.Configure(_audioSettings);
            _smokeView = GetComponentInChildren<SentinelSmokeView>(true);
        }

        private void OnEnable()
        {
            if (_perception == null) BuildRuntime();
            SentinelDirector.Register(this);
            OrbTargets.Register(this);
            VelumEvents.NoiseMade += OnNoise;
            VelumEvents.PlayerRespawned += OnPlayerRespawned;
            _squad.Register(this);
            _perceptionElapsed = (SentinelDirector.IndexOf(this) % 10) * 0.01f;
            if (_started) ResetToStart(false);
        }

        private void OnDisable()
        {
            VelumEvents.NoiseMade -= OnNoise;
            VelumEvents.PlayerRespawned -= OnPlayerRespawned;
            OrbTargets.Unregister(this);
            SentinelDirector.ReleaseAttackToken(this);
            SentinelDirector.Unregister(this);
            _holdsToken = false;
            if (_squad != null) _squad.Unregister(this);
        }

        private void Start()
        {
            _startPos = transform.position;
            _startYaw = transform.eulerAngles.y;
            _started = true;
            ResetToStart(false);
        }

        private int _fanusluFark;
        private bool _merhametYok;

        private void OnPlayerRespawned()
        {
            _fanusluFark = 0;
            _merhametYok = false;
            SentinelDirector.NotifyRespawn();
            if (!_started) return;
            ResetToStart(true);
        }

        private void ResetToStart(bool grace)
        {
            SentinelDirector.ReleaseAttackToken(this);
            _holdsToken = false;

            if (_dead)
            {
                _motor.Stop();
                SetState(SentinelState.Banished);
                _banishedTime = _withdrawTime + 0.2f;
                if (_visualRoot != null && _visualRoot.activeSelf) _visualRoot.SetActive(false);
                return;
            }
            _killed = false;
            _lungePhase = LungePhase.None;
            _banishedTime = 0f;
            _focusCooldown = 0f;
            _lungeCooldown = 0f;
            _giveUpTimer = 0f;
            _perception.Reset();
            if (grace) _perception.SetGrace(_settings.respawnGrace);
            _motor.Warp(_startPos, _startYaw);
            _gazeYaw = _startYaw;
            _gazeTarget = _startYaw;
            _routeDirection = 1;
            _routeTarget = HasRoute ? _route.NearestIndex(_startPos) : 0;
            if (_visualRoot != null && !_visualRoot.activeSelf) _visualRoot.SetActive(_present);
            _squad.Clear();
            if (HasRoute && _route.Count > 1) SetState(SentinelState.Patrol, true);
            else EnterScan();
            if (HasRoute && _route.Count > 1) StartPatrolPath();
        }

        private bool HasRoute => _route != null && _route.Count > 0;

        private void SetPresent(bool present)
        {
            _present = present;
            if (_visualRoot != null) _visualRoot.SetActive(present);
            if (present) return;
            SentinelDirector.ReleaseAttackToken(this);
            _holdsToken = false;
        }

        private void SetState(SentinelState next, bool force = false)
        {
            if (_motor != null) _motor.SetChaseTurning(next == SentinelState.Chase || next == SentinelState.KillDash);
            if (!force && _state == next) { _stateTime = 0f; return; }
            SentinelState old = _state;
            if (old == SentinelState.KillDash && next != SentinelState.KillDash && _motor != null)
                _motor.EndDirectMove(_motor.Ground, _motor.Yaw);
            _state = next;
            _stateTime = 0f;
            StateChanged?.Invoke(this, old, next);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD

        public static long DebugAllocatedBytes;
#endif

        private void LateUpdate()
        {
            if (_visualRoot == null || !_visualRoot.activeInHierarchy) return;

            float interval = (_look != null && _look.StepFps > 0.01f) ? _look.StepInterval : (1f / 12f);

            Vector3 playerPos = PlayerSense.ChestPos;
            bool far = (transform.position - playerPos).sqrMagnitude > 60f * 60f;
            if (far)
            {
                var psFar = _visualRoot.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < psFar.Length; i++) psFar[i].Pause(true);
                return;
            }

            if (!_visualSteppedInit)
            {
                _visualSteppedPos = transform.position;
                _visualSteppedRot = transform.rotation;
                _visualSteppedInit = true;
            }

            _visualStepTimer += Time.deltaTime;
            if (_visualStepTimer < interval)
            {
                _visualRoot.transform.SetPositionAndRotation(_visualSteppedPos, _visualSteppedRot);
                return;
            }
            _visualStepTimer -= interval;
            _visualSteppedPos = transform.position;
            _visualSteppedRot = transform.rotation;

            float scale = 1f;
            switch (_state)
            {
                case SentinelState.Shaken: scale = 0.85f; break;
                case SentinelState.Alert: scale = 1.2f; break;
            }
            if (_look != null) scale *= _look.Scale;

            _visualRoot.transform.SetPositionAndRotation(_visualSteppedPos, _visualSteppedRot);
            if (_smokeView != null)
            {
                _visualRoot.transform.localPosition = new Vector3(0f, _smokeView.ViewOffsetY, 0f);
                scale *= _smokeView.ViewScale;
            }
            _visualRoot.transform.localScale = Vector3.one * scale;

            var ps = _visualRoot.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < ps.Length; i++)
            {
                ps[i].Pause();
                ps[i].Simulate(interval, true, false, false);
            }
        }

        private bool _visualSteppedInit;
        private float _visualStepTimer;
        private Vector3 _visualSteppedPos;
        private Quaternion _visualSteppedRot;

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long allocBefore = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            UpdateBrain();
            DebugAllocatedBytes += UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - allocBefore;
#else
            UpdateBrain();
#endif
        }

        private void UpdateBrain()
        {
            using (BrainMarker.Auto())
            {
                if (!SentinelDirector.Active)
                {
                    if (_present) SetPresent(false);
                    return;
                }
                if (!_present)
                {
                    SetPresent(true);
                    ResetToStart(false);
                }

                float dt = Time.deltaTime;
                if (dt <= 0f || GamePause.IsPaused) return;
                if (_state == SentinelState.Banished) { TickBanished(dt); return; }

                _focusCooldown = Mathf.Max(0f, _focusCooldown - dt);
                _lungeCooldown = Mathf.Max(0f, _lungeCooldown - dt);
                _giveUpTimer = Mathf.Max(0f, _giveUpTimer - dt);
                _stateTime += dt;

                if (_killed)
                {
                    _motor.Stop();
                    _motor.ApplyTransform(dt);
                    ThreatState.Report(1f);
                    return;
                }

                TickPerception(dt);
                TickProximityKill();
                if (_killed) return;
                HandleNoiseFlag();
                TickState(dt);
                ApplySeparation(dt);
                TickGaze(dt);
                _motor.ApplyTransform(dt);
                ReportThreat();
            }
        }

        private void TickPerception(float dt)
        {
            _perceptionElapsed += dt;
            float distance = (PlayerSense.ChestPos - Eye).magnitude;
            if (!_perception.Due(distance, _perceptionElapsed)) return;
            float step = _perceptionElapsed;
            _perceptionElapsed = 0f;
            _perception.FillMultiplier = SentinelDifficulty.Awareness * (_state == SentinelState.Shaken ? _settings.shakenAwarenessFactor : 1f);

            _perception.Blind = false;
            _perception.Tick(Eye, GazeDirection, step);
            if (_perception.SeesPlayer && (_state == SentinelState.Chase || _state == SentinelState.Alert
                || _state == SentinelState.Lunge || _state == SentinelState.KillDash))
                _squad.ShareSighting(_perception.LastKnownPos, _perception.LastKnownVel);
        }

        private bool IsCalm => _state == SentinelState.Patrol || _state == SentinelState.Scan || _state == SentinelState.Return;

        private bool InTerritory(Vector3 point)
        {
            float r = _settings.territoryRadius;
            if (r <= 0f) return true;
            float r2 = r * r;
            if (HasRoute)
            {
                for (int i = 0; i < _route.Count; i++)
                    if (FlatSqr(_route.WorldPoint(i), point) <= r2) return true;
                return false;
            }
            return FlatSqr(_startPos, point) <= r2;
        }

        private static float FlatSqr(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private void OnNoise(Vector3 position, float radius)
        {
            if (!_present || _killed || _perception == null || _state == SentinelState.Banished) return;
            if (IsCalm && !InTerritory(position)) return;
            _perception.OnNoise(Eye, position, radius);
        }

        private void HandleNoiseFlag()
        {
            if (!_perception.HasNoise) return;
            _perception.ConsumeNoise();
            switch (_state)
            {
                case SentinelState.Patrol:
                case SentinelState.Scan:
                case SentinelState.Return:
                case SentinelState.Search:
                    EnterInvestigate(_perception.NoisePoint, false);
                    break;
                case SentinelState.Investigate:
                    if (_cordon) break;
                    _investigatePoint = _perception.NoisePoint;
                    _investigateArrived = false;
                    _investigateScan = 0f;
                    _motor.SetDestination(_investigatePoint);
                    break;
            }
        }

        private bool CheckAwareness()
        {
            if (_giveUpTimer > 0f && _perception.LastDistance > _perception.Settings.nearSenseRadius) return false;
            if (_perception.SeesPlayer && _perception.Detected)
            {
                if (_squad.CanChase(this))
                {
                    EnterAlert();
                    return true;
                }

                if (_state == SentinelState.Search || (_state == SentinelState.Investigate && _cordon)) return false;
                EnterInvestigate(_perception.LastKnownPos, true);
                return true;
            }
            if (_perception.SeesPlayer && _perception.Suspicious && !_perception.Detected && _focusCooldown <= 0f)
            {
                EnterFocus();
                return true;
            }
            return false;
        }

        private void TickState(float dt)
        {
            switch (_state)
            {
                case SentinelState.Patrol: TickPatrol(dt); break;
                case SentinelState.Scan: TickScan(dt); break;
                case SentinelState.Focus: TickFocus(dt); break;
                case SentinelState.Investigate: TickInvestigate(dt); break;
                case SentinelState.Alert: TickAlert(dt); break;
                case SentinelState.Chase: TickChase(dt); break;
                case SentinelState.Lunge: TickLunge(dt); break;
                case SentinelState.KillDash: TickKillDash(dt); break;
                case SentinelState.Search: TickSearch(dt); break;
                case SentinelState.Return: TickReturn(dt); break;
                case SentinelState.Shaken: TickShaken(dt); break;
            }
        }

        private float SpeedScale => SentinelDifficulty.Speed * (_state == SentinelState.Shaken ? _settings.shakenSpeedFactor : 1f);

        private void StartPatrolPath()
        {
            if (!HasRoute) return;
            _motor.SetDestination(_route.WorldPoint(_routeTarget));
        }

        private void TickPatrol(float dt)
        {
            if (CheckAwareness()) return;
            if (_motor.NeedsRepath) StartPatrolPath();
            _motor.Tick(dt, _settings.patrol, SpeedScale);
            _gazeTarget = _motor.Yaw;
            if (_motor.Arrived) ArriveAtRoutePoint();
        }

        private void TickReturn(float dt)
        {
            if (CheckAwareness()) return;
            if (_motor.NeedsRepath) _motor.SetDestination(HasRoute ? _route.WorldPoint(_routeTarget) : _startPos);
            _motor.Tick(dt, _settings.investigate, SpeedScale);
            _gazeTarget = _motor.Yaw;
            if (_motor.Arrived) ArriveAtRoutePoint();
        }

        private void ArriveAtRoutePoint()
        {
            if (HasRoute && _route.Point(_routeTarget).skipScan)
            {
                _routeTarget = _route.Next(_routeTarget, ref _routeDirection);
                SetState(SentinelState.Patrol);
                StartPatrolPath();
                return;
            }
            EnterScan();
        }

        private void EnterScan()
        {
            _motor.Stop();
            SetState(SentinelState.Scan);
            _scanFlip = -_scanFlip;
            if (HasRoute)
            {
                SentinelRoute.RoutePoint p = _route.Point(_routeTarget);
                float dwell = p.dwellSeconds * _settings.dwellScale + UnityEngine.Random.Range(-_settings.dwellJitter, _settings.dwellJitter);
                _scanDuration = Mathf.Max(0.5f, dwell);
                _scanCenterYaw = _route.WorldLookYaw(_routeTarget);
                _scanArc = p.scanArcDegrees;
            }
            else
            {
                _scanDuration = StationaryScanSeconds;
                _scanCenterYaw = _startYaw;
                _scanArc = 90f;
            }
        }

        private void TickScan(float dt)
        {
            if (CheckAwareness()) return;
            _motor.TurnTowards(_scanCenterYaw, dt);
            _gazeTarget = _scanCenterYaw + SweepOffset(_stateTime, _scanArc);
            if (_stateTime < _scanDuration) return;
            if (!HasRoute || _route.Count < 2) { _stateTime = 0f; return; }
            _routeTarget = _route.Next(_routeTarget, ref _routeDirection);
            SetState(SentinelState.Patrol);
            StartPatrolPath();
        }

        private float SweepOffset(float time, float arc)
        {
            float period = Mathf.Max(0.4f, _settings.scanPeriod);
            float hold = Mathf.Clamp(_settings.scanEndHold, 0f, period * 0.5f - 0.05f);
            float travel = period * 0.5f - hold;
            float u = time % period;
            float s;
            if (u < hold) s = -1f;
            else if (u < hold + travel) s = Mathf.Lerp(-1f, 1f, SmoothStep((u - hold) / travel));
            else if (u < 2f * hold + travel) s = 1f;
            else s = Mathf.Lerp(1f, -1f, SmoothStep((u - 2f * hold - travel) / travel));
            return s * arc * 0.5f * _scanFlip;
        }

        private static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void EnterFocus()
        {
            SetState(SentinelState.Focus);
            _perception.BeginFocus();
            _focusTarget = _perception.SeesPlayer ? _perception.LastKnownPos : (_perception.HasLastKnown ? _perception.LastKnownPos : _perception.NoisePoint);
            _repathTimer = 0f;
        }

        private void TickFocus(float dt)
        {
            if (_perception.SeesPlayer) _focusTarget = _perception.LastKnownPos;
            if (_perception.SeesPlayer && _perception.Detected)
            {
                _perception.EndFocus(false);
                if (_squad.CanChase(this)) { EnterAlert(); return; }
                EnterInvestigate(_perception.LastKnownPos, true);
                return;
            }

            Vector3 to = _focusTarget - Ground;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                _gazeTarget = yaw;
            }

            if (_perception.SeesPlayer)
            {
                _repathTimer -= dt;
                if (_repathTimer <= 0f || _motor.NeedsRepath)
                {
                    _motor.SetDestination(_focusTarget);
                    _repathTimer = 0.5f;
                }
                _motor.Tick(dt, _settings.investigate, SpeedScale);
            }
            else
            {
                if (!_motor.Arrived) _motor.Stop();
                _motor.TurnTowards(_gazeTarget, dt);
            }

            if (_stateTime < _settings.focusDuration) return;

            bool quiet = _perception.LastFillRate <= 0.001f;
            _perception.EndFocus(quiet);
            _focusCooldown = _settings.focusCooldown;
            if (quiet || !_perception.HasLastKnown)
            {
                SetState(SentinelState.Patrol);
                if (HasRoute && _route.Count > 1) StartPatrolPath();
                else EnterScan();
            }
            else
            {
                EnterInvestigate(_perception.LastKnownPos, false);
            }
        }

        private void EnterInvestigate(Vector3 point, bool cordon)
        {
            SetState(SentinelState.Investigate);
            _investigatePoint = point;
            _cordon = cordon;
            _investigateArrived = false;
            _investigateScan = 0f;
            _motor.SetDestination(point);
        }

        private void TickInvestigate(float dt)
        {
            if (CheckAwareness()) return;
            if (!_investigateArrived)
            {
                if (_motor.NeedsRepath) _motor.SetDestination(_investigatePoint);
                _motor.Tick(dt, _settings.investigate, SpeedScale);
                _gazeTarget = _motor.Yaw;
                if (!_motor.Arrived) return;
                _investigateArrived = true;
                _scanCenterYaw = _motor.Yaw;
                _investigateScan = 0f;
                _scanFlip = -_scanFlip;
                return;
            }

            _investigateScan += dt;
            _motor.TurnTowards(_scanCenterYaw, dt);
            _gazeTarget = _scanCenterYaw + SweepOffset(_investigateScan, 120f);
            if (_investigateScan < _settings.investigateScanTime) return;
            if (_cordon) EnterSearch();
            else EnterReturn();
        }

        private void EnterAlert()
        {
            _motor.Stop();
            SetState(SentinelState.Alert);
            Vector3 position = _perception.HasLastKnown ? _perception.LastKnownPos : PlayerSense.FeetPos;
            _squad.ReportAlert(this, position, _perception.HasLastKnown ? _perception.LastKnownVel : Vector3.zero, _settings.squadNewsDelay);
            VelumEvents.RaiseCameraJolt(_settings.alertJolt);
            VelumEvents.RaiseSentinelDetected();
            if (PlayerSense.HearthOn && ++_fanusluFark >= _settings.fanusluFarkOlumSayisi) _merhametYok = true;
            Debug.Log($"[SentinelBrain] {name} fark etti → kilitlenme atılışı.");
            EnterKillDash();
        }

        private void EnterKillDash()
        {
            _motor.BeginDirectMove();
            _killDash.Start(transform.position, _settings.killDashTime, _settings.killDashMinSpeed, _settings.killDashTelegraph);
            SetState(SentinelState.KillDash);
            Vector3 to = PlayerSense.ChestPos - transform.position;
            if (to.sqrMagnitude > 0.01f) _gazeTarget = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        private void TickKillDash(float dt)
        {
            Vector3 current = transform.position;
            _killDash.Tick(current, PlayerSense.ChestPos, dt);
            Vector3 next = _killDash.Position;
            Vector3 delta = next - current;
            float yaw = _motor.Yaw;
            if (delta.sqrMagnitude > 0.0001f) yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            _motor.SetDirectPose(next, yaw);
            _gazeTarget = yaw;

            if (CatchDuringKillDash(next)) return;
            if (!_killDash.Reached) return;

            EnterChase();
        }

        private bool CatchDuringKillDash(Vector3 body)
        {
            if (EnemyToggle.Invulnerable || Checkpoint.IsPlayerInvulnerable || (PlayerSense.Spared && !_merhametYok)) return false;
            Vector3 chest = PlayerSense.ChestPos;
            if ((body - chest).sqrMagnitude > _settings.catchRadius * _settings.catchRadius) return false;
            KillPlayer();
            return true;
        }

        private void TickAlert(float dt)
        {
            Vector3 known = _perception.HasLastKnown ? _perception.LastKnownPos : PlayerSense.FeetPos;
            Vector3 to = known - Ground;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                _gazeTarget = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                _motor.TurnTowards(_gazeTarget, dt, 1.5f);
            }
            if (_stateTime < _settings.alertDuration) return;
            if (_squad.CanChase(this)) EnterChase();
            else EnterInvestigate(_squad.HasInfo ? _squad.LastKnownPos : known, true);
        }

        private void EnterChase()
        {
            SetState(SentinelState.Chase);
            _chaseClock = 0f;
            _repathTimer = 0f;
            _lungePhase = LungePhase.None;
            _flankLeft = (SentinelDirector.IndexOf(this) & 1) == 0;
        }

        private void TickChase(float dt)
        {
            _chaseClock += dt;
            bool sees = _perception.SeesPlayer;
            Vector3 known = _perception.HasLastKnown ? _perception.LastKnownPos : PlayerSense.FeetPos;

            Vector3 goal = sees ? known : PlayerSense.FeetPos;

            Vector3 toKnown = known - Ground;
            toKnown.y = 0f;
            float flat = toKnown.magnitude;

            if (sees && flat <= _settings.lungeRange && _lungeCooldown <= 0f && VerticalReach(known)
                && SentinelDirector.TryAcquireAttackToken(this))
            {
                EnterLunge();
                return;
            }

            bool tokenBusy = !SentinelDirector.TokenFree;
            bool flank = sees && flat <= _settings.flankDistance && tokenBusy;
            if (flank) goal = FlankPoint(known);

            _repathTimer -= dt;
            if (_repathTimer <= 0f || _motor.NeedsRepath)
            {
                _motor.SetDestination(goal);
                _repathTimer = _settings.chaseRepathInterval;
            }
            bool fastWindow = _chaseClock < _fastChaseWindow;
            SentinelSettings.MoveProfile profile = fastWindow
                ? new SentinelSettings.MoveProfile(_settings.chase.dartSpeed, 1f, 0f)
                : (sees ? new SentinelSettings.MoveProfile(_seenChaseSpeed, 1f, 0f) : _settings.chase);
            float speedScale = fastWindow ? SpeedScale * _fastChaseSpeedScale : SpeedScale;
            _motor.Tick(dt, profile, speedScale);
            if (toKnown.sqrMagnitude > 0.04f) _gazeTarget = Mathf.Atan2(toKnown.x, toKnown.z) * Mathf.Rad2Deg;
            else _gazeTarget = _motor.Yaw;

            if (!sees && _settings.chaseDuration > 0f && _chaseClock >= _settings.chaseDuration)
            {
                _giveUpTimer = _settings.giveUpCooldown;
                EnterSearch();
                return;
            }
            if (!sees && _perception.SecondsSinceSeen > _settings.loseSightTime)
                EnterSearch();
        }

        private Vector3 FlankPoint(Vector3 player)
        {
            Vector3 away = Ground - player;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -GazeDirection;
            away.Normalize();
            float angle = (_flankLeft ? -1f : 1f) * _settings.flankAngle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector3 rotated = new Vector3(away.x * cos + away.z * sin, 0f, -away.x * sin + away.z * cos);
            return player + rotated * _settings.flankDistance;
        }

        private bool VerticalReach(Vector3 playerFeet)
            => Mathf.Abs(playerFeet.y - Ground.y) <= MinLungeVerticalSlack;

        private void EnterLunge()
        {
            _motor.Stop();
            SetState(SentinelState.Lunge);
            _lungePhase = LungePhase.Telegraph;
            _holdsToken = true;
        }

        private void TickLunge(float dt)
        {
            Vector3 target = _perception.SeesPlayer || !_perception.HasLastKnown ? PlayerSense.FeetPos : _perception.LastKnownPos;
            Vector3 to = target - Ground;
            to.y = 0f;
            float distance = to.magnitude;

            if (_lungePhase == LungePhase.Telegraph)
            {
                if (to.sqrMagnitude > 0.01f)
                {
                    _gazeTarget = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    _motor.TurnTowards(_gazeTarget, dt, 2f);
                }
                if (_stateTime < _settings.lungeTelegraph) return;

                if (distance > _settings.lungeRange * _settings.lungeMissFactor)
                {
                    EndLunge();
                    return;
                }
                _lungePhase = LungePhase.Strike;
                _stateTime = 0f;
                float reach = distance + 0.6f;
                _strikeDir = distance > 0.01f ? to / distance : _motor.Forward;
                if (_motor.NavMeshAvailable && NavMesh.Raycast(Ground, Ground + _strikeDir * reach, out NavMeshHit edge, NavMesh.AllAreas))
                    reach = Mathf.Max(0.5f, edge.distance - 0.2f);
                _strikeSpeed = reach / Mathf.Max(0.05f, _settings.lungeStrike);
                return;
            }

            _motor.Translate(_strikeDir * (_strikeSpeed * dt));
            if (CatchPlayer()) return;
            if (_stateTime >= _settings.lungeStrike) EndLunge();
        }

        private bool CatchPlayer()
        {
            Vector3 feet = PlayerSense.FeetPos;
            Vector3 d = feet - Ground;
            d.y = 0f;
            if (d.sqrMagnitude > _settings.catchRadius * _settings.catchRadius) return false;
            if (Mathf.Abs(PlayerSense.ChestPos.y - Eye.y) > _settings.catchHeight) return false;
            if (EnemyToggle.Invulnerable || Checkpoint.IsPlayerInvulnerable || (PlayerSense.Spared && !_merhametYok)) return false;

            KillPlayer();
            return true;
        }

        private void TickProximityKill()
        {
            float radius = _settings.proximityKillRadius;
            if (radius <= 0f || (PlayerSense.Spared && !_merhametYok)) return;
            if (PlayerSense.HiddenByZone) return;
            if (EnemyToggle.Invulnerable || Checkpoint.IsPlayerInvulnerable) return;

            Vector3 d = PlayerSense.FeetPos - Ground;
            d.y = 0f;
            if (d.sqrMagnitude > radius * radius) return;
            if (Mathf.Abs(PlayerSense.ChestPos.y - Eye.y) > _settings.catchHeight) return;
            KillPlayer();
        }

        private void KillPlayer()
        {
            _killed = true;
            SentinelDirector.NotifyKill();
            VelumEvents.RaiseCameraJolt(_settings.caughtJolt);
            Caught?.Invoke(this);

            OlumNedeni.Ayarla(OlumKaynagi.Gozcu);
            VelumEvents.RaiseKillVolumeEntered();
        }

        private void EndLunge()
        {
            _lungePhase = LungePhase.None;
            _holdsToken = false;
            SentinelDirector.ReleaseAttackToken(this);
            _lungeCooldown = _settings.lungeCooldown;
            EnterChase();
        }

        private void EnterSearch()
        {
            _perception.SetAwareness(Mathf.Min(_perception.Awareness, 0.5f));
            _holdsToken = false;
            SentinelDirector.ReleaseAttackToken(this);
            _lungePhase = LungePhase.None;
            SetState(SentinelState.Search);
            _searchLeg = 0f;
            _searchArrived = false;
            AssignSearchPoint();
        }

        private void AssignSearchPoint()
        {
            Vector3 point = _perception.HasLastKnown ? _perception.LastKnownPos : Ground;
            if (_squad.HasInfo)
            {
                if (!_squad.RequestSearchPoint(this, _settings.searchRadius, out point)) point = _squad.LastKnownPos;
            }
            _investigatePoint = point;
            _searchArrived = false;
            _searchLeg = 0f;
            _motor.SetDestination(point);
        }

        private void TickSearch(float dt)
        {
            if (CheckAwareness()) return;
            if (_stateTime >= _settings.searchDuration)
            {
                EnterReturn();
                return;
            }
            if (!_searchArrived)
            {
                if (_motor.NeedsRepath) _motor.SetDestination(_investigatePoint);
                _motor.Tick(dt, _settings.investigate, SpeedScale);
                _gazeTarget = _motor.Yaw;
                if (!_motor.Arrived) return;
                _searchArrived = true;
                _scanCenterYaw = _motor.Yaw;
                _scanFlip = -_scanFlip;
                _searchLeg = 0f;
                return;
            }

            _searchLeg += dt;
            _motor.TurnTowards(_scanCenterYaw, dt);
            _gazeTarget = _scanCenterYaw + SweepOffset(_searchLeg, 140f);
            if (_searchLeg >= _settings.searchLegTime && _stateTime + _settings.searchLegTime * 0.5f < _settings.searchDuration)
                AssignSearchPoint();
        }

        private void EnterReturn()
        {
            SetState(SentinelState.Return);
            if (HasRoute && _route.Count > 1)
            {
                _routeTarget = _route.NearestIndex(Ground);
                _motor.SetDestination(_route.WorldPoint(_routeTarget));
            }
            else
            {
                _motor.SetDestination(_startPos);
            }
        }

        public void OnLeaderBanished()
        {
            if (!_present || _killed || _state == SentinelState.Banished || _settings.type == SentinelType.Black) return;
            _motor.Stop();
            SentinelDirector.ReleaseAttackToken(this);
            _holdsToken = false;
            _lungePhase = LungePhase.None;
            _perception.SetAwareness(_perception.Awareness * _settings.shakenAwarenessFactor);
            SetState(SentinelState.Shaken);
            _shakenLookTimer = 0f;
            _shakenLookYaw = BodyYaw;
        }

        private void TickShaken(float dt)
        {
            _shakenLookTimer -= dt;
            if (_shakenLookTimer <= 0f)
            {
                _shakenLookYaw = BodyYaw + UnityEngine.Random.Range(-150f, 150f);
                _shakenLookTimer = UnityEngine.Random.Range(0.6f, 1.1f);
            }
            _motor.TurnTowards(_shakenLookYaw, dt, _settings.shakenSpeedFactor);
            _gazeTarget = _shakenLookYaw;
            if (_perception.SeesPlayer && _perception.Detected && _squad.CanChase(this))
            {
                EnterAlert();
                return;
            }
            if (_stateTime >= _settings.shakenDuration) EnterReturn();
        }

        public void OnOrbHit(Vector3 direction)
        {
            if (!OrbTargetable) return;
            _motor.Stop();
            SentinelDirector.ReleaseAttackToken(this);
            _holdsToken = false;
            _lungePhase = LungePhase.None;
            _perception.EndFocus(false);
            SetState(SentinelState.Banished);
            _banishedTime = 0f;
            _dead = true;
            if (_smokeView != null) _smokeView.PlayWithdraw(_withdrawTime);
            HitStop.Play(_settings.hitStopTime, _settings.hitStopScale);
            DusmanOdulu.Bildir();
            OrbHit?.Invoke(this, direction);
            Debug.Log($"[SentinelBrain] {name} yeşil küreyle vuruldu → Banished.");
            if (_settings.type == SentinelType.Black) _squad.OnLeaderBanished(this);
        }

        public void Revive()
        {
            if (!_dead || !_present) return;
            _dead = false;
            _killed = false;
            ResetToStart(true);
            if (_visualRoot != null && !_visualRoot.activeSelf) _visualRoot.SetActive(true);
            if (_smokeView != null) _smokeView.PlayEmerge(1.8f);
        }

        private void TickBanished(float dt)
        {
            _banishedTime += dt;
            _motor.ApplyTransform(dt);
            if (_visualRoot != null && _banishedTime >= _withdrawTime + 0.2f && _visualRoot.activeSelf) _visualRoot.SetActive(false);
        }

        public void OnSquadNews(Vector3 point, bool cordon)
        {
            if (!CanReceiveNews) return;
            EnterInvestigate(point, cordon);
        }

        public void ResetOnCheckpoint()
        {
            if (!_present || _dead || _state == SentinelState.Chase || _state == SentinelState.KillDash) return;
            _perception?.Reset();
            _perception?.SetGrace(_settings.respawnGrace);
            _perceptionElapsed = 0f;
            _focusCooldown = 0f;
            _lungeCooldown = 0f;
            _giveUpTimer = 0f;
            _chaseClock = 0f;
            _lungePhase = LungePhase.None;
            _holdsToken = false;
            SentinelDirector.ReleaseAttackToken(this);
            _investigateArrived = false;
            _cordon = false;
            EnterReturn();
        }

        private void TickGaze(float dt)
            => _gazeYaw = Mathf.MoveTowardsAngle(_gazeYaw, _gazeTarget, _settings.gazeTurnSpeed * dt);

        private void ApplySeparation(float dt)
        {
            if (_state == SentinelState.Lunge || _state == SentinelState.KillDash) return;
            float minDistance = _settings.separationDistance;
            Vector3 push = Vector3.zero;
            Vector3 ground = Ground;
            for (int i = 0; i < SentinelDirector.Count; i++)
            {
                SentinelBrain other = SentinelDirector.Brain(i);
                if (other == this || !other._present || other._state == SentinelState.Banished) continue;
                Vector3 d = ground - other.Ground;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr >= minDistance * minDistance || sqr < 0.0001f) continue;
                float m = Mathf.Sqrt(sqr);
                push += d / m * (1f - m / minDistance);
            }
            if (push.sqrMagnitude > 0.0001f) _motor.Translate(push * (_settings.separationSpeed * dt));
        }

        private void ReportThreat()
        {
            bool alarmed = _state == SentinelState.Alert || _state == SentinelState.Chase
                || _state == SentinelState.Lunge || _state == SentinelState.KillDash;
            ThreatState.Report(alarmed ? 1f : _perception.Awareness);
            if (!IsChasing) return;
            Vector3 d = PlayerSense.FeetPos - Ground;
            d.y = 0f;
            ThreatState.ReportChaser(d.magnitude);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_settings == null) return;
            PerceptionSettings sight = _settings.perception != null ? _settings.perception : PerceptionSettings.CreateRuntimeDefault(false);
            Vector3 eye = transform.position;
            Vector3 fwd = Application.isPlaying ? GazeDirection : transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();
            float r = sight.sightRange;
            Vector3 left = Quaternion.Euler(0f, -sight.sightHalfAngle, 0f) * fwd * r;
            Vector3 right = Quaternion.Euler(0f, sight.sightHalfAngle, 0f) * fwd * r;
            Gizmos.color = _settings.type == SentinelType.Black ? new Color(0.35f, 0.08f, 0.06f, 0.9f) : new Color(0.82f, 0.25f, 0.17f, 0.9f);
            Gizmos.DrawLine(eye, eye + left);
            Gizmos.DrawLine(eye, eye + right);
            Gizmos.DrawLine(eye + left, eye + fwd * r);
            Gizmos.DrawLine(eye + fwd * r, eye + right);
            Gizmos.DrawWireSphere(eye, sight.nearSenseRadius);
            if (!Application.isPlaying) return;
            UnityEditor.Handles.Label(eye + Vector3.up * 1.2f, $"{_state}  farkındalık {Awareness:F2}");
            Gizmos.color = Color.white;
            Gizmos.DrawLine(eye, _investigatePoint);
        }
#endif
    }
}
