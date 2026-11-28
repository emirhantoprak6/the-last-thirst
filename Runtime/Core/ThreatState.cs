using UnityEngine;

namespace Velum.Core
{
    public static class ThreatState
    {
        public const float SuspicionLevel = 0.3f;

        private static int _frame = -10;
        private static float _currentMax;
        private static float _previousMax;
        private static int _chaserFrame = -10;
        private static float _currentChaser = float.PositiveInfinity;
        private static float _previousChaser = float.PositiveInfinity;

        public static float NearestChaserDistance
        {
            get
            {
                int now = Time.frameCount;
                if (_chaserFrame == now) return Mathf.Min(_previousChaser, _currentChaser);
                return _chaserFrame == now - 1 ? _currentChaser : float.PositiveInfinity;
            }
        }

        public static void ReportChaser(float distance)
        {
            int now = Time.frameCount;
            if (_chaserFrame != now)
            {
                _previousChaser = _chaserFrame == now - 1 ? _currentChaser : float.PositiveInfinity;
                _currentChaser = float.PositiveInfinity;
                _chaserFrame = now;
            }
            if (distance < _currentChaser) _currentChaser = distance;
        }

        public static float Level
        {
            get
            {
                int now = Time.frameCount;
                if (_frame == now) return Mathf.Max(_previousMax, _currentMax);
                return _frame == now - 1 ? _currentMax : 0f;
            }
        }

        public static void Report(float awareness)
        {
            int now = Time.frameCount;
            if (_frame != now)
            {
                _previousMax = _frame == now - 1 ? _currentMax : 0f;
                _currentMax = 0f;
                _frame = now;
            }
            if (awareness > _currentMax) _currentMax = awareness;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _frame = -10;
            _currentMax = 0f;
            _previousMax = 0f;
            _chaserFrame = -10;
            _currentChaser = float.PositiveInfinity;
            _previousChaser = float.PositiveInfinity;
        }
    }
}
