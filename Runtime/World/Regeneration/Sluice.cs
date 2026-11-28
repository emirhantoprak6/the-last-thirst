using UnityEngine;
using Velum.Core;
using Velum.Interaction;

namespace Velum.World
{
    public class Sluice : MonoBehaviour, IWorldStateListener
    {
        [Tooltip("Savak kolu.")]
        [SerializeField] private MechanismInteractable _lever;
        [Tooltip("Kalkan kapak.")]
        [SerializeField] private TriggeredMover _gate;
        [Tooltip("Kalıcı bayrak (tür: Sluice).")]
        [SerializeField] private WorldFlag _flag;
        [Tooltip("Kapak kalkınca kuru kanaldan kalkan toz (isteğe bağlı).")]
        [SerializeField] private ParticleSystem _dust;

        public WorldFlag Flag => _flag;
        public bool IsOpen => WorldState.IsSet(_flag);

        private void OnEnable()
        {
            if (_lever != null) _lever.OnActivated.AddListener(Open);
        }

        private void OnDisable()
        {
            if (_lever != null) _lever.OnActivated.RemoveListener(Open);
        }

        private void Start()
        {
            if (_lever == null || _gate == null) Debug.LogWarning("[Sluice] Kol ve kapak atanmalı.", this);
            if (WorldState.IsSet(_flag)) ApplyInstant();
        }

        public void Open()
        {
            if (_gate != null) _gate.Play();
            if (_dust != null) _dust.Play();
            WorldState.Set(_flag);
            VelumEvents.RaiseCameraJolt(0.25f);
        }

        public void ApplyInstant()
        {
            if (_lever != null) _lever.MarkUsed();
            if (_gate != null) _gate.SnapToEnd();
        }

#if UNITY_EDITOR
        public void EditorConfigure(MechanismInteractable lever, TriggeredMover gate, WorldFlag flag, ParticleSystem dust)
        {
            _lever = lever;
            _gate = gate;
            _flag = flag;
            _dust = dust;
        }

        public WorldFlag EditorFlag => _flag;
#endif
    }
}
