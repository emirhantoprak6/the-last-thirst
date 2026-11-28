using UnityEngine;
using Velum.Core;
using Velum.Interaction;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerSenseReporter : MonoBehaviour
    {
        [Tooltip("Koşu sayılan hız: koşu hızının bu oranı ve üstü. Algı, koşan oyuncuyu daha çabuk fark eder.")]
        [SerializeField, Range(0.5f, 1f)] private float _runFraction = 0.8f;
        [Tooltip("Depar sayılan hız: depar hızının bu oranı ve üstü.")]
        [SerializeField, Range(0.5f, 1f)] private float _sprintFraction = 0.9f;
        [Tooltip("Kemik bulunamazsa ayaktaki baş / göğüs / kalça yüksekliği (m).")]
        [SerializeField] private Vector3 _standingHeights = new Vector3(1.6f, 1.1f, 0.6f);
        [Tooltip("Kemik bulunamazsa çömelikteki baş / göğüs / kalça yüksekliği (m).")]
        [SerializeField] private Vector3 _crouchedHeights = new Vector3(1.0f, 0.7f, 0.4f);

        private PlayerController _controller;
        private Transform _head, _chest, _hips;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureOnPlayer()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null && player.GetComponent<PlayerSenseReporter>() == null)
                player.gameObject.AddComponent<PlayerSenseReporter>();
        }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            var animator = GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                _head = animator.GetBoneTransform(HumanBodyBones.Head);
                _chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (_chest == null) _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            }
        }

        private void OnDisable()
        {
            PlayerSense.Write(0f, Vector3.zero, PlayerStance.Standing, false, false, false, false, false,
                transform.position, transform.position, transform.position, transform.position);
            PlayerSense.PushHidden = false;
            PlayerSense.OrbAiming = false;
            PlayerSense.WriteHearthRadius(0f);
            _hasLastPosition = false;
        }

        private void LateUpdate()
        {
            PlayerTuning tuning = _controller.Tuning;
            if (tuning == null) return;

            Vector3 position = transform.position;
            float dt = Time.deltaTime;
            Vector3 velocity = Vector3.zero;
            if (_hasLastPosition && dt > 0.0001f)
            {
                velocity = (position - _lastPosition) / dt;
                velocity.y = 0f;
            }
            _lastPosition = position;
            _hasLastPosition = true;

            float speed = _controller.CurrentHorizontalSpeed;
            PlayerState state = _controller.CurrentState;
            PlayerStance stance = StanceOf(state);
            Vector3 heights = stance == PlayerStance.Crouched ? _crouchedHeights : _standingHeights;

            bool pushHidden = state == _controller.PushStateInstance && _controller.PushStateInstance.Block != null && _controller.PushStateInstance.Block.ItilirkenGizler;

            PlayerSense.Gliding = state == _controller.GlideStateInstance;
            PlayerSense.PushHidden = pushHidden;
            PlayerSense.OrbAiming = _controller.Orb != null && _controller.OrbCastStateInstance != null
                && _controller.OrbCastStateInstance.IsAiming && _controller.Orb.HasSpark;
            PlayerSense.WriteHearthRadius(HearthState.Radius);
            PlayerSense.Write(
                speed,
                velocity,
                stance,
                speed >= tuning.runSpeed * _runFraction,
                speed >= tuning.sprintSpeed * _sprintFraction,
                HearthState.Radius > 0.01f,
                HideZone.ContainsFeet(position),
                pushHidden || HideZone.HidesAt(position, stance == PlayerStance.Crouched),
                position,
                _head != null ? _head.position : position + Vector3.up * heights.x,
                _chest != null ? _chest.position : position + Vector3.up * heights.y,
                _hips != null ? _hips.position : position + Vector3.up * heights.z);
        }

        private PlayerStance StanceOf(PlayerState state)
        {
            if (state == _controller.CrouchStateInstance) return PlayerStance.Crouched;
            if (state == _controller.AirborneStateInstance || state == _controller.GlideStateInstance) return PlayerStance.Airborne;
            if (state == _controller.LedgeHangStateInstance) return PlayerStance.Hanging;
            return PlayerStance.Standing;
        }
    }
}
