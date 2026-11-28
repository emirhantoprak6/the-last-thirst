using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class CrumblePlatform : MonoBehaviour, IResettable
    {
        private enum Phase { Idle, Shaking, Falling, Down, Rising }

        [Tooltip("Ayak bu yükseklik farkı (m) içinde ve üst yüzey sınırları içindeyse 'üstünde' sayılır.")]
        [SerializeField] private float _standTolerance = 0.3f;

        private const float StepFps = 12f;
        private const float RiseTime = 0.5f;
        private static readonly Collider[] _overlap = new Collider[2];

        private BoxCollider _box;
        private Vector3 _restLocal;
        private Phase _phase;
        private float _timer;
        private float _stepClock;
        private int _playerMask;

        public bool IsDown => _phase == Phase.Falling || _phase == Phase.Down;

        public static event System.Action<Vector3> ShakeStarted;

        public static event System.Action<Vector3> Fell;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ShakeStarted = null;
            Fell = null;
        }

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _restLocal = transform.localPosition;
            _playerMask = LayerMask.GetMask("Player");
        }

        private void OnEnable() => ResettableRegistry.Register(this);
        private void OnDisable() => ResettableRegistry.Unregister(this);

        private void Update()
        {
            if (!RegenerationSettings.Active.liveEventsEnabled) return;
            var t = RegenerationSettings.Active.liveEvents;
            switch (_phase)
            {
                case Phase.Idle:
                    if (PlayerOnTop()) Begin(t.crumbleShakeTime);
                    break;
                case Phase.Shaking:
                    TickShake(t);
                    break;
                case Phase.Falling:
                    TickFall(t);
                    break;
                case Phase.Down:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f && PlayerFarEnough(t.crumbleRestoreDistance)) BeginRise();
                    break;
                case Phase.Rising:
                    TickRise(t);
                    break;
            }
        }

        public void Begin(float shakeTime)
        {
            if (_phase != Phase.Idle) return;
            _phase = Phase.Shaking;
            _timer = shakeTime;
            _stepClock = 0f;
            ShakeStarted?.Invoke(transform.position);
        }

        private void TickShake(RegenerationSettings.LiveEventTuning t)
        {
            _timer -= Time.deltaTime;
            _stepClock -= Time.deltaTime;
            if (_stepClock <= 0f)
            {
                _stepClock = 1f / StepFps;
                Vector2 jitter = Random.insideUnitCircle * t.crumbleShakeAmplitude;
                transform.localPosition = _restLocal + new Vector3(jitter.x, 0f, jitter.y);
            }
            if (_timer > 0f) return;
            _phase = Phase.Falling;
            _timer = 0f;
            _box.enabled = false;
            VelumEvents.RaiseCameraJolt(0.15f);
            Fell?.Invoke(transform.position);
        }

        private void TickFall(RegenerationSettings.LiveEventTuning t)
        {
            _timer += Time.deltaTime / Mathf.Max(0.05f, t.crumbleFallTime);
            float k = Mathf.Clamp01(_timer);
            transform.localPosition = _restLocal + Vector3.down * (t.crumbleFallDistance * k * k);
            if (k < 1f) return;
            _phase = Phase.Down;
            _timer = t.crumbleRestoreTime;
        }

        private void BeginRise()
        {
            _phase = Phase.Rising;
            _timer = 0f;
        }

        private void TickRise(RegenerationSettings.LiveEventTuning t)
        {
            float next = Mathf.Clamp01(_timer + Time.deltaTime / RiseTime);

            if (next >= 1f && OccupiedByPlayer()) return;
            _timer = next;
            transform.localPosition = _restLocal + Vector3.down * (t.crumbleFallDistance * (1f - _timer));
            if (_timer < 1f) return;
            Restore();
        }

        private void Restore()
        {
            transform.localPosition = _restLocal;
            _box.enabled = true;
            _phase = Phase.Idle;
        }

        private bool PlayerOnTop()
        {
            if (!PlayerLocator.Exists) return false;
            Vector3 local = transform.InverseTransformPoint(PlayerLocator.Position) - _box.center;
            Vector3 half = _box.size * 0.5f;
            float top = half.y;
            float tol = _standTolerance / Mathf.Max(0.0001f, transform.lossyScale.y);
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z && Mathf.Abs(local.y - top) <= tol;
        }

        private bool PlayerFarEnough(float distance)
        {
            if (!PlayerLocator.Exists) return true;
            Vector3 top = transform.parent != null ? transform.parent.TransformPoint(_restLocal) : _restLocal;
            Vector3 d = PlayerLocator.Position - top;
            d.y = 0f;
            return d.sqrMagnitude >= distance * distance;
        }

        private bool OccupiedByPlayer()
        {
            if (_playerMask == 0) return false;
            Transform p = transform.parent;
            Vector3 rest = p != null ? p.TransformPoint(_restLocal) : _restLocal;
            Vector3 center = rest + transform.rotation * Vector3.Scale(_box.center, transform.lossyScale);
            Vector3 half = Vector3.Scale(_box.size * 0.5f, transform.lossyScale);
            half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y) + 0.1f, Mathf.Abs(half.z));
            return Physics.OverlapBoxNonAlloc(center, half, _overlap, transform.rotation, _playerMask, QueryTriggerInteraction.Ignore) > 0;
        }

        public void CaptureCheckpoint() { }

        public void ResetToCheckpoint()
        {
            if (_phase == Phase.Idle) return;
            Restore();
        }
    }
}
