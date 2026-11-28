using UnityEngine;

namespace Velum.Player
{
    internal static class ThrowAim
    {
        public static void FaceCamera(PlayerController c, float turnSpeed, float dt)
        {
            Transform cam = c.CameraTransform;
            if (cam == null) return;
            Vector3 flat = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(flat, Vector3.up);
            c.transform.rotation = Quaternion.RotateTowards(c.transform.rotation, target, turnSpeed * dt);
        }

        public static Vector3 AimPoint(PlayerController c, float maxDistance)
        {
            Transform cam = c.CameraTransform;
            Vector3 origin = cam != null ? cam.position : c.transform.position + Vector3.up * 1.5f;
            Vector3 dir = cam != null ? cam.forward : c.transform.forward;
            int mask = ~(1 << c.gameObject.layer);
            return Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, mask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : origin + dir * maxDistance;
        }
    }
}
