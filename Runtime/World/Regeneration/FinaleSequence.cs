using UnityEngine;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class FinaleSequence : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Kıyıya varıştan yenilenmenin başlamasına kadar süre (s). TL_Finale gelince onun süresi.")]
        [SerializeField] private float _delay = 3f;
        [Tooltip("Final anındaki kamera darbesi (0–1, Hearth dalgası).")]
        [SerializeField] private float _jolt = 0.2f;

        private float _timer = -1f;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        private void Awake() => enabled = false;

        private void OnTriggerEnter(Collider other)
        {
            if (_timer >= 0f || RegrowthDirector.HasStarted || !other.CompareTag(_playerTag)) return;
            _timer = _delay;
            enabled = true;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            enabled = false;
            VelumEvents.RaiseCameraJolt(_jolt);
            VelumEvents.RaiseRegrowthStarted();
        }
    }
}
