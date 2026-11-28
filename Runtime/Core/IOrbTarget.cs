using UnityEngine;

namespace Velum.Core
{
    public interface IOrbTarget
    {
        bool OrbTargetable { get; }

        Vector3 OrbPosition { get; }

        float OrbHitRadius { get; }

        void OnOrbHit(Vector3 direction);
    }
}
