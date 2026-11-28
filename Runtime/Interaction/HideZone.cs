using UnityEngine;

namespace Velum.Interaction
{
    public class HideZone : TraversalZone<HideZone>
    {
        private const float FeetProbeHeight = 0.3f;

        [SerializeField, Tooltip("Açıksa çömelmeden de saklar (sık sazlık).")]
        private bool _hidesStanding;

        public static bool ContainsFeet(Vector3 feet) => Find(feet + Vector3.up * FeetProbeHeight) != null;

        public static bool HidesAt(Vector3 feet, bool crouched)
        {
            Vector3 probe = feet + Vector3.up * FeetProbeHeight;
            for (int i = 0; i < All.Count; i++)
            {
                HideZone zone = All[i];
                if (zone != null && zone.Contains(probe) && (crouched || zone._hidesStanding)) return true;
            }
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.24f, 0.24f, 0.42f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
#endif
    }
}
