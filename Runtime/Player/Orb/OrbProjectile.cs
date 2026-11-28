using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    [RequireComponent(typeof(OrbVisual))]
    public class OrbProjectile : MonoBehaviour
    {
        private OrbTuning _tuning;
        private OrbVisual _visual;
        private Vector3 _direction = Vector3.forward;
        private float _travelled;
        private bool _alive;
        private int _ignoreLayer;
        private float _fadeTimer;
        private bool _aligning;
        private float _alignElapsed;
        private Vector3 _alignStartDirection;
        private Vector3 _alignTarget;

        public bool InFlight => _alive;

        public void Setup(OrbTuning tuning)
        {
            _tuning = tuning;
            _visual = GetComponent<OrbVisual>();
        }

        public void Launch(Vector3 origin, Vector3 direction, Vector3 aimTarget, Vector3 handDirection, int ignoreLayer)
        {
            transform.position = origin;
            Vector3 aimDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _direction = aimDir;
            _alignTarget = aimTarget;
            _alignElapsed = 0f;
            _aligning = false;

            if (_tuning.launchAlignTime > 0f && handDirection.sqrMagnitude > 0.0001f && Vector3.Dot(handDirection, aimDir) > 0.2f
                && (aimTarget - origin).sqrMagnitude > 1f)
            {
                _alignStartDirection = Vector3.Slerp(aimDir, handDirection, _tuning.launchHandDirInfluence).normalized;
                _direction = _alignStartDirection;
                _aligning = true;
            }
            _ignoreLayer = ignoreLayer;
            _travelled = 0f;
            _alive = true;
            _fadeTimer = 0f;
            gameObject.SetActive(true);
            _visual.SetSize(_tuning.projectileSize);
            _visual.SetLight(_tuning.projectileLightIntensity, _tuning.projectileLightRange);
            _visual.Show();
            _visual.SetTrail(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _tuning == null) return;
            if (!_alive)
            {
                _fadeTimer -= dt;
                if (_fadeTimer <= 0f) gameObject.SetActive(false);
                return;
            }

            OrbTuning t = _tuning;
            Vector3 pos = transform.position;
            float remaining = Mathf.Max(0f, t.maxDistance - _travelled);

            if (_aligning)
            {
                _alignElapsed += dt;
                float k = Mathf.Clamp01(_alignElapsed / t.launchAlignTime);
                k = k * k * (3f - 2f * k);
                Vector3 toTarget = _alignTarget - pos;
                if (toTarget.sqrMagnitude > 0.25f)
                    _direction = Vector3.Slerp(_alignStartDirection, toTarget.normalized, k).normalized;
                if (_alignElapsed >= t.launchAlignTime) _aligning = false;
            }
            else if (OrbTargets.TryAssist(pos, _direction, t.assistAngle, remaining, out Vector3 aim))
            {
                Vector3 want = (aim - pos).normalized;
                _direction = Vector3.RotateTowards(_direction, want, t.assistTurnRate * Mathf.Deg2Rad * dt, 0f);
            }

            float step = t.projectileSpeed * dt;
            int mask = t.blockers & ~(1 << _ignoreLayer);
            bool blocked = Physics.SphereCast(pos, t.projectileRadius, _direction, out RaycastHit hit, step, mask, QueryTriggerInteraction.Ignore);

            if (blocked && OrbTargets.IsEmbeddedIn(hit.collider)) blocked = false;
            Vector3 newPos = blocked ? hit.point : pos + _direction * step;

            if (OrbTargets.TrySegmentHit(pos, newPos, t.projectileRadius, out IOrbTarget hitTarget))
            {
                hitTarget.OnOrbHit(_direction);
                VelumEvents.RaiseCameraJolt(t.hitJolt);
                Impact(newPos);
                return;
            }

            if (blocked)
            {
                Impact(hit.point);
                return;
            }

            transform.position = newPos;
            _travelled += step;
            if (_travelled >= t.maxDistance) Fade();
        }

        private void Impact(Vector3 p)
        {
            _visual.Burst(_tuning.impactBurst);
            VelumEvents.RaiseOrbImpact(p);
            Fade();
        }

        private void Fade()
        {
            _alive = false;
            _visual.Hide();
            _visual.SetTrail(false);
            _fadeTimer = _tuning.trailLifetime;
        }

        public void ForceReturn()
        {
            _alive = false;
            _aligning = false;
            _visual.Hide();
            _visual.SetTrail(false);
            _fadeTimer = 0f;
            gameObject.SetActive(false);
        }
    }
}
