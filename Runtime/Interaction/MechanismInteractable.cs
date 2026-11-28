using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Velum.Interaction
{
    public class MechanismInteractable : MonoBehaviour
    {
        public enum Kind { Button, Lever, Door }

        private static readonly List<MechanismInteractable> _all = new List<MechanismInteractable>();

        public static IReadOnlyList<MechanismInteractable> All => _all;

        [Header("Kurulum")]
        [Tooltip("Mekanizma türü → oynayacak klip (ButtonPush / PullLever / WalkThroughDoor).")]
        [SerializeField] private Kind _kind = Kind.Button;
        [Tooltip("Oyuncunun duracağı nokta. Konum = ayak noktası, mavi ok (Z) mekanizmaya bakar.")]
        [SerializeField] private Transform _standPoint;
        [Tooltip("Sağ elle mi? Kapalıysa sol el klibi (_LH) oynar. Mekanizma karakterin sağındaysa aç.")]
        [SerializeField] private bool _rightHand = true;
        [Tooltip("Klipte elin mekanizmaya değdiği normalize zaman (0–1). OnActivated bu karede çalışır.")]
        [Range(0f, 1f)] [SerializeField] private float _activateNormalizedTime = 0.45f;
        [Tooltip("Bir kez kullanılınca kapanır (taş mekanizma geri dönmez).")]
        [SerializeField] private bool _singleUse = true;
        [Tooltip("Başta kilitli: bir bulmaca çözülünce Unlock() ile açılır (K-20 savak kolları). Kilitliyken etkileşim yok.")]
        [SerializeField] private bool _startsLocked;

        [Header("Etkileşim alanı")]
        [Tooltip("Duruş noktasına en fazla uzaklık (m).")]
        [SerializeField] private float _radius = 1.2f;
        [Tooltip("Oyuncunun mekanizmaya bakış açısı toleransı (°).")]
        [SerializeField] private float _maxFacingAngle = 60f;

        [Header("Olay")]
        [Tooltip("Klibin temas karesinde çağrılır (kapı açılır, köprü iner…).")]
        [SerializeField] private UnityEvent _onActivated = new UnityEvent();

        public Kind Type => _kind;
        public Transform StandPoint => _standPoint;
        public bool RightHand => _rightHand;
        public float ActivateNormalizedTime => _activateNormalizedTime;
        public bool IsUsed { get; private set; }
        public bool IsLocked { get; private set; }
        public UnityEvent OnActivated => _onActivated;

        public bool IsAvailable => enabled && !IsLocked && !(_singleUse && IsUsed);

        private void Awake()
        {
            IsLocked = _startsLocked;
            if (_standPoint == null)
            {
                Debug.LogError("[MechanismInteractable] StandPoint atanmalı.", this);
                enabled = false;
            }
        }

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        public bool CanUseFrom(Vector3 playerPosition, Vector3 playerForward)
        {
            if (!enabled || IsLocked || (_singleUse && IsUsed)) return false;

            Vector3 offset = Vector3.ProjectOnPlane(playerPosition - _standPoint.position, Vector3.up);
            if (offset.sqrMagnitude > _radius * _radius) return false;

            Vector3 facing = Vector3.ProjectOnPlane(_standPoint.forward, Vector3.up);
            return Vector3.Angle(Vector3.ProjectOnPlane(playerForward, Vector3.up), facing) <= _maxFacingAngle;
        }

        public void Unlock() => IsLocked = false;

        public void MarkUsed()
        {
            IsLocked = false;
            if (_singleUse) IsUsed = true;
        }

        public void Activate()
        {
            if (_singleUse && IsUsed) return;
            IsUsed = true;
            _onActivated.Invoke();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_standPoint == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_standPoint.position, _radius);
            Gizmos.DrawLine(_standPoint.position, _standPoint.position + _standPoint.forward * 0.6f);
        }
#endif
    }
}
