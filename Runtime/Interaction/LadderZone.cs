using UnityEngine;

namespace Velum.Interaction
{
    public class LadderZone : TraversalZone<LadderZone>
    {
        [Tooltip("Merdivenin dibinden tepedeki çıkış kenarına yükseklik (m). Tepede üst yüzeyde ayakta durulacak boşluk olmalı.")]
        [SerializeField] private float _height = 4f;
        [Tooltip("Dipten merdiven yüzeyine (tırmanılan düzlem) yatay uzaklık (m).")]
        [SerializeField] private float _surfaceDistance = 0.3f;

        public Vector3 Facing => Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        public float BottomY => transform.position.y;
        public float TopY => transform.position.y + _height;

        public Vector3 SurfaceBase => transform.position + Facing * _surfaceDistance;

        public Vector3 TopEdge => SurfaceBase + Vector3.up * _height;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.9f);
            Gizmos.DrawLine(SurfaceBase, TopEdge);
            Gizmos.DrawWireSphere(TopEdge, 0.08f);
        }
#endif
    }
}
