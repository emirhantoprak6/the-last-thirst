using UnityEngine;

namespace Velum.JarHarness
{
    public static class SpringMath
    {
        private const float MaxSubStep = 1f / 240f;

        public struct FloatSpring
        {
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

        public struct Vector3Spring
        {
            public Vector3 Value;
            public Vector3 Velocity;

            public void Step(Vector3 target, float frequency, float damping, float dt)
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

            public void Kick(Vector3 impulse, float frequency, float damping)
            {
                float omega = 2f * Mathf.PI * frequency;
                float ratio = PeakRatio(damping);
                if (ratio <= 0f) return;
                Velocity += impulse * (omega / ratio);
            }

            private static float PeakRatio(float damping)
            {
                if (damping >= 0.999f) return 1f / (float)System.Math.E;
                float s = Mathf.Sqrt(1f - damping * damping);
                return Mathf.Exp(-damping * Mathf.Atan2(s, damping) / s);
            }

            public void Reset()
            {
                Value = Vector3.zero;
                Velocity = Vector3.zero;
            }
        }

        public struct QuaternionSpring
        {
            public Quaternion Value;
            public Vector3 AngularVelocity;

            public void Step(Quaternion target, float frequency, float damping, float dt)
            {
                if (dt <= 0f) return;
                float omega = 2f * Mathf.PI * frequency;
                int steps = Mathf.Max(1, Mathf.CeilToInt(dt / MaxSubStep));
                float h = dt / steps;
                float decay = Mathf.Exp(-2f * damping * omega * h);

                for (int i = 0; i < steps; i++)
                {
                    Quaternion diff = Quaternion.Inverse(Value) * target;
                    diff.ToAngleAxis(out float angle, out Vector3 axis);
                    if (angle > 180f) angle -= 360f;
                    if (Mathf.Abs(angle) < 0.0001f)
                    {
                        axis = Vector3.zero;
                        angle = 0f;
                    }
                    else
                    {
                        axis.Normalize();
                    }

                    Vector3 torque = axis * (angle * Mathf.Deg2Rad) * omega * omega;
                    AngularVelocity = (AngularVelocity + torque * h) * decay;
                    Value = Quaternion.AngleAxis(AngularVelocity.magnitude * Mathf.Rad2Deg * h,
                        AngularVelocity.sqrMagnitude < 1e-12f ? Vector3.up : AngularVelocity.normalized) * Value;
                    Value.Normalize();
                }
            }

            public void Reset()
            {
                Value = Quaternion.identity;
                AngularVelocity = Vector3.zero;
            }
        }
    }
}
