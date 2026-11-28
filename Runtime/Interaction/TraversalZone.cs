using System.Collections.Generic;
using UnityEngine;

namespace Velum.Interaction
{
    [RequireComponent(typeof(BoxCollider))]
    public abstract class TraversalZone<T> : MonoBehaviour where T : TraversalZone<T>
    {
        private static readonly List<T> _all = new List<T>();

        public static IReadOnlyList<T> All => _all;

        private BoxCollider _box;

        protected virtual void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        protected virtual void OnEnable() => _all.Add((T)this);
        protected virtual void OnDisable() => _all.Remove((T)this);

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint) - _box.center;
            Vector3 half = _box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        public static T Find(Vector3 worldPoint)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Contains(worldPoint)) return _all[i];
            }
            return null;
        }
    }
}
