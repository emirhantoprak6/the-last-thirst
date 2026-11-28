using UnityEngine;
using Velum.Player;

namespace Velum.Interaction
{
    public enum InteractionKind { None, Mechanism, Block, Stone }

    public struct InteractionCandidate
    {
        public InteractionKind Kind;
        public MechanismInteractable Mechanism;
        public PushableBlock Block;
        public ThrowableStone Stone;
        public Vector3 ApproachPos;
        public Quaternion ApproachRot;
        public float Score;
    }

    public static class InteractionFinder
    {
        private const float AnglePenalty = 0.02f;
        private const float KindBias = 0.001f;
        private const float StepClearance = 0.3f;
        private const float GroundProbeUp = 0.6f;
        private const float GroundProbeDown = 1.6f;
        private const float MinCastDistance = 0.05f;

        private const float CloseNoAngleDistance = 1.6f;

        private static readonly RaycastHit[] _hits = new RaycastHit[16];

        private static int _cachedFrame = -1;
        private static bool _cachedFound;
        private static InteractionCandidate _cached;

        public static bool TryFindBestCached(PlayerController player, out InteractionCandidate best)
        {
            if (_cachedFrame != Time.frameCount)
            {
                _cachedFrame = Time.frameCount;
                _cachedFound = TryFindBest(player, out _cached);
            }
            best = _cached;
            return _cachedFound;
        }

        public static bool TryFindBest(PlayerController player, out InteractionCandidate best)
        {
            best = default;
            if (player == null || player.Tuning == null || player.CurrentState != player.GroundedStateInstance) return false;

            PlayerTuning tuning = player.Tuning;
            Transform pt = player.transform;
            Vector3 pos = pt.position;
            Vector3 fwd = Vector3.ProjectOnPlane(pt.forward, Vector3.up);
            Vector3 camFwd = player.CameraTransform != null
                ? Vector3.ProjectOnPlane(player.CameraTransform.forward, Vector3.up)
                : fwd;
            float standDistance = Mathf.Max(tuning.pushStandDistance, player.Motor.Radius + 0.02f);

            float bestScore = float.MaxValue;
            bool found = false;

            var mechanisms = MechanismInteractable.All;
            for (int i = 0; i < mechanisms.Count; i++)
            {
                MechanismInteractable m = mechanisms[i];
                if (!m.IsAvailable || m.StandPoint == null) continue;

                Vector3 stand = m.StandPoint.position;
                Vector3 face = Vector3.ProjectOnPlane(m.StandPoint.forward, Vector3.up);
                if (face.sqrMagnitude < 0.0001f) face = fwd;
                Quaternion rot = Quaternion.LookRotation(face, Vector3.up);
                var c = new InteractionCandidate { Kind = InteractionKind.Mechanism, Mechanism = m };
                if (Evaluate(player, tuning, pos, fwd, camFwd, stand, rot, stand + face.normalized * 0.5f, 0, m.transform, true, ref bestScore, ref c))
                {
                    best = c;
                    found = true;
                }
            }

            var blocks = PushableBlock.All;
            for (int i = 0; i < blocks.Count; i++)
            {
                PushableBlock b = blocks[i];
                if (!b.TryGetApproach(pos, standDistance, out Vector3 stand, out Quaternion rot)) continue;

                var c = new InteractionCandidate { Kind = InteractionKind.Block, Block = b };
                if (Evaluate(player, tuning, pos, fwd, camFwd, stand, rot, stand + rot * Vector3.forward * (standDistance + 0.4f), 1, b.transform, true, ref bestScore, ref c))
                {
                    best = c;
                    found = true;
                }
            }

            if (!player.ThrowStateInstance.IsHolding)
            {
                var stones = ThrowableStone.All;
                for (int i = 0; i < stones.Count; i++)
                {
                    ThrowableStone s = stones[i];
                    if (!s.CanBePickedUp) continue;

                    Vector3 stonePos = s.transform.position;
                    Vector3 stand = PickUpStand(stonePos, pos, tuning, out Quaternion rot);
                    stand.y = stonePos.y;
                    var c = new InteractionCandidate { Kind = InteractionKind.Stone, Stone = s };
                    if (Evaluate(player, tuning, pos, fwd, camFwd, stand, rot, stonePos, 2, s.transform, false, ref bestScore, ref c))
                    {
                        best = c;
                        found = true;
                    }
                }
            }

            return found;
        }

        public static Vector3 PickUpStand(Vector3 stonePos, Vector3 from, PlayerTuning tuning, out Quaternion rotation)
        {
            Vector3 toStone = Vector3.ProjectOnPlane(stonePos - from, Vector3.up);
            Vector3 dir = toStone.sqrMagnitude > 0.0001f ? toStone.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 stand = stonePos - dir * tuning.pickUpReachForward - right * tuning.pickUpReachSide;

            Vector3 look = Vector3.ProjectOnPlane(stonePos - stand, Vector3.up);
            rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.0001f ? look : dir, Vector3.up);
            return stand;
        }

        private static bool Evaluate(PlayerController player, PlayerTuning tuning, Vector3 pos, Vector3 fwd, Vector3 camFwd,
            Vector3 stand, Quaternion rot, Vector3 targetPoint, int kindRank, Transform targetRoot, bool closeNoAngle,
            ref float bestScore, ref InteractionCandidate c)
        {
            if (Mathf.Abs(stand.y - pos.y) > tuning.interactMaxHeightDelta) return false;

            Vector3 approach = stand;
            approach.y = pos.y;
            Vector3 flat = approach - pos;
            flat.y = 0f;
            float distance = flat.magnitude;
            if (distance > tuning.interactSearchRadius) return false;

            Vector3 toTarget = targetPoint - pos;
            toTarget.y = 0f;
            float angle = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                float charAngle = fwd.sqrMagnitude > 0.0001f ? Vector3.Angle(fwd, toTarget) : 0f;
                float camAngle = camFwd.sqrMagnitude > 0.0001f ? Vector3.Angle(camFwd, toTarget) : 0f;
                angle = Mathf.Min(charAngle, camAngle);
            }
            if (angle > tuning.interactSearchAngle && !(closeNoAngle && distance <= CloseNoAngleDistance)) return false;

            float score = distance + angle * AnglePenalty + kindRank * KindBias;
            if (score >= bestScore) return false;

            if (!HasGround(player, approach)) return false;
            if (distance > MinCastDistance && !IsPathClear(player, pos, approach, targetRoot)) return false;

            c.ApproachPos = approach;
            c.ApproachRot = rot;
            c.Score = score;
            bestScore = score;
            return true;
        }

        private static int SolidMask(PlayerController player)
            => (int)(player.Tuning.ledgeLayers | player.Tuning.groundLayer) & ~(1 << player.gameObject.layer);

        private static bool HasGround(PlayerController player, Vector3 point)
            => Physics.Raycast(point + Vector3.up * GroundProbeUp, Vector3.down, GroundProbeDown + GroundProbeUp,
                SolidMask(player), QueryTriggerInteraction.Ignore);

        private static bool IsPathClear(PlayerController player, Vector3 from, Vector3 to, Transform targetRoot)
        {
            float radius = player.Motor.StandRadius * 0.9f;
            float height = player.Motor.StandHeight;
            Vector3 bottom = from + Vector3.up * (radius + StepClearance);
            Vector3 top = from + Vector3.up * Mathf.Max(height - radius, radius + StepClearance + 0.01f);
            Vector3 delta = to - from;
            float dist = delta.magnitude;

            int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, delta / dist, _hits, dist, SolidMask(player), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform t = _hits[i].collider.transform;
                if (t == targetRoot || t.IsChildOf(targetRoot)) continue;
                return false;
            }
            return true;
        }
    }
}
