using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class ChaseTrigger : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        [Tooltip("Dumanın doğacağı nokta (orada yerden kabarır). Boşsa K-23: arkadan/sağdan/soldan/üstten/aşağıdan " +
                 "ChaseSettings ağırlıklarıyla rastgele, telgraflı gelir.")]
        [SerializeField] private Transform _spawnPoint;

        [Tooltip("Oyuncu tetiğe girdikten kaç saniye sonra duman çıkar.")]
        [SerializeField, Min(0f)] private float _startDelay = 5f;

        [Tooltip("Bu kovalamanın süresi (s). 0 = ChaseSettings'teki süre.")]
        [SerializeField, Min(0f)] private float _chaseDuration = 18f;

        [Tooltip("Açıksa kaçılsa da yakalansa da bir daha tetiklenmez.")]
        [SerializeField] private bool _onlyOnce = false;

        private bool _armed = true;
        private bool _pending;
        private float _timer;
        private bool _owns;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnEnable()
        {
            VelumEvents.ChaseEnded += OnChaseEnded;
            VelumEvents.PlayerRespawned += OnPlayerRespawned;
        }

        private void OnDisable()
        {
            VelumEvents.ChaseEnded -= OnChaseEnded;
            VelumEvents.PlayerRespawned -= OnPlayerRespawned;
        }

        private void Update()
        {
            if (_pending && EnemyToggle.Disabled) { _pending = false; _owns = false; _armed = true; return; } if (!_pending) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _pending = false;

            if (_spawnPoint != null)
                VelumEvents.RaiseChaseRequestedTimed(_spawnPoint.position, _chaseDuration);
            else
                VelumEvents.RaiseChaseAutoRequested();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (EnemyToggle.Disabled || !_armed || !other.CompareTag(_playerTag)) return;

            _armed = false;
            _pending = true;
            _timer = _startDelay;
            _owns = true;
        }

        private void OnChaseEnded(bool caught)
        {
            if (!_owns) return;
            _owns = false;
            if (caught && !_onlyOnce) _armed = true;
        }

        private void OnPlayerRespawned()
        {
            if (!_owns) return;
            _pending = false;
            _owns = false;
            _armed = true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;

            Gizmos.color = new Color(0.56f, 0.68f, 0.35f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;

            Gizmos.color = new Color(0.56f, 0.68f, 0.35f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;

            if (_spawnPoint == null) return;

            Vector3 from = transform.TransformPoint(box.center);
            Vector3 to = _spawnPoint.position;

            Gizmos.color = new Color(0.8235f, 0.2549f, 0.1725f, 0.9f);
            Gizmos.DrawSphere(to, 0.6f);
            Gizmos.DrawWireSphere(to, 1.2f);
            Gizmos.DrawLine(from, to);

            UnityEditor.Handles.Label(to + Vector3.up * 1.35f,
                "Duman · " + _startDelay.ToString("0.##") + "s · " + _chaseDuration.ToString("0.##") + "s");
        }
#endif
    }
}
