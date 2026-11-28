using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class HearthHintZone : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        private bool _used;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (_used || !RegenerationSettings.Active.hearthEnabled || !other.CompareTag(_playerTag)) return;
            _used = true;
            VelumEvents.RaiseHearthHint();
        }
    }
}
