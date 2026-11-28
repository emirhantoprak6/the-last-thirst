using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Velum.Interaction
{
    public class ThrowTarget : MonoBehaviour
    {
        private static readonly List<ThrowTarget> _all = new List<ThrowTarget>();

        [Tooltip("Bir kez vurulunca kapanır.")]
        [SerializeField] private bool _singleUse = true;
        [Tooltip("Taşın içine süzüleceği nokta (hazne/sepet ortası). Boşsa yakalama kapalı, sadece doğrudan çarpma tetikler.")]
        [SerializeField] private Transform _catchPoint;
        [Tooltip("Uçan taş yakalama noktasına bu mesafeden (m) yakın geçerse hazneye süzülür.")]
        [SerializeField] private float _catchRadius = 2.5f;
        [Tooltip("Tetiklemek için gereken isabet sayısı (K-20 P-07: sepete 3 taş). 1 = ilk isabette.")]
        [Min(1)] [SerializeField] private int _hitsRequired = 1;
        [Tooltip("Taş vurduğunda / hazneye düştüğünde çağrılır (ağırlık düşer, köprü iner…).")]
        [SerializeField] private UnityEvent _onHit = new UnityEvent();

        public bool IsHit { get; private set; }
        public int HitCount { get; private set; }
        public UnityEvent OnHit => _onHit;
        public Vector3 CatchPoint => _catchPoint != null ? _catchPoint.position : transform.position;

        private bool CanCatch => _catchPoint != null && !(_singleUse && IsHit);

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        public static ThrowTarget FindCatcher(Vector3 position)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                ThrowTarget t = _all[i];
                if (!t.CanCatch) continue;
                if ((t._catchPoint.position - position).sqrMagnitude <= t._catchRadius * t._catchRadius) return t;
            }
            return null;
        }

        public void Hit()
        {
            if (_singleUse && IsHit) return;
            HitCount++;
            if (HitCount < _hitsRequired) return;
            IsHit = true;
            _onHit.Invoke();
        }

        public void MarkHit()
        {
            HitCount = Mathf.Max(HitCount, _hitsRequired);
            IsHit = true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_catchPoint == null) return;
            Gizmos.color = new Color(0.9f, 0.7f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(_catchPoint.position, _catchRadius);
        }
#endif
    }
}
