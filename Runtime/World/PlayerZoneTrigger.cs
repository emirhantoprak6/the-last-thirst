using UnityEngine;
using UnityEngine.Events;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class PlayerZoneTrigger : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Oyuncu alana girince çağrılır (TriggeredMover.Play vb.). Sadece bir kez.")]
        [SerializeField] private UnityEvent _onEntered = new UnityEvent();

        private bool _fired;

        public UnityEvent OnEntered => _onEntered;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fired || !other.CompareTag(_playerTag)) return;
            _fired = true;
            _onEntered.Invoke();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.6f, 0.3f, 0.9f, 0.2f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
#endif
    }
}
