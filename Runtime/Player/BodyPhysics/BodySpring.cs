using UnityEngine;

namespace Velum.Player
{
    public struct BodySpring
    {
        private const float MaxSubStep = 1f / 240f;

        public float Value;
        public float Velocity;

        public void Step(float target, float frequency, float damping, float dt)
        {
            if (dt <= 0f) return;
            float omega = 2f * Mathf.PI * frequency;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / MaxSubStep));
            float h = dt / steps;
            float decay = Mathf.Exp(-2f * damping * omega * h);
            for (int i = 0; i < steps; i++)
            {
                Velocity = (Velocity + omega * omega * (target - Value) * h) * decay;
                Value += Velocity * h;
            }
        }

        public void Kick(float peak, float frequency, float damping)
        {
            float omega = 2f * Mathf.PI * frequency;
            Velocity += peak * omega / PeakRatio(damping);
        }

        private static float PeakRatio(float damping)
        {
            if (damping >= 0.999f) return 1f / (float)System.Math.E;
            float s = Mathf.Sqrt(1f - damping * damping);
            return Mathf.Exp(-damping * Mathf.Atan2(s, damping) / s);
        }

        public void Clamp(float min, float max)
        {
            if (Value < min) { Value = min; if (Velocity < 0f) Velocity = 0f; }
            else if (Value > max) { Value = max; if (Velocity > 0f) Velocity = 0f; }
        }

        public void Reset()
        {
            Value = 0f;
            Velocity = 0f;
        }
    }
}
