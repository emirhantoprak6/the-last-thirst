using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class WindShelter : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        private bool _inside;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (_inside || !other.CompareTag(_playerTag)) return;
            _inside = true;
            WindState.EnterShelter();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_inside || !other.CompareTag(_playerTag)) return;
            _inside = false;
            WindState.ExitShelter();
        }

        private void OnDisable()
        {
            if (!_inside) return;
            _inside = false;
            WindState.ExitShelter();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.4f, 0.9f, 0.6f, 0.2f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
#endif
    }
}
