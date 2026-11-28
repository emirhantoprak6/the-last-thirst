using UnityEngine;
using UnityEngine.SceneManagement;
using Velum.Core;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class JourneyEnd : MonoBehaviour
    {
        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Tarhta beliren filiz (başta gizli).")]
        [SerializeField] private GameObject _plantedSprout;
        [Tooltip("Varıştan kararmaya kadar süre (s): oyuncu dikilen filize bakar.")]
        [SerializeField] private float _lingerTime = 4f;
        [Tooltip("Kararma süresi (s).")]
        [SerializeField] private float _fadeTime = 4f;
        [Tooltip("Kararmış ekranda bekleme (s), sonra baştan.")]
        [SerializeField] private float _holdTime = 3f;

        private enum Phase { Waiting, Linger, Fading, Holding }
        private Phase _phase;
        private float _timer;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        private void Awake()
        {
            if (_plantedSprout != null) _plantedSprout.SetActive(false);
            enabled = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_phase != Phase.Waiting || !RegrowthDirector.HasStarted || !other.CompareTag(_playerTag)) return;
            if (_plantedSprout != null) _plantedSprout.SetActive(true);
            _phase = Phase.Linger;
            _timer = _lingerTime;
            enabled = true;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            switch (_phase)
            {
                case Phase.Linger:
                    _phase = Phase.Fading;
                    VelumEvents.RaiseJourneyEnded();
                    ScreenFader fader = ScreenFader.Instance;
                    if (fader != null) fader.StartFade(1f, _fadeTime, null);
                    _timer = _fadeTime;
                    break;
                case Phase.Fading:
                    _phase = Phase.Holding;
                    RegenerationBootstrap.DeleteSave();
                    WorldState.Clear();
                    _timer = _holdTime;
                    break;
                case Phase.Holding:
                    enabled = false;
                    int index = SceneManager.GetActiveScene().buildIndex;
                    if (index >= 0) SceneManager.LoadScene(index);
                    else Debug.Log("[JourneyEnd] Yolculuk bitti. Sahne Build Settings listesinde olmadığı için baştan yüklenmedi.", this);
                    break;
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(GameObject sprout) => _plantedSprout = sprout;
#endif
    }
}
