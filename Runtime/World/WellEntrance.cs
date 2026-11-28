using System;
using UnityEngine;
using Velum.Core;
using Velum.Player;

namespace Velum.World
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(BoxCollider))]
    public class WellEntrance : MonoBehaviour
    {
        private enum Phase { Idle, Falling, FadingOut, Holding, FadingIn }

        private const float TerminalFallSpeed = 30f;

        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        [Tooltip("Oyuncunun içinden geçeceği kuyu collider'ları (kuyu ağzı kapağı, iç duvar, taban). Düşüş sırasında çarpışma kapanır, varışta geri açılır.")]
        [SerializeField] private Collider[] _wellColliders;

        [Tooltip("Dağın içindeki varış noktası. Konum = ayakların bastığı yer, mavi ok (Z) = bakış yönü.")]
        [SerializeField] private Transform _destination;

        [Tooltip("Tetiklendikten sonra kararma başlamadan önce serbest düşme süresi (s).")]
        [SerializeField] private float _fallTime = 0.9f;

        [Tooltip("Kararma süresi (s). Düşüş kararırken de sürer.")]
        [SerializeField] private float _fadeOutTime = 0.6f;

        [Tooltip("Tam karanlıkta bekleme (s).")]
        [SerializeField] private float _holdTime = 0.3f;

        [Tooltip("Varış noktasında açılma süresi (s).")]
        [SerializeField] private float _fadeInTime = 0.8f;

        public static event Action Descended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Descended = null;

        private Phase _phase;
        private float _timer;
        private float _fallSpeed;
        private PlayerController _player;
        private CharacterController _playerBody;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnDisable()
        {
            if (_phase == Phase.Idle) return;
            SetWellCollision(false);
            _phase = Phase.Idle;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_phase != Phase.Idle || _destination == null) return;
            if (!other.CompareTag(_playerTag)) return;

            _player = other.GetComponentInParent<PlayerController>();
            if (_player == null) return;
            _playerBody = _player.GetComponent<CharacterController>();

            SetWellCollision(true);
            _player.ChangeState(_player.CinematicLockStateInstance);
            _player.AnimBridge.CrossFade(PlayerAnimatorBridge.StateFall, 0.15f);
            _fallSpeed = 0f;
            _timer = _fallTime;
            _phase = Phase.Falling;
            Descended?.Invoke();
        }

        private void Update()
        {
            switch (_phase)
            {
                case Phase.Falling:
                    TickFall();
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) BeginFadeOut();
                    break;
                case Phase.FadingOut:
                    TickFall();
                    break;
                case Phase.Holding:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) Arrive();
                    break;
            }
        }

        private void TickFall()
        {
            float dt = Time.deltaTime;
            _fallSpeed = Mathf.Max(_fallSpeed + _player.Tuning.gravity * dt, -TerminalFallSpeed);
            _player.Motor.MoveCollide(Vector3.up * (_fallSpeed * dt));

            _player.AnimBridge.SetGrounded(false);
            _player.AnimBridge.SetVerticalVelocity(_fallSpeed);
        }

        private void BeginFadeOut()
        {
            _phase = Phase.FadingOut;
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) fader.StartFade(1f, _fadeOutTime, BeginHold);
            else BeginHold();
        }

        private void BeginHold()
        {
            _timer = _holdTime;
            _phase = Phase.Holding;
        }

        private void Arrive()
        {
            SetWellCollision(false);
            Quaternion rotation = Quaternion.Euler(0f, _destination.eulerAngles.y, 0f);
            _player.Respawn(_destination.position, rotation);

            VelumEvents.RaiseCheckpointReached(_destination.position, rotation);

            _phase = Phase.FadingIn;
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) fader.StartFade(0f, _fadeInTime, Finish);
            else Finish();
        }

        private void Finish()
        {
            _phase = Phase.Idle;
            _player.ChangeState(_player.GroundedStateInstance);
            _player.GroundedStateInstance.ClearMomentum();
        }

        private void SetWellCollision(bool ignore)
        {
            if (_playerBody == null || _wellColliders == null) return;
            for (int i = 0; i < _wellColliders.Length; i++)
            {
                Collider col = _wellColliders[i];
                if (col != null) Physics.IgnoreCollision(_playerBody, col, ignore);
            }
        }

#if UNITY_EDITOR

        public void EditorSetup(Collider[] wellColliders, Transform destination)
        {
            _wellColliders = wellColliders;
            _destination = destination;
        }

        private void OnDrawGizmos()
        {
            if (_destination == null) return;
            Gizmos.color = new Color(0.9f, 0.7f, 0.2f, 0.9f);
            Gizmos.DrawLine(transform.position, _destination.position);
            Gizmos.DrawWireSphere(_destination.position + Vector3.up * 0.9f, 0.4f);
            Gizmos.DrawLine(_destination.position, _destination.position + _destination.forward);
        }
#endif
    }
}
