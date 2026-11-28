using UnityEngine;

namespace Velum.Core
{
    public static class HitStop
    {
        private static Runner _runner;

        public static void Play(float realSeconds, float timeScale)
        {
            if (realSeconds <= 0f) return;
            if (GamePause.IsPaused || Time.timeScale == 0f) return;
            if (_runner == null)
            {
                var go = new GameObject("HitStop");
                go.hideFlags = HideFlags.HideInHierarchy;
                Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<Runner>();
            }
            _runner.Enqueue(realSeconds, timeScale);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _runner = null;

        private static float RestingScale => GamePause.IsPaused ? 0f : GamePause.NormalTimeScale;

        private sealed class Runner : MonoBehaviour
        {
            private float _remaining;
            private float _scale = 1f;

            public void Enqueue(float realSeconds, float timeScale)
            {
                _remaining = Mathf.Max(_remaining, realSeconds);
                _scale = Mathf.Min(_remaining <= 0f ? 1f : _scale, timeScale);
                Time.timeScale = _scale;
            }

            private void Update()
            {
                if (_remaining <= 0f) return;
                if (GamePause.IsPaused) return;
                _remaining -= Time.unscaledDeltaTime;
                if (_remaining <= 0f)
                {
                    _remaining = 0f;
                    _scale = 1f;
                    Time.timeScale = RestingScale;
                }
                else
                {
                    Time.timeScale = _scale;
                }
            }

            private void OnDisable() => Time.timeScale = RestingScale;

            private void OnDestroy() => Time.timeScale = RestingScale;
        }
    }
}
