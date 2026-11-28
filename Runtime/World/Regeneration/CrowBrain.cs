using UnityEngine;
using UnityEngine.Events;
using Velum.Core;

namespace Velum.World
{
    public class CrowBrain : MonoBehaviour, IWorldStateListener
    {
        public enum Mode { Sleeping, Startled, Perched, Flying, Drinking, Gone }

        [Header("Kimlik")]
        [Tooltip("Kuzgun kimliği (olaylar için).")]
        [SerializeField] private int _crowId;
        [Tooltip("Başlangıç durumu.")]
        [SerializeField] private Mode _startMode = Mode.Perched;
        [Tooltip("Uyanma bayrağı (Sleeping kuzgunlar için; tür: Crow).")]
        [SerializeField] private WorldFlag _wokeFlag;

        [Header("Rota")]
        [Tooltip("Tünekler, sırayla. Rehber kuzgun oyuncu yaklaştıkça bir sonrakine uçar.")]
        [SerializeField] private Transform[] _perches = new Transform[0];
        [Tooltip("Yenilenme başlayınca (dönüş) izlenecek tünekler. Boşsa yerinde kalır.")]
        [SerializeField] private Transform[] _returnPerches = new Transform[0];
        [Tooltip("Fırtına: sadece rüzgâr sakinken uçar (siperden sipere).")]
        [SerializeField] private bool _waitForCalm;

        [Header("Görsel (yer tutucu)")]
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _wingL;
        [SerializeField] private Transform _wingR;

        [Header("Olay")]
        [Tooltip("Uyanınca (moloz düşer, kısa yol kapanır).")]
        [SerializeField] private UnityEvent _onWoke = new UnityEvent();

        private const float AnimFps = 12f;
        private const float StartleTime = 1.1f;
        private const float WingOpenAngle = 70f;

        private Mode _mode;
        private Transform[] _route;
        private int _perchIndex;
        private Vector3 _flyFrom;
        private Vector3 _flyTo;
        private Quaternion _flyToRot;
        private float _flyTime;
        private float _flyDuration;
        private float _timer;
        private float _animClock;
        private float _animTime;
        private Vector3 _bodyRest;

        public Mode CurrentMode => _mode;

        private void Awake()
        {
            _route = _perches;
            if (_body != null) _bodyRest = _body.localPosition;
        }

        private void OnEnable()
        {
            VelumEvents.NoiseMade += OnNoise;
            VelumEvents.RegrowthStarted += OnRegrowth;
        }

        private void OnDisable()
        {
            VelumEvents.NoiseMade -= OnNoise;
            VelumEvents.RegrowthStarted -= OnRegrowth;
        }

        private void Start()
        {
            if (!RegenerationSettings.Active.crowEnabled)
            {
                gameObject.SetActive(false);
                return;
            }
            _mode = _startMode;
            if (_route.Length > 0 && _mode == Mode.Perched) SnapToPerch(0);
            if (_mode == Mode.Sleeping && WorldState.IsSet(_wokeFlag)) ApplyInstant();
            if (RegrowthDirector.HasStarted && _returnPerches.Length > 0) OnRegrowth();
        }

        private void OnNoise(Vector3 position, float radius)
        {
            if (_mode != Mode.Sleeping) return;
            float hear = radius + RegenerationSettings.Active.crow.hearingRadius;
            if ((position - transform.position).sqrMagnitude > hear * hear) return;
            Wake();
        }

        private void Wake()
        {
            _mode = Mode.Startled;
            _timer = StartleTime;
            WorldState.Set(_wokeFlag);
            VelumEvents.RaiseCrowWoke(_crowId);
            _onWoke.Invoke();
        }

        private void OnRegrowth()
        {
            if (_returnPerches.Length == 0 || _mode == Mode.Gone) return;
            _route = _returnPerches;
            _perchIndex = -1;
            FlyTo(0);
        }

        public void ApplyInstant()
        {
            if (_route.Length > 0) SnapToPerch(_route.Length - 1);
            else Hide();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            switch (_mode)
            {
                case Mode.Sleeping: Animate(0.1f, 0f, dt); break;
                case Mode.Startled: TickStartled(dt); break;
                case Mode.Perched:
                case Mode.Drinking:
                    TickPerched(dt);
                    break;
                case Mode.Flying: TickFlying(dt); break;
            }
        }

        private void TickStartled(float dt)
        {
            Animate(1f, 1f, dt);
            _timer -= dt;
            if (_timer > 0f) return;
            if (_route.Length > 0) FlyTo(0);
            else FlyAway();
        }

        private void TickPerched(float dt)
        {
            Animate(_mode == Mode.Drinking ? 0.6f : 0.25f, 0f, dt);
            int next = _perchIndex + 1;
            if (next >= _route.Length || !PlayerLocator.Exists) return;
            if (_waitForCalm && WindState.Phase != WindState.GustPhase.Calm && WindState.Phase != WindState.GustPhase.None) return;

            float r = RegenerationSettings.Active.crow.approachRadius;
            Vector3 here = _route[Mathf.Max(0, _perchIndex)].position;
            if ((PlayerLocator.Position - here).sqrMagnitude <= r * r) FlyTo(next);
        }

        private void FlyTo(int index)
        {
            if (index < 0 || index >= _route.Length || _route[index] == null) return;
            var t = RegenerationSettings.Active.crow;
            _flyFrom = transform.position;
            _flyTo = _route[index].position;
            _flyToRot = _route[index].rotation;
            _perchIndex = index;
            _flyTime = 0f;
            _flyDuration = Mathf.Max(0.4f, Vector3.Distance(_flyFrom, _flyTo) / Mathf.Max(0.1f, t.flightSpeed));
            _mode = Mode.Flying;
        }

        private void FlyAway()
        {
            _flyFrom = transform.position;
            _flyTo = _flyFrom + Vector3.up * 25f + transform.forward * 20f;
            _flyToRot = transform.rotation;
            _flyTime = 0f;
            _flyDuration = 3f;
            _perchIndex = -2;
            _mode = Mode.Flying;
        }

        private void TickFlying(float dt)
        {
            var t = RegenerationSettings.Active.crow;
            _flyTime += dt / _flyDuration;
            float k = Mathf.Clamp01(_flyTime);
            float eased = k * k * (3f - 2f * k);
            float arc = Vector3.Distance(_flyFrom, _flyTo) * t.flightArc;
            Vector3 pos = Vector3.Lerp(_flyFrom, _flyTo, eased) + Vector3.up * (arc * 4f * k * (1f - k));
            Vector3 heading = Vector3.ProjectOnPlane(_flyTo - _flyFrom, Vector3.up);
            if (heading.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
            transform.position = pos;
            Animate(1f, 1f, dt);
            if (k < 1f) return;

            if (_perchIndex == -2)
            {
                Hide();
                return;
            }
            transform.rotation = _flyToRot;
            _mode = _route == _returnPerches || _startMode != Mode.Drinking ? Mode.Perched : Mode.Drinking;
        }

        private void SnapToPerch(int index)
        {
            if (index < 0 || index >= _route.Length || _route[index] == null) return;
            _perchIndex = index;
            transform.SetPositionAndRotation(_route[index].position, _route[index].rotation);
            if (_mode != Mode.Drinking) _mode = Mode.Perched;
        }

        private void Hide()
        {
            _mode = Mode.Gone;
            gameObject.SetActive(false);
        }

        private void Animate(float bob, float flap, float dt)
        {
            _animTime += dt;
            _animClock -= dt;
            if (_animClock > 0f) return;
            _animClock = 1f / AnimFps;

            float rate = RegenerationSettings.Active.crow.flapRate;
            if (_body != null)
                _body.localPosition = _bodyRest + Vector3.up * (Mathf.Sin(_animTime * 2.1f) * 0.015f * bob);
            float wing = flap > 0f ? Mathf.Abs(Mathf.Sin(_animTime * rate * Mathf.PI)) * WingOpenAngle * flap : 0f;
            if (_wingL != null) _wingL.localRotation = Quaternion.Euler(0f, 0f, wing);
            if (_wingR != null) _wingR.localRotation = Quaternion.Euler(0f, 0f, -wing);
        }

#if UNITY_EDITOR
        public void EditorConfigure(int id, Mode start, WorldFlag woke, Transform[] perches, Transform[] returnPerches, bool waitForCalm, Transform body, Transform wingL, Transform wingR)
        {
            _crowId = id;
            _startMode = start;
            _wokeFlag = woke;
            _perches = perches ?? new Transform[0];
            _returnPerches = returnPerches ?? new Transform[0];
            _waitForCalm = waitForCalm;
            _body = body;
            _wingL = wingL;
            _wingR = wingR;
        }

        public UnityEvent EditorOnWoke => _onWoke;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);
            Transform prev = transform;
            foreach (Transform p in _perches)
            {
                if (p == null) continue;
                Gizmos.DrawLine(prev.position, p.position);
                Gizmos.DrawWireSphere(p.position, 0.3f);
                prev = p;
            }
        }
#endif
    }
}
