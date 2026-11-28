using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(SmokeMaster))]
    public class SmokeMasterPatrol : MonoBehaviour
    {
        [Tooltip("Devriyenin birinci ucu (dünya konumu, m). Efendi süzülme yüksekliğinde.")]
        [SerializeField] private Vector3 _pointA;
        [Tooltip("Devriyenin ikinci ucu (dünya konumu, m).")]
        [SerializeField] private Vector3 _pointB;
        [Tooltip("Devriye hızı (m/s). Efendi'nin dönüş hızından (returnSpeed) düşük olmalı ki yuvayı yakalayabilsin.")]
        [SerializeField, Min(0.1f)] private float _speed = 1.8f;
        [Tooltip("Uçlarda bekleme ve etrafa bakma süresi (s).")]
        [SerializeField, Min(0f)] private float _waitTime = 3f;

        private SmokeMaster _master;
        private Vector3 _home;
        private bool _towardB = true;
        private float _wait;

        public Vector3 PointA => _pointA;
        public Vector3 PointB => _pointB;

        public void Configure(Vector3 a, Vector3 b, float speed, float waitTime)
        {
            _pointA = a;
            _pointB = b;
            _speed = speed;
            _waitTime = waitTime;
        }

        private void Awake() => _master = GetComponent<SmokeMaster>();

        private void OnEnable() => VelumEvents.PlayerRespawned += OnPlayerRespawned;

        private void OnDisable() => VelumEvents.PlayerRespawned -= OnPlayerRespawned;

        private void Start() => Restart();

        private void OnPlayerRespawned() => Restart();

        private void Restart()
        {
            _home = _pointA;
            _towardB = true;
            _wait = 0f;
            _master.SetHome(_home, YawToward(_pointB - _pointA), true);
        }

        private void Update()
        {
            if (_master.CurrentState != SmokeMaster.State.Dormant) return;
            float dt = Time.deltaTime;
            Vector3 target = _towardB ? _pointB : _pointA;

            if (_wait > 0f)
            {
                _wait -= dt;
                _master.SetHome(_home, YawToward(target - _home), false);
                return;
            }

            _home = Vector3.MoveTowards(_home, target, _speed * dt);
            _master.SetHome(_home, YawToward(target - _home), false);
            if ((target - _home).sqrMagnitude > 0.0001f) return;
            _towardB = !_towardB;
            _wait = _waitTime;
        }

        private static float YawToward(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction).eulerAngles.y : 0f;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.82f, 0.25f, 0.17f, 0.9f);
            Gizmos.DrawLine(_pointA, _pointB);
            Gizmos.DrawWireSphere(_pointA, 0.4f);
            Gizmos.DrawWireSphere(_pointB, 0.4f);
            UnityEditor.Handles.Label((_pointA + _pointB) * 0.5f, $"{Vector3.Distance(_pointA, _pointB):F1} m, bekleme {_waitTime:F1} sn");
        }
#endif
    }
}
