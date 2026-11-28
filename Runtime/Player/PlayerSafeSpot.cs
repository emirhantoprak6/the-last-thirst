using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerSafeSpot : MonoBehaviour
    {
        [Tooltip("Tutulan güvenli nokta sayısı.")]
        [SerializeField] private int _capacity = 6;

        [Tooltip("Yeni nokta bir öncekinden en az bu kadar uzakta olmalı (m).")]
        [SerializeField] private float _minSpacing = 2f;

        [Tooltip("Nokta sayılması için kesintisiz yerde kalma süresi (s).")]
        [SerializeField] private float _groundedTime = 0.5f;

        [Tooltip("Zemin normalinin en küçük y bileşeni. 0.8 ≈ 37° eğim.")]
        [SerializeField] private float _minNormalY = 0.8f;

        [Tooltip("Bu yatay hızın (m/s) üstünde nokta alınmaz.")]
        [SerializeField] private float _maxSpeed = 6f;

        [Tooltip("Zemin normali için ayaktan aşağı ışın uzunluğu (m).")]
        [SerializeField] private float _probeDistance = 0.6f;

        private const float ProbeLift = 0.3f;

        private PlayerController _controller;
        private Vector3[] _positions;
        private Quaternion[] _rotations;
        private int _count;
        private int _newest = -1;
        private float _safeFor;
        private int _groundMask;

        public int Count => _count;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _capacity = Mathf.Max(2, _capacity);
            _positions = new Vector3[_capacity];
            _rotations = new Quaternion[_capacity];
            _groundMask = ~LayerMask.GetMask("Player", "Ignore Raycast");
        }

        private void Update()
        {
            if (!IsSafeNow())
            {
                _safeFor = 0f;
                return;
            }

            _safeFor += Time.deltaTime;
            if (_safeFor < _groundedTime) return;

            Vector3 position = transform.position;
            if (_count > 0 && (position - _positions[_newest]).sqrMagnitude < _minSpacing * _minSpacing) return;
            if (!Physics.Raycast(position + Vector3.up * ProbeLift, Vector3.down, out RaycastHit hit, ProbeLift + _probeDistance,
                    _groundMask, QueryTriggerInteraction.Ignore)) return;
            if (hit.normal.y < _minNormalY) return;

            _newest = (_newest + 1) % _capacity;
            _positions[_newest] = position;
            _rotations[_newest] = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (_count < _capacity) _count++;
        }

        private bool IsSafeNow()
        {
            if (_controller.CurrentState != _controller.GroundedStateInstance) return false;
            PlayerMotor motor = _controller.Motor;
            if (!motor.IsGrounded || motor.IsPerched) return false;
            if (motor.HorizontalSpeed > _maxSpeed) return false;
            return !ChaseState.AnyActive;
        }

        public bool TryGetRescueSpot(out Vector3 position, out Quaternion rotation)
        {
            if (_count < 2)
            {
                position = default;
                rotation = Quaternion.identity;
                return false;
            }
            int previous = (_newest - 1 + _capacity) % _capacity;
            position = _positions[previous];
            rotation = _rotations[previous];
            return true;
        }

        public void DropNewest()
        {
            if (_count == 0) return;
            _newest = (_newest - 1 + _capacity) % _capacity;
            _count--;
            _safeFor = 0f;
        }
    }
}
