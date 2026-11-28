using System;
using UnityEngine;

namespace Velum.World
{
    [CreateAssetMenu(fileName = "GP_", menuName = "Velum/Gust Pattern")]
    public class GustPattern : ScriptableObject
    {
        [Serializable]
        public struct Beat
        {
            [Tooltip("Sakin süre (s).")] public float calm;
            [Tooltip("Telgraf süresi (s): toz duvarı, otlar yatar, pelerin önceden kıpırdar. Kanon 0.8–1.2.")] public float telegraph;
            [Tooltip("Darbe süresi (s).")] public float gust;
        }

        [SerializeField] private Beat[] _beats = { new Beat { calm = 10f, telegraph = 1f, gust = 3f } };

        public float CycleLength
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < _beats.Length; i++) total += _beats[i].calm + _beats[i].telegraph + _beats[i].gust;
                return Mathf.Max(0.1f, total);
            }
        }

        public Core.WindState.GustPhase Evaluate(float time, out float phaseProgress)
        {
            phaseProgress = 0f;
            if (_beats == null || _beats.Length == 0) return Core.WindState.GustPhase.Calm;
            float t = Mathf.Repeat(time, CycleLength);
            for (int i = 0; i < _beats.Length; i++)
            {
                Beat b = _beats[i];
                if (t < b.calm) { phaseProgress = t / Mathf.Max(0.01f, b.calm); return Core.WindState.GustPhase.Calm; }
                t -= b.calm;
                if (t < b.telegraph) { phaseProgress = t / Mathf.Max(0.01f, b.telegraph); return Core.WindState.GustPhase.Telegraph; }
                t -= b.telegraph;
                if (t < b.gust) { phaseProgress = t / Mathf.Max(0.01f, b.gust); return Core.WindState.GustPhase.Gust; }
                t -= b.gust;
            }
            return Core.WindState.GustPhase.Calm;
        }

        public float ShortestRespite
        {
            get
            {
                float min = float.MaxValue;
                for (int i = 0; i < _beats.Length; i++) min = Mathf.Min(min, _beats[i].calm + _beats[i].telegraph);
                return min == float.MaxValue ? 0f : min;
            }
        }

#if UNITY_EDITOR
        public void EditorSetBeats(Beat[] beats) => _beats = beats;
#endif
    }
}
