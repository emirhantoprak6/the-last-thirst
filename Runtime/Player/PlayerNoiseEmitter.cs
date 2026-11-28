using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerNoiseEmitter : MonoBehaviour
    {
        private PlayerController _controller;
        private float _runTimer;
        private bool _wasGrounded = true;
        private float _lastVerticalVelocity;

        private void Awake() => _controller = GetComponent<PlayerController>();

        private void OnDisable() => StealthState.SetCrouched(false);

        private void Update()
        {
            StealthState.SetCrouched(_controller.CurrentState == _controller.CrouchStateInstance);

            var noise = RegenerationSettings.Active.noise;
            PlayerMotor motor = _controller.Motor;
            if (motor == null) return;

            bool grounded = motor.IsGrounded;
            if (grounded && !_wasGrounded && -_lastVerticalVelocity >= noise.hardLandSpeed)
                VelumEvents.RaiseNoise(transform.position, noise.hardLandRadius);
            _wasGrounded = grounded;
            if (!grounded) _lastVerticalVelocity = motor.VerticalVelocity;

            bool running = grounded
                && _controller.CurrentState == _controller.GroundedStateInstance
                && _controller.CurrentHorizontalSpeed >= _controller.Tuning.runSpeed * 0.85f;
            if (!running)
            {
                _runTimer = 0f;
                return;
            }
            _runTimer -= Time.deltaTime;
            if (_runTimer > 0f) return;
            _runTimer = noise.runInterval;
            VelumEvents.RaiseNoise(transform.position, noise.runRadius);
        }
    }
}
