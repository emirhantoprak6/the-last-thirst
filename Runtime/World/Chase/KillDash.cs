using UnityEngine;

namespace Velum.World.Chase
{
    public struct KillDash
    {
        private Vector3 _position;
        private float _elapsed;
        private float _duration;
        private float _minSpeed;
        private float _telegraph;
        private bool _active;
        private bool _reached;

        public bool Active => _active;
        public bool Reached => _reached;
        public bool Telegraphed => _active && _elapsed >= _telegraph;
        public float Progress => _duration <= 0.0001f ? 1f : Mathf.Clamp01(_elapsed / _duration);
        public Vector3 Position => _position;

        public void Start(Vector3 from, float duration, float minSpeed, float telegraph)
        {
            _position = from;
            _elapsed = 0f;
            _duration = Mathf.Max(0.05f, duration);
            _minSpeed = Mathf.Max(0.1f, minSpeed);
            _telegraph = Mathf.Clamp(telegraph, 0f, _duration);
            _active = true;
            _reached = false;
        }

        public void Tick(Vector3 from, Vector3 target, float dt)
        {
            if (!_active) return;
            _elapsed += Mathf.Max(0f, dt);

            if (_elapsed < _telegraph)
            {
                _position = from;
                return;
            }

            float remaining = _duration - _elapsed;
            float distance = Vector3.Distance(from, target);
            if (remaining <= 0.0001f || distance <= 0.02f)
            {
                _position = target;
                _reached = true;
                _active = false;
                return;
            }

            float speed = Mathf.Max(_minSpeed, distance / remaining);
            Vector3 next = Vector3.MoveTowards(from, target, speed * Mathf.Max(0f, dt));
            _position = next;
            if ((next - target).sqrMagnitude <= 0.0004f)
            {
                _position = target;
                _reached = true;
                _active = false;
            }
        }

        public void TickFixedSpeed(Vector3 from, Vector3 target, float dt, float speed)
        {
            if (!_active) return;
            _elapsed += Mathf.Max(0f, dt);

            if (_elapsed < _telegraph)
            {
                _position = from;
                return;
            }

            if (_elapsed >= _duration)
            {
                _position = from;
                _reached = true;
                _active = false;
                return;
            }

            _position = Vector3.MoveTowards(from, target, Mathf.Max(0f, speed) * Mathf.Max(0f, dt));
            if ((_position - target).sqrMagnitude <= 0.0004f)
            {
                _reached = true;
                _active = false;
            }
        }

        public void Cancel()
        {
            _active = false;
        }
    }
}
