using UnityEngine;
using UnityEngine.InputSystem;
using Velum.Core;

namespace Velum.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerMotor))]
    [RequireComponent(typeof(PlayerAnimatorBridge))]
    [RequireComponent(typeof(PlayerInput))]
    [RequireComponent(typeof(EnvironmentProbe))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Tuning (PlayerTuning ScriptableObject)")]
        [SerializeField] private PlayerTuning _tuning;

        [Header("Test")]
        [Tooltip("Süzülme oyunun başından açık olsun mu? Normalde kapalı: ilk kez 'Takeoff' checkpoint'inde (Durum 3 kalkış) açılır. Sahneyi ortadan test ederken aç.")]
        [SerializeField] private bool _glideUnlockedAtStart;

        public PlayerInputReader Input { get; private set; }
        public PlayerMotor Motor { get; private set; }
        public PlayerAnimatorBridge AnimBridge { get; private set; }
        public PlayerTuning Tuning => _tuning;
        public VFX.PlayerMovementVFX MovementVfx { get; private set; }
        public EnvironmentProbe Probe { get; private set; }
        public PlayerHandIK HandIK { get; private set; }
        public CloakController Cloak { get; private set; }

        public BodyInertiaRig BodyReaction { get; private set; }
        public Transform CameraTransform { get; private set; }

        public float CurrentHorizontalSpeed => CurrentState != null ? CurrentState.HorizontalSpeed : 0f;

        public bool GlideUnlocked { get; set; }

        public PlayerState CurrentState { get; private set; }

        public GroundedState GroundedStateInstance { get; private set; }
        public AirborneState AirborneStateInstance { get; private set; }
        public GlideState GlideStateInstance { get; private set; }
        public LedgeHangState LedgeHangStateInstance { get; private set; }
        public ClimbUpState ClimbUpStateInstance { get; private set; }
        public PushState PushStateInstance { get; private set; }
        public CinematicLockState CinematicLockStateInstance { get; private set; }
        public CrouchState CrouchStateInstance { get; private set; }
        public NarrowPassageState NarrowPassageStateInstance { get; private set; }
        public LadderState LadderStateInstance { get; private set; }
        public InteractState InteractStateInstance { get; private set; }
        public ThrowState ThrowStateInstance { get; private set; }
        public OrbCastState OrbCastStateInstance { get; private set; }
        public ApproachState ApproachStateInstance { get; private set; }
        public CinematicWalkState CinematicWalkStateInstance { get; private set; }
        public CinematicGlideState CinematicGlideStateInstance { get; private set; }

        public OrbCaster Orb { get; private set; }

        private void Awake()
        {
            if (_tuning == null)
            {
                Debug.LogError("[PlayerController] PlayerTuning ScriptableObject atanmadı!", this);
                enabled = false;
                return;
            }

            Input = GetComponent<PlayerInputReader>();
            Motor = GetComponent<PlayerMotor>();
            AnimBridge = GetComponent<PlayerAnimatorBridge>();
            MovementVfx = GetComponent<VFX.PlayerMovementVFX>();
            Probe = GetComponent<EnvironmentProbe>();
            HandIK = GetComponent<PlayerHandIK>();
            Orb = GetComponent<OrbCaster>();
            Cloak = GetComponentInChildren<CloakController>();
            BodyReaction = GetComponent<BodyInertiaRig>();
            if (GetComponent<ThrowLaunchRelay>() == null) gameObject.AddComponent<ThrowLaunchRelay>();

            Motor.Initialize(this, _tuning);
            Probe.Initialize(_tuning);
            GlideUnlocked = _glideUnlockedAtStart;

            GroundedStateInstance = CreateState<GroundedState>();
            AirborneStateInstance = CreateState<AirborneState>();
            GlideStateInstance = CreateState<GlideState>();
            LedgeHangStateInstance = CreateState<LedgeHangState>();
            ClimbUpStateInstance = CreateState<ClimbUpState>();
            PushStateInstance = CreateState<PushState>();
            CinematicLockStateInstance = CreateState<CinematicLockState>();
            CrouchStateInstance = CreateState<CrouchState>();
            NarrowPassageStateInstance = CreateState<NarrowPassageState>();
            LadderStateInstance = CreateState<LadderState>();
            InteractStateInstance = CreateState<InteractState>();
            ThrowStateInstance = CreateState<ThrowState>();
            OrbCastStateInstance = CreateState<OrbCastState>();
            ApproachStateInstance = CreateState<ApproachState>();
            CinematicWalkStateInstance = CreateState<CinematicWalkState>();
            CinematicGlideStateInstance = CreateState<CinematicGlideState>();
        }

        private T CreateState<T>() where T : PlayerState, new()
        {
            var state = new T();
            state.Init(this);
            return state;
        }

        private void Start()
        {
            if (GetComponent<ListenController>() == null) gameObject.AddComponent<ListenController>();
            if (GetComponent<PlayerSenseReporter>() == null) gameObject.AddComponent<PlayerSenseReporter>();

            ChangeState(GroundedStateInstance);
        }

        private void OnEnable()
        {
            PlayerLocator.Register(transform);
            VelumEvents.GlideUnlocked += OnGlideUnlocked;
            VelumEvents.CinematicHintStarted += OnCinematicHint;
        }

        private void OnDisable()
        {
            PlayerLocator.Unregister(transform);
            VelumEvents.GlideUnlocked -= OnGlideUnlocked;
            VelumEvents.CinematicHintStarted -= OnCinematicHint;
        }

        private void OnGlideUnlocked() => GlideUnlocked = true;

        private void OnCinematicHint(Vector3 focus, float duration, float fov)
            => GroundedStateInstance?.LockToWalk(duration);

        private void Update()
        {
            if (CameraTransform == null)
            {
                Camera cam = Camera.main;
                if (cam != null) CameraTransform = cam.transform;
            }

            Motor.UpdateGroundState();

            bool isGroundedForAnim = Motor.IsGrounded;
            if (CurrentState is AirborneState airborne && !airborne.CanLand)
            {
                isGroundedForAnim = false;
            }

            else if (CurrentState is CinematicGlideState)
            {
                isGroundedForAnim = false;
            }

            AnimBridge.SetGrounded(isGroundedForAnim);
            AnimBridge.SetVerticalVelocity(Motor.VerticalVelocity);

            AnimBridge.SetHasMoveInput(Input.MoveInput.sqrMagnitude > 0.01f);

            CurrentState?.Tick();
        }

        private void FixedUpdate()
        {
            CurrentState?.FixedTick();
        }

        public void ChangeState(PlayerState newState)
        {
            if (newState == null)
            {
                Debug.LogWarning("[PlayerController] ChangeState: null state geçilemez.");
                return;
            }

            if (CurrentState == newState) return;

            CurrentState?.Exit();
            CurrentState = newState;
            CurrentState.Enter();

#if UNITY_EDITOR
            Debug.Log($"[PlayerController] → {newState.GetType().Name}");
#endif
        }

        public Vector3 CameraRelativeInput()
        {
            Vector2 move = Input.MoveInput;
            Transform cam = CameraTransform;
            Vector3 forward = cam != null ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : transform.forward;
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : transform.right;
            return Vector3.ClampMagnitude(forward * move.y + right * move.x, 1f);
        }

        public void KeepBodyOutOfWall(Vector3 intoWall, bool includeFeet = false)
        {
            float depth = BodyPenetration(intoWall, includeFeet);
            if (depth <= 0f) return;
            Motor.Teleport(transform.position - intoWall * depth, transform.rotation);
        }

        public float BodyPenetration(Vector3 intoWall, bool includeFeet = false)
        {
            float clearance = _tuning.climbBodyClearance;
            float depth = 0f;
            if (AnimBridge.Head != null) depth = Mathf.Max(depth, Probe.BodyPenetration(AnimBridge.Head.position, intoWall, clearance));
            if (AnimBridge.Chest != null) depth = Mathf.Max(depth, Probe.BodyPenetration(AnimBridge.Chest.position, intoWall, clearance));
            if (!includeFeet) return depth;

            float footClearance = _tuning.climbFootClearance;
            if (AnimBridge.LeftFoot != null) depth = Mathf.Max(depth, Probe.BodyPenetration(AnimBridge.LeftFoot.position, intoWall, footClearance));
            if (AnimBridge.RightFoot != null) depth = Mathf.Max(depth, Probe.BodyPenetration(AnimBridge.RightFoot.position, intoWall, footClearance));
            return depth;
        }

        public void Respawn(Vector3 position, Quaternion rotation)
        {
            Vector3 delta = position - transform.position;
            Motor.ResetVelocities();
            Motor.Teleport(position, rotation);
            AnimBridge.CrossFade(PlayerAnimatorBridge.StateIdle, 0f);
            VelumEvents.RaisePlayerWarped(delta, rotation);
        }
    }
}
