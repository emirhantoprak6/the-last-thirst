using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class KillVolume : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;
            OlumNedeni.Ayarla(OlumKaynagi.Dusme);
            VelumEvents.RaiseKillVolumeEntered();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.8f, 0.2f, 0.2f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
#endif
    }
}
