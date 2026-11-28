using UnityEngine;
using Velum.Core;

namespace Velum.Cutscene
{
    public class CutsceneOnEvent : MonoBehaviour
    {
        public enum TriggerEvent { SmokeMasterDefeated, JourneyEnded, CheckpointIdReached }

        [Tooltip("Dinlenecek olay.")]
        [SerializeField] private TriggerEvent _event = TriggerEvent.SmokeMasterDefeated;
        [Tooltip("Oynatılacak cutscene.")]
        [SerializeField] private VideoCutscenePlayer _cutscene;
        [Tooltip("CheckpointIdReached için hedef SaveId (0 = herhangi).")]
        [SerializeField] private int _checkpointId;
        [Tooltip("Yalnız bu noktaya yakın olaylarda oynat (boss arenası ayrımı). Boşsa eski davranış.")]
        [SerializeField] private Transform _onlyNear;
        [Tooltip("Yakınlık yarıçapı (m).")]
        [SerializeField, Min(0.1f)] private float _radius = 8f;
        private void OnEnable()
        {
            switch (_event)
            {
                case TriggerEvent.SmokeMasterDefeated: VelumEvents.SmokeMasterDefeated += OnDefeated; break;
                case TriggerEvent.JourneyEnded: VelumEvents.JourneyEnded += OnJourneyEnded; break;
                case TriggerEvent.CheckpointIdReached: VelumEvents.CheckpointIdReached += OnCheckpoint; break;
            }
        }

        private void OnDisable()
        {
            switch (_event)
            {
                case TriggerEvent.SmokeMasterDefeated: VelumEvents.SmokeMasterDefeated -= OnDefeated; break;
                case TriggerEvent.JourneyEnded: VelumEvents.JourneyEnded -= OnJourneyEnded; break;
                case TriggerEvent.CheckpointIdReached: VelumEvents.CheckpointIdReached -= OnCheckpoint; break;
            }
        }

        private void OnDefeated(Vector3 pos)
        {
            if (_cutscene == null) return;
            if (_onlyNear != null && Vector3.Distance(pos, _onlyNear.position) > _radius) return;
            _cutscene.Play();
        }
        private void OnJourneyEnded() { if (_cutscene != null) _cutscene.Play(); }
        private void OnCheckpoint(int id) { if (_checkpointId == 0 || id == _checkpointId) if (_cutscene != null) _cutscene.Play(); }
    }
}
