using System.Collections.Generic;
using UnityEngine;

namespace Velum.Core
{
    public static class OrbTargets
    {
        private static readonly List<IOrbTarget> _all = new List<IOrbTarget>(8);

        public static int Count => _all.Count;

        public static IOrbTarget Get(int index) => index >= 0 && index < _all.Count ? _all[index] : null;

        public static void Register(IOrbTarget t)
        {
            if (t == null) return;
            if (!_all.Contains(t)) _all.Add(t);
        }

        public static void Unregister(IOrbTarget t)
        {
            if (t == null) return;
            _all.Remove(t);
        }

        public static bool TryHit(Vector3 position, float radius, out IOrbTarget target)
        {
            target = null;
            float best = float.MaxValue;
            for (int i = 0; i < _all.Count; i++)
            {
                IOrbTarget t = _all[i];
                if (t == null || !t.OrbTargetable) continue;
                float hitR = t.OrbHitRadius + radius;
                float sqr = (t.OrbPosition - position).sqrMagnitude;
                if (sqr > hitR * hitR) continue;
                if (sqr >= best) continue;
                best = sqr;
                target = t;
            }
            return target != null;
        }

        public static bool IsEmbeddedIn(Collider collider)
        {
            if (collider == null) return false;
            if (collider is MeshCollider mesh && !mesh.convex) return false;
            for (int i = 0; i < _all.Count; i++)
            {
                IOrbTarget t = _all[i];
                if (t == null || !t.OrbTargetable) continue;
                Vector3 p = t.OrbPosition;
                if (!collider.bounds.Contains(p)) continue;
                if ((collider.ClosestPoint(p) - p).sqrMagnitude < 0.0001f) return true;
            }
            return false;
        }

        public static bool TrySegmentHit(Vector3 from, Vector3 to, float radius, out IOrbTarget target)
        {
            target = null;
            Vector3 seg = to - from;
            float segSqr = seg.sqrMagnitude;
            float bestT = float.MaxValue;
            for (int i = 0; i < _all.Count; i++)
            {
                IOrbTarget t = _all[i];
                if (t == null || !t.OrbTargetable) continue;
                float u = segSqr > 0.000001f ? Mathf.Clamp01(Vector3.Dot(t.OrbPosition - from, seg) / segSqr) : 0f;
                Vector3 closest = from + seg * u;
                float hitR = t.OrbHitRadius + radius;
                if ((t.OrbPosition - closest).sqrMagnitude > hitR * hitR) continue;
                if (u >= bestT) continue;
                bestT = u;
                target = t;
            }
            return target != null;
        }

        public static bool TryAssist(Vector3 origin, Vector3 direction, float maxAngle, float maxDistance, out Vector3 point)
        {
            point = default;
            if (maxAngle <= 0f || maxDistance <= 0f) return false;
            float bestAngle = maxAngle;
            bool found = false;
            for (int i = 0; i < _all.Count; i++)
            {
                IOrbTarget t = _all[i];
                if (t == null || !t.OrbTargetable) continue;
                Vector3 to = t.OrbPosition - origin;
                float dist = to.magnitude;
                if (dist > maxDistance || dist < 0.001f) continue;
                float angle = Vector3.Angle(direction, to);
                if (angle > bestAngle) continue;
                bestAngle = angle;
                point = t.OrbPosition;
                found = true;
            }
            return found;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _all.Clear();
    }
}
