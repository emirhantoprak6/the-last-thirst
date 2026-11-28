using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    public class SetPieceSequence : MonoBehaviour, IWorldStateListener
    {
        [Tooltip("Oynayacak hareketliler (kendi gecikmeleriyle sıralı).")]
        [SerializeField] private TriggeredMover[] _movers = new TriggeredMover[0];
        [Tooltip("Kamera darbesi şiddeti (0–1).")]
        [SerializeField] private float _joltStrength = 0.6f;
        [Tooltip("Play'den kamera darbesine kadar süre (s): parça yere çarptığı an.")]
        [SerializeField] private float _joltDelay = 0.6f;
        [Tooltip("Kalıcı bayrak (isteğe bağlı).")]
        [SerializeField] private WorldFlag _flag;

        private float _timer = -1f;
        private bool _played;

        private void Awake() => enabled = false;

        private void Start()
        {
            if (WorldState.IsSet(_flag)) ApplyInstant();
        }

        public void Play()
        {
            if (_played || !RegenerationSettings.Active.liveEventsEnabled) return;
            _played = true;
            WorldState.Set(_flag);
            for (int i = 0; i < _movers.Length; i++) if (_movers[i] != null) _movers[i].Play();
            _timer = _joltDelay;
            enabled = true;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            enabled = false;
            VelumEvents.RaiseCameraJolt(_joltStrength);
        }

        public void ApplyInstant()
        {
            _played = true;
            for (int i = 0; i < _movers.Length; i++) if (_movers[i] != null) _movers[i].SnapToEnd();
        }

#if UNITY_EDITOR
        public void EditorConfigure(TriggeredMover[] movers, float jolt, float joltDelay, WorldFlag flag)
        {
            _movers = movers;
            _joltStrength = jolt;
            _joltDelay = joltDelay;
            _flag = flag;
        }

        public TriggeredMover[] EditorMovers => _movers;
#endif
    }
}
