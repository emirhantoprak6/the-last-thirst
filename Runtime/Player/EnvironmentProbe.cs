using UnityEngine;

namespace Velum.Player
{
    public struct LedgeInfo
    {
        public Vector3 EdgePoint;

        public Vector3 WallNormal;

        public float Height;

        public float TopRise;
    }

    public struct VaultInfo
    {
        public Vector3 WallNormal;

        public Vector3 TopMid;

        public Vector3 LandPoint;

        public float Height;
    }

    public class EnvironmentProbe : MonoBehaviour
    {
        public const string NoClimbTag = "NoClimb";

        private PlayerTuning _tuning;
        private LedgeInfo _lastLedge;
        private bool _hasLastLedge;

        public void Initialize(PlayerTuning tuning) => _tuning = tuning;

        public bool TryFindLedge(out LedgeInfo ledge)
        {
            ledge = default;
            _hasLastLedge = false;
            if (_tuning == null) return false;
            return FindLedge(_tuning.ledgeWallRayHeight, _tuning.ledgeHangMinHeight, _tuning.ledgeHangMaxHeight, out ledge);
        }

        public bool TryFindLowLedge(out LedgeInfo ledge)
        {
            ledge = default;
            _hasLastLedge = false;
            if (_tuning == null) return false;
            float min = _tuning.ledgeLowGrabMinHeight;
            if (min <= 0f || min >= _tuning.ledgeHangMinHeight) return false;
            return FindLedge(Mathf.Max(0.2f, min - 0.15f), min, _tuning.ledgeHangMinHeight, out ledge);
        }

        private bool FindLedge(float wallRayHeight, float minHeight, float maxHeight, out LedgeInfo ledge)
        {
            ledge = default;
            Vector3 feet = transform.position;
            Vector3 forward = transform.forward;
            int mask = _tuning.ledgeLayers;

            Vector3 wallOrigin = feet + Vector3.up * wallRayHeight;
            if (!Physics.Raycast(wallOrigin, forward, out RaycastHit wallHit, _tuning.ledgeWallRayDistance, mask, QueryTriggerInteraction.Ignore))
                return false;
            if (wallHit.collider.CompareTag(NoClimbTag)) return false;

            Vector3 wallNormal = Vector3.ProjectOnPlane(wallHit.normal, Vector3.up);
            if (wallNormal.sqrMagnitude < 0.0001f) return false;
            wallNormal.Normalize();
            if (Vector3.Angle(wallHit.normal, wallNormal) > _tuning.ledgeMaxWallAngle) return false;

            float top = maxHeight + 0.25f;
            float span = maxHeight - minHeight + 0.5f;
            Vector3 topOrigin = wallHit.point - wallNormal * _tuning.ledgeTopRayInset;
            topOrigin.y = feet.y + top;
            if (!Physics.Raycast(topOrigin, Vector3.down, out RaycastHit topHit, span, mask, QueryTriggerInteraction.Ignore))
                return false;
            if (topHit.collider.CompareTag(NoClimbTag)) return false;
            if (Vector3.Angle(topHit.normal, Vector3.up) > _tuning.ledgeMaxTopAngle) return false;

            float height = topHit.point.y - feet.y;
            if (height < minHeight || height >= maxHeight + 0.0001f) return false;

            Vector3 edge = wallHit.point;
            edge.y = topHit.point.y;

            float r = _tuning.ledgeClearanceRadius;
            Vector3 standPoint = topHit.point - wallNormal * (r + 0.05f);
            if (!TopSurface(standPoint, topHit.point.y, mask, out float standY)) return false;
            if (!TopSurface(edge - wallNormal * _tuning.climbEndInset, topHit.point.y, mask, out float climbY)) return false;
            standPoint.y = standY;

            Vector3 bottom = standPoint + Vector3.up * (r + 0.05f);
            Vector3 upper = standPoint + Vector3.up * Mathf.Max(r + 0.06f, _tuning.ledgeClearanceHeight - r);
            if (Physics.CheckCapsule(bottom, upper, r, mask | _tuning.groundLayer, QueryTriggerInteraction.Ignore))
                return false;

            ledge = new LedgeInfo { EdgePoint = edge, WallNormal = wallNormal, Height = height, TopRise = climbY - topHit.point.y };
            _lastLedge = ledge;
            _hasLastLedge = true;
            return true;
        }

        private bool TopSurface(Vector3 point, float edgeY, int mask, out float surfaceY)
        {
            surfaceY = edgeY;
            float lift = _tuning.ledgeMaxTopRise + _tuning.ledgeClearanceHeight;
            Vector3 origin = new Vector3(point.x, edgeY + lift, point.z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, lift + 0.3f, mask | _tuning.groundLayer, QueryTriggerInteraction.Ignore))
                return true;
            if (hit.point.y - edgeY > _tuning.ledgeMaxTopRise) return false;
            surfaceY = Mathf.Max(edgeY, hit.point.y);
            return true;
        }

        public bool TryFindVault(out VaultInfo vault)
        {
            vault = default;
            if (_tuning == null) return false;

            Vector3 feet = transform.position;
            Vector3 forward = transform.forward;
            int mask = SolidMask();

            Vector3 origin = feet + Vector3.up * _tuning.vaultProbeHeight;
            if (!Physics.Raycast(origin, forward, out RaycastHit wallHit, _tuning.vaultDetectDistance, mask, QueryTriggerInteraction.Ignore))
                return false;
            if (wallHit.collider.CompareTag(NoClimbTag)) return false;

            Vector3 normal = Vector3.ProjectOnPlane(wallHit.normal, Vector3.up);
            if (normal.sqrMagnitude < 0.0001f) return false;
            normal.Normalize();
            if (Vector3.Angle(forward, -normal) > _tuning.vaultMaxApproachAngle) return false;
            Vector3 into = -normal;

            const float inset = 0.1f;
            float top = _tuning.vaultMaxHeight + 0.2f;
            Vector3 topOrigin = wallHit.point + into * inset;
            topOrigin.y = feet.y + top;
            if (!Physics.Raycast(topOrigin, Vector3.down, out RaycastHit topHit, top - _tuning.vaultProbeHeight, mask, QueryTriggerInteraction.Ignore))
                return false;
            if (topHit.collider.CompareTag(NoClimbTag)) return false;
            if (Vector3.Angle(topHit.normal, Vector3.up) > _tuning.ledgeMaxTopAngle) return false;

            float height = topHit.point.y - feet.y;
            if (height < _tuning.vaultMinHeight || height > _tuning.vaultMaxHeight) return false;

            float span = _tuning.vaultMaxDepth + _tuning.vaultLandDistance;
            Vector3 overOrigin = wallHit.point + normal * 0.3f;
            overOrigin.y = topHit.point.y + 0.4f;
            if (Physics.Raycast(overOrigin, into, span + 0.3f, mask, QueryTriggerInteraction.Ignore)) return false;

            float reach = _tuning.vaultMaxDepth + 0.3f;
            Vector3 backOrigin = wallHit.point + into * reach;
            backOrigin.y = topHit.point.y - 0.1f;
            if (!Physics.Raycast(backOrigin, normal, out RaycastHit backHit, reach, mask, QueryTriggerInteraction.Ignore))
                return false;
            float depth = reach - backHit.distance;
            if (depth < 0.05f || depth > _tuning.vaultMaxDepth) return false;

            Vector3 landOrigin = backHit.point + into * _tuning.vaultLandDistance;
            landOrigin.y = topHit.point.y + 0.2f;
            float landRay = height + 0.2f + _tuning.vaultMaxDrop;
            if (!Physics.Raycast(landOrigin, Vector3.down, out RaycastHit landHit, landRay, mask, QueryTriggerInteraction.Ignore))
                return false;

            Vector3 topMid = topHit.point + into * (depth * 0.5f - inset);
            topMid.y = topHit.point.y;
            vault = new VaultInfo { WallNormal = normal, TopMid = topMid, LandPoint = landHit.point, Height = height };
            return true;
        }

        public bool HasHeadroom(float height, float radius)
        {
            if (_tuning == null) return true;
            Vector3 feet = transform.position;

            Vector3 bottom = feet + Vector3.up * (radius + 0.3f);
            Vector3 top = feet + Vector3.up * Mathf.Max(radius + 0.31f, height - radius);
            return !Physics.CheckCapsule(bottom, top, radius * 0.95f, SolidMask(), QueryTriggerInteraction.Ignore);
        }

        private int SolidMask() => (_tuning.ledgeLayers | _tuning.groundLayer) & ~(1 << gameObject.layer);

        public float GroundDistance(float maxDistance)
        {
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            int mask = _tuning != null ? (int)(_tuning.groundLayer | _tuning.ledgeLayers) : ~0;
            return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxDistance + 0.1f, mask, QueryTriggerInteraction.Ignore)
                ? hit.distance - 0.1f
                : maxDistance;
        }

        public float BodyPenetration(Vector3 point, Vector3 intoWall, float clearance)
        {
            const float back = 0.6f;
            if (_tuning == null) return 0f;
            int mask = (_tuning.ledgeLayers | _tuning.groundLayer) & ~(1 << gameObject.layer);
            Vector3 origin = point - intoWall * back;
            if (!Physics.Raycast(origin, intoWall, out RaycastHit hit, back + clearance, mask, QueryTriggerInteraction.Ignore))
                return 0f;
            return back + clearance - hit.distance;
        }

#if UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            if (_tuning == null) return;
            Vector3 feet = transform.position;
            Gizmos.color = Color.cyan;
            Vector3 wallOrigin = feet + Vector3.up * _tuning.ledgeWallRayHeight;
            Gizmos.DrawLine(wallOrigin, wallOrigin + transform.forward * _tuning.ledgeWallRayDistance);

            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Vector3 min = feet + Vector3.up * _tuning.ledgeHangMinHeight + transform.forward * 0.4f;
            Vector3 max = feet + Vector3.up * _tuning.ledgeHangMaxHeight + transform.forward * 0.4f;
            Gizmos.DrawLine(min, max);

            if (!_hasLastLedge) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(_lastLedge.EdgePoint, 0.08f);
            Gizmos.DrawLine(_lastLedge.EdgePoint, _lastLedge.EdgePoint + _lastLedge.WallNormal * 0.4f);
        }
#endif
    }
}
