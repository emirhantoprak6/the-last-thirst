using UnityEngine;
using Velum.Core;
using Velum.World.Sentinels;

namespace Velum.Player
{
    public class ListenController : MonoBehaviour
    {
        [Tooltip("Dinleme başlamadan önce Q'nun basılı kalması gereken süre (sn). Yanlışlıkla basmayı önler.")]
        [SerializeField] private float _startDelay = 0.2f;
        [Tooltip("Dalga yeniden çıkma aralığı (sn).")]
        [SerializeField] private float _pulseInterval = 2.4f;
        [Tooltip("Dalga genişleme süresi (sn).")]
        [SerializeField] private float _pulseDuration = 1.1f;
        [Tooltip("Dinleme yarıçapı (m).")]
        [SerializeField] private float _listenRadius = 25f;
        [Tooltip("Dalga bir gözcüye ulaştıktan sonra silüetin sönme süresi (sn), Q basılıyken.")]
        [SerializeField] private float _revealFadeHeld = 2f;
        [Tooltip("Q bırakılınca silüetlerin ve soluklaşmanın sönme süresi (sn).")]
        [SerializeField] private float _revealFadeReleased = 1f;
        [Tooltip("Hareketsiz, tarama yapmayan gözcünün silüet parlaklığı (0-1). Sessiz düşman zor duyulur.")]
        [SerializeField] private float _idleAlpha = 0.35f;
        [Tooltip("Dalga halkası taban kalınlığı (m). Uzaklaştıkça dalga yarıçapının %6 kadarı eklenir (uzakta da okunsun).")]
        [SerializeField] private float _waveThickness = 0.5f;
        [Tooltip("Silüet dünya yarıçapı (m).")]
        [SerializeField] private float _silhouetteRadius = 1.2f;

        private PlayerController _controller;
        private float _holdTime;
        private bool _listening;
        private float _pulseTimer;
        private float _waveAge;
        private bool _waveActive;
        private float _strength;
        private float[] _reveal = new float[16];

        private SentinelBrain[] _eyeOwner = new SentinelBrain[16];
        private SentinelEyeView[] _eyeViews = new SentinelEyeView[16];
        private SentinelSmokeView[] _smokeViews = new SentinelSmokeView[16];
        private bool _stateDirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureOnPlayer()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null && player.GetComponent<ListenController>() == null)
                player.gameObject.AddComponent<ListenController>();
        }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
        }

        private void OnDisable()
        {
            _listening = false;
            _holdTime = 0f;
            _strength = 0f;
            PlayerSense.ListenHeld = false;
            ListenState.Clear();
        }

        private void Update()
        {
            if (_controller == null || _controller.Input == null) return;

            PlayerInputReader input = _controller.Input;
            bool wantListen = input.ListenHeld && !input.AimHeld;

            if (wantListen)
            {
                if (!_listening)
                {
                    _holdTime += Time.deltaTime;
                    if (_holdTime >= _startDelay) BeginListening();
                }
            }
            else
            {
                _holdTime = 0f;
                if (_listening) EndListening();
            }

            if (!_listening && _strength <= 0f && !_stateDirty) return;

            float dt = Time.deltaTime;
            Vector3 origin = transform.position + Vector3.up * 1.2f;

            float waveRadius = 0f;
            float wavePower = 0f;
            if (_listening)
            {
                _pulseTimer += dt;
                if (_pulseTimer >= _pulseInterval)
                {
                    _pulseTimer = 0f;
                    _waveAge = 0f;
                    _waveActive = true;
                }
                if (_waveActive)
                {
                    _waveAge += dt;
                    if (_waveAge >= _pulseDuration) _waveActive = false;
                }
                if (_waveActive)
                {
                    float t = _waveAge / _pulseDuration;
                    waveRadius = _listenRadius * t;
                    wavePower = Mathf.Lerp(1f, 0.25f, t);
                }
                _strength = Mathf.MoveTowards(_strength, 1f, dt / 0.25f);
            }
            else
            {
                _strength = Mathf.MoveTowards(_strength, 0f, dt / _revealFadeReleased);
            }

            float fadeRate = dt / (_listening ? _revealFadeHeld : _revealFadeReleased);
            Vector4[] posArr = ListenState.RevealPosArray;
            Vector4[] dataArr = ListenState.RevealDataArray;
            int n = SentinelDirector.Count;
            if (n > _reveal.Length)
            {
                System.Array.Resize(ref _reveal, n * 2);
                System.Array.Resize(ref _eyeOwner, n * 2);
                System.Array.Resize(ref _eyeViews, n * 2);
                System.Array.Resize(ref _smokeViews, n * 2);
            }

            int count = 0;
            bool anyVisible = false;
            for (int i = 0; i < n; i++)
            {
                SentinelBrain brain = SentinelDirector.Brain(i);
                if (brain == null) { _reveal[i] = 0f; continue; }

                float radius = _listenRadius;
                Vector3 p = brain.OrbPosition;
                float d = Vector3.Distance(p, origin);

                if (brain.State == SentinelState.Banished)
                {
                    _reveal[i] = Mathf.MoveTowards(_reveal[i], 0f, dt / 0.4f);
                }
                else if (_listening && _waveActive && d <= radius && d <= waveRadius)
                {
                    _reveal[i] = 1f;
                }
                else
                {
                    _reveal[i] = Mathf.MoveTowards(_reveal[i], 0f, fadeRate);
                }

                if (_eyeOwner[i] != brain)
                {
                    _eyeOwner[i] = brain;
                    brain.TryGetComponent(out _eyeViews[i]);
                    _smokeViews[i] = brain.GetComponentInChildren<SentinelSmokeView>(true);
                }
                bool revealed = _reveal[i] > 0.01f;
                brain.Revealed = _reveal[i];

                if (brain.State != SentinelState.Banished)
                {
                    if (_eyeViews[i] != null) _eyeViews[i].SetVisible(revealed);
                    if (_smokeViews[i] != null) _smokeViews[i].SetVisible(revealed);
                }

                if (_reveal[i] <= 0.01f) continue;
                anyVisible = true;
            }
            for (int i = count; i < posArr.Length; i++)
            {
                posArr[i] = Vector4.zero;
                dataArr[i] = Vector4.zero;
            }

            if (_strength <= 0f && !anyVisible && !_listening)
            {
                ListenState.Clear();
                _stateDirty = false;
                return;
            }

            _stateDirty = true;
            ListenState.Set(_strength, origin, waveRadius, _waveThickness + waveRadius * 0.06f, wavePower, count);
        }

        private void BeginListening()
        {
            _listening = true;
            _pulseTimer = _pulseInterval;
            _waveActive = false;
            PlayerSense.ListenHeld = true;
        }

        private void EndListening()
        {
            _listening = false;
            _waveActive = false;
            PlayerSense.ListenHeld = false;
        }
    }
}
