using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class UpdraftVolume : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Başta açık mı?")]
        [SerializeField] private bool _startActive = true;
        [Tooltip("Kutunun tepesinin üstüne ek tavan (m). Kaldırma bu yüksekliğe kadar sürer.")]
        [SerializeField] private float _maxAltitudeAboveTop = 3f;
        [Tooltip("Yükselen toz/yaprak parçacıkları (görsel telgraf).")]
        [SerializeField] private ParticleSystem _particles;
        [Tooltip("Kalıcı açılma bayrağı (isteğe bağlı; kayıttan yüklemede açık başlar).")]
        [SerializeField] private WorldFlag _activeFlag;

        private BoxCollider _box;
        private bool _active;
        private bool _playerInside;

        public bool IsActive => _active;

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        private void Start()
        {
            bool on = _startActive || WorldState.IsSet(_activeFlag);
            SetActive(on && RegenerationSettings.Active.updraftEnabled);
        }

        public void Activate()
        {
            WorldState.Set(_activeFlag);
            SetActive(RegenerationSettings.Active.updraftEnabled);
        }

        private void SetActive(bool on)
        {
            _active = on;
            if (_particles != null)
            {
                if (on && !_particles.isPlaying) _particles.Play();
                else if (!on && _particles.isPlaying) _particles.Stop();
            }
            if (on && _playerInside) EnterState();
            if (!on) UpdraftState.Exit(this);
        }

        private float CeilingY => transform.TransformPoint(_box.center + Vector3.up * (_box.size.y * 0.5f)).y + _maxAltitudeAboveTop;

        private void EnterState()
        {
            var t = RegenerationSettings.Active.updraft;
            UpdraftState.Enter(this, CeilingY, t.liftAcceleration, t.maxRiseSpeed);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;
            _playerInside = true;
            if (_active) EnterState();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;
            _playerInside = false;
            UpdraftState.Exit(this);
        }

        private void OnDisable()
        {
            _playerInside = false;
            UpdraftState.Exit(this);
        }

#if UNITY_EDITOR
        public void EditorConfigure(bool startActive, float maxAltitudeAboveTop, ParticleSystem particles, WorldFlag flag)
        {
            _startActive = startActive;
            _maxAltitudeAboveTop = maxAltitudeAboveTop;
            _particles = particles;
            _activeFlag = flag;
        }

        public float EditorCeilingY => transform.TransformPoint(GetComponent<BoxCollider>().center + Vector3.up * (GetComponent<BoxCollider>().size.y * 0.5f)).y + _maxAltitudeAboveTop;

        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.95f, 0.85f, 0.4f, 0.18f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
#endif
    }
}
