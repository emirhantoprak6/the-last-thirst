using UnityEngine;

namespace Velum.Interaction
{
    public class NarrowPassageZone : TraversalZone<NarrowPassageZone>
    {
        public Vector3 Axis => Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

        public Vector3 Facing => Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        public Vector3 ProjectToCenterLine(Vector3 worldPoint)
        {
            Vector3 offset = worldPoint - transform.position;
            Vector3 onLine = transform.position + Axis * Vector3.Dot(offset, Axis);
            onLine.y = worldPoint.y;
            return onLine;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            Gizmos.DrawLine(transform.position - Axis, transform.position + Axis);
            Gizmos.DrawLine(transform.position, transform.position + Facing * 0.5f);
        }
#endif
    }
}
