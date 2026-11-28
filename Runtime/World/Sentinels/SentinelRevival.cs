using UnityEngine;
using Velum.Core;

namespace Velum.World.Sentinels
{
    public class SentinelRevival : MonoBehaviour
    {
        [Tooltip("Oyuncunun 'aynı yerde' sayılması için bu yarıçap (m) içinde kalması gerekir.")]
        [SerializeField, Min(1f)] private float _campRadius = 8f;
        [Tooltip("Dirilme için aynı yerde kalınması gereken süre (sn).")]
        [SerializeField, Min(5f)] private float _campTime = 60f;
        [Tooltip("Dirilecek dumanın başlangıç noktası oyuncuya en az bu kadar (m) uzakta olmalı.")]
        [SerializeField, Min(1f)] private float _reviveMinDistance = 15f;
        [Tooltip("Dirilecek dumanın başlangıç noktası oyuncuya en çok bu kadar (m) uzakta olmalı.")]
        [SerializeField, Min(1f)] private float _reviveMaxDistance = 45f;
        [Tooltip("Bir dirilmeden sonra yeni dirilme için beklenecek süre (sn).")]
        [SerializeField, Min(0f)] private float _reviveCooldown = 60f;

        private const float CheckInterval = 0.5f;

        private Vector3 _center;
        private bool _hasCenter;
        private float _campTimer;
        private float _cooldown;
        private float _tick;

        private void OnEnable() => VelumEvents.PlayerRespawned += OnPlayerRespawned;

        private void OnDisable() => VelumEvents.PlayerRespawned -= OnPlayerRespawned;

        private void OnPlayerRespawned()
        {
            _hasCenter = false;
            _campTimer = 0f;
            _cooldown = 0f;
            _tick = 0f;
        }

        private void Update()
        {
            if (GamePause.IsPaused || !SentinelDirector.Active || !PlayerLocator.Exists) return;

            _tick += Time.deltaTime;
            if (_tick < CheckInterval) return;
            float step = _tick;
            _tick = 0f;

            if (_cooldown > 0f) _cooldown = Mathf.Max(0f, _cooldown - step);

            Vector3 player = PlayerLocator.Position;
            if (!_hasCenter || (player - _center).sqrMagnitude > _campRadius * _campRadius)
            {
                _center = player;
                _hasCenter = true;
                _campTimer = 0f;
                return;
            }

            _campTimer += step;
            if (_campTimer < _campTime || _cooldown > 0f) return;

            SentinelBrain target = FindNearestDead(player);
            if (target == null) return;
            _campTimer = 0f;
            _cooldown = _reviveCooldown;
            target.Revive();
        }

        private SentinelBrain FindNearestDead(Vector3 player)
        {
            float minSqr = _reviveMinDistance * _reviveMinDistance;
            float maxSqr = _reviveMaxDistance * _reviveMaxDistance;
            SentinelBrain best = null;
            float bestSqr = float.MaxValue;
            int count = SentinelDirector.Count;
            for (int i = 0; i < count; i++)
            {
                SentinelBrain brain = SentinelDirector.Brain(i);
                if (brain == null || !brain.IsDead) continue;
                float sqr = (brain.StartPosition - player).sqrMagnitude;
                if (sqr < minSqr || sqr > maxSqr || sqr >= bestSqr) continue;
                best = brain;
                bestSqr = sqr;
            }
            return best;
        }
    }
}
