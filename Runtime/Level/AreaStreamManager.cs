using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Velum.Level
{
    [Serializable]
    public class AreaStreamEntry
    {
        public string areaId;
        [Tooltip("Build Settings'teki sahne adı (A0X_<Ad>).")]
        public string sceneName;
        [Tooltip("Oyuncu bu kutudayken alan mevcut sayılır.")]
        public Bounds bounds;
    }

    public sealed class AreaStreamManager : MonoBehaviour
    {
        private enum State { Missing, Unloaded, Loading, Loaded, Unloading }

        [Tooltip("Oyuncu kökü. Boşsa Player tag'li obje aranır (yalnız Awake'te).")]
        [SerializeField] private Transform _player;
        [Tooltip("Alanlar rota sırasıyla (A00…A06). Kurucu doldurur.")]
        [SerializeField] private AreaStreamEntry[] _areas = Array.Empty<AreaStreamEntry>();
        [Tooltip("Konum kontrol aralığı (s).")]
        [SerializeField] private float _checkInterval = 0.5f;
        [Tooltip("Mevcut alanın kaç komşusu yüklü kalsın (1 = önceki + sonraki).")]
        [SerializeField] private int _neighborRange = 1;

        private State[] _states;
        private AsyncOperation[] _ops;
        private int _current = -1;
        private float _nextCheck;

        public int CurrentIndex => _current;
        public string CurrentAreaId => _current >= 0 ? _areas[_current].areaId : null;

        private void Awake()
        {
            if (_player == null)
            {
                GameObject tagged = GameObject.FindWithTag("Player");
                if (tagged != null) _player = tagged.transform;
            }

            _states = new State[_areas.Length];
            _ops = new AsyncOperation[_areas.Length];
            for (int i = 0; i < _areas.Length; i++)
            {
                string scene = _areas[i].sceneName;
                if (SceneManager.GetSceneByName(scene).isLoaded) _states[i] = State.Loaded;
                else _states[i] = Application.CanStreamedLevelBeLoaded(scene) ? State.Unloaded : State.Missing;
            }
        }

        private void Start()
        {
            if (_player == null || _areas.Length == 0) { enabled = false; return; }
            _current = Locate(_player.position);
            if (_current < 0) _current = 0;

            if (_states[_current] == State.Unloaded)
            {
                SceneManager.LoadScene(_areas[_current].sceneName, LoadSceneMode.Additive);
                _states[_current] = State.Loaded;
            }
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + _checkInterval;

            for (int i = 0; i < _ops.Length; i++)
            {
                if (_ops[i] == null || !_ops[i].isDone) continue;
                _states[i] = _states[i] == State.Loading ? State.Loaded : State.Unloaded;
                _ops[i] = null;
            }

            int located = Locate(_player.position);
            if (located >= 0) _current = located;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _areas.Length; i++)
            {
                bool wanted = Mathf.Abs(i - _current) <= _neighborRange;
                if (wanted && _states[i] == State.Unloaded)
                {
                    _ops[i] = SceneManager.LoadSceneAsync(_areas[i].sceneName, LoadSceneMode.Additive);
                    _states[i] = _ops[i] != null ? State.Loading : State.Missing;
                }
                else if (!wanted && _states[i] == State.Loaded)
                {
                    _ops[i] = SceneManager.UnloadSceneAsync(_areas[i].sceneName);
                    _states[i] = _ops[i] != null ? State.Unloading : State.Unloaded;
                }
            }
        }

        private int Locate(Vector3 position)
        {
            if (_current >= 0 && _areas[_current].bounds.Contains(position)) return _current;
            for (int i = 0; i < _areas.Length; i++)
                if (_areas[i].bounds.Contains(position)) return i;
            return -1;
        }

#if UNITY_EDITOR
        public void EditorConfigure(Transform player, AreaStreamEntry[] areas)
        {
            _player = player;
            _areas = areas;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.6f);
            for (int i = 0; i < _areas.Length; i++)
                Gizmos.DrawWireCube(_areas[i].bounds.center, _areas[i].bounds.size);
        }
#endif
    }
}
