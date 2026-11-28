using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class CinematicHintTrigger : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Kameranın döneceği nokta (kapı, kol, karşı kıyı…).")]
        [SerializeField] private Transform _targetFocus;
        [Tooltip("İpucu süresi (s). Bu sürede kamera odağa bakar, oyuncu yürür.")]
        [SerializeField] private float _hintDuration = 2.5f;
        [Tooltip("İpucu sırasında dikey FOV (°). Normal kadrajdan dar = yakınlaşma.")]
        [SerializeField] private float _zoomFov = 42f;

        private bool _used;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_used || _targetFocus == null || !other.CompareTag(_playerTag)) return;
            _used = true;
            VelumEvents.RaiseCinematicHint(_targetFocus.position, _hintDuration, _zoomFov);
            enabled = false;
        }

#if UNITY_EDITOR

        public void EditorConfigure(Transform focus, float duration, float fov)
        {
            _targetFocus = focus;
            _hintDuration = duration;
            _zoomFov = fov;
        }

        private void OnDrawGizmos()
        {
            if (_targetFocus == null) return;
            Gizmos.color = new Color(0.95f, 0.75f, 0.35f, 0.8f);
            Gizmos.DrawLine(transform.position, _targetFocus.position);
            Gizmos.DrawWireSphere(_targetFocus.position, 0.3f);
        }
#endif
    }
}
