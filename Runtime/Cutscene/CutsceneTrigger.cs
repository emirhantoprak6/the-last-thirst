using UnityEngine;
using Velum.Core;

namespace Velum.Cutscene
{
    [RequireComponent(typeof(BoxCollider))]
    public class CutsceneTrigger : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Oynatılacak cutscene.")]
        [SerializeField] private VideoCutscenePlayer _cutscene;
        [Tooltip("Yalnız bu dünya bayrağı set edildiyse tetiklenir (boşsa koşulsuz).")]
        [SerializeField] private WorldFlag _requiredFlag;
        [Tooltip("Bir kez tetiklensin.")]
        [SerializeField] private bool _once = true;

        private bool _used;

        private void Reset()
        {
            var c = GetComponent<BoxCollider>();
            if (c != null) c.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_used && _once) return;
            if (!other.CompareTag(_playerTag)) return;
            if (_requiredFlag != null && !WorldState.IsSet(_requiredFlag)) return;
            if (_cutscene == null) return;
            _used = true;
            _cutscene.Play();
            if (_once) enabled = false;
        }

#if UNITY_EDITOR
        public void EditorConfigure(VideoCutscenePlayer cp, WorldFlag flag, bool once)
        {
            _cutscene = cp;
            _requiredFlag = flag;
            _once = once;
        }
#endif
    }
}
