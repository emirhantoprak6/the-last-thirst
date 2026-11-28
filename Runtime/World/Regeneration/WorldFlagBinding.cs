using UnityEngine;
using Velum.Core;
using Velum.Interaction;

namespace Velum.World
{
    public class WorldFlagBinding : MonoBehaviour, IWorldStateListener
    {
        [Tooltip("Kalıcı bayrak.")]
        [SerializeField] private WorldFlag _flag;
        [Tooltip("Yüklemede son pozuna atlayacak hareketliler (kapı, köprü, düşen blok).")]
        [SerializeField] private TriggeredMover[] _movers = new TriggeredMover[0];
        [Tooltip("Yüklemede yerine oturmuş sayılacak tek hedefli bloklar.")]
        [SerializeField] private PushableBlock[] _blocks = new PushableBlock[0];
        [Tooltip("Yüklemede kullanılmış sayılacak mekanizmalar.")]
        [SerializeField] private MechanismInteractable[] _mechanisms = new MechanismInteractable[0];
        [Tooltip("Yüklemede vurulmuş sayılacak fırlatma hedefleri.")]
        [SerializeField] private ThrowTarget[] _throwTargets = new ThrowTarget[0];
        [Tooltip("Bayrak konunca gizlenecek objeler.")]
        [SerializeField] private GameObject[] _hideWhenSet = new GameObject[0];

        private bool _applied;

        public WorldFlag Flag => _flag;

        private void Start()
        {
            if (WorldState.IsSet(_flag)) ApplyInstant();
        }

        public void Set() => WorldState.Set(_flag);

        public void ApplyInstant()
        {
            if (_applied) return;
            _applied = true;
            for (int i = 0; i < _blocks.Length; i++) if (_blocks[i] != null) _blocks[i].ApplySolvedInstant();
            for (int i = 0; i < _movers.Length; i++) if (_movers[i] != null) _movers[i].SnapToEnd();
            for (int i = 0; i < _mechanisms.Length; i++) if (_mechanisms[i] != null) _mechanisms[i].MarkUsed();
            for (int i = 0; i < _throwTargets.Length; i++) if (_throwTargets[i] != null) _throwTargets[i].MarkHit();
            for (int i = 0; i < _hideWhenSet.Length; i++) if (_hideWhenSet[i] != null) _hideWhenSet[i].SetActive(false);
        }

#if UNITY_EDITOR
        public void EditorConfigure(WorldFlag flag, TriggeredMover[] movers, PushableBlock[] blocks, MechanismInteractable[] mechanisms, ThrowTarget[] targets, GameObject[] hide)
        {
            _flag = flag;
            _movers = movers ?? new TriggeredMover[0];
            _blocks = blocks ?? new PushableBlock[0];
            _mechanisms = mechanisms ?? new MechanismInteractable[0];
            _throwTargets = targets ?? new ThrowTarget[0];
            _hideWhenSet = hide ?? new GameObject[0];
        }
#endif
    }
}
