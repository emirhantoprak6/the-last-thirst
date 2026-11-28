using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class InteriorZone : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        private bool _playerInside;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_playerInside || !other.CompareTag(_playerTag)) return;
            _playerInside = true;
            InteriorState.Enter();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_playerInside || !other.CompareTag(_playerTag)) return;
            _playerInside = false;
            InteriorState.Exit();
        }

        private void OnDisable()
        {
            if (!_playerInside) return;
            _playerInside = false;
            InteriorState.Exit();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.35f, 0.8f, 0.55f, 0.2f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
#endif
    }
}
