using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Velum.World.Sentinels
{
    public sealed class SentinelSquad : MonoBehaviour
    {
        private const int MaxMembers = 6;
        private const int SearchCandidates = 12;
        private const int CordonCandidates = 12;
        private const float GoldenAngle = 137.5f;
        private const float MinSearchRadius = 3f;
        private const float CandidateRecomputeDistance = 3f;
        private const float SearchSpacing = 4f;
        private const float CoverProbeLength = 1.5f;
        private const float ProbeHeight = 1.0f;

        [Tooltip("Aynı anda en çok kaç üye kovalayabilir (kovalama + atılma).")]
        [SerializeField, Min(1)] private int _maxChasers = 2;
        [Tooltip("Kuşatma noktalarının son bilinen konuma uzaklığı (m).")]
        [SerializeField, Min(1f)] private float _cordonRadius = 6f;
        [Tooltip("Kuşatma noktaları arasındaki en küçük açı (°).")]
        [SerializeField, Range(30f, 180f)] private float _cordonMinAngle = 100f;

        private readonly List<SentinelBrain> _members = new List<SentinelBrain>(MaxMembers);
        private readonly Vector3[] _cordon = new Vector3[MaxMembers];
        private readonly bool[] _cordonTaken = new bool[MaxMembers];
        private readonly float[] _cordonAngles = new float[MaxMembers];
        private readonly Vector3[] _candidates = new Vector3[SearchCandidates];
        private readonly float[] _candidateScore = new float[SearchCandidates];
        private readonly bool[] _candidateValid = new bool[SearchCandidates];
        private readonly Vector3[] _assignedPoint = new Vector3[MaxMembers];
        private readonly SentinelBrain[] _assignedTo = new SentinelBrain[MaxMembers];
        private SentinelBrain _leader;
        private SentinelBrain _newsSource;
        private float _newsAt;
        private bool _newsPending;
        private bool _candidatesDirty = true;
        private Vector3 _candidateCenter;

        public Vector3 LastKnownPos { get; private set; }
        public Vector3 LastKnownVel { get; private set; }
        public float Stamp { get; private set; } = float.NegativeInfinity;
        public bool HasInfo => !float.IsNegativeInfinity(Stamp);

        public float Confidence => HasInfo ? Mathf.Clamp01(1f - (Time.time - Stamp) / 20f) : 0f;
        public SentinelBrain Leader => _leader;
        public int MemberCount => _members.Count;
        public SentinelBrain Member(int index) => _members[index];

        public void Register(SentinelBrain brain)
        {
            if (_members.Contains(brain) || _members.Count >= MaxMembers) return;
            _members.Add(brain);
            if (brain.Type == SentinelType.Black) _leader = brain;
        }

        public void Unregister(SentinelBrain brain)
        {
            _members.Remove(brain);
            if (_leader == brain) _leader = null;
            for (int i = 0; i < MaxMembers; i++)
                if (_assignedTo[i] == brain) _assignedTo[i] = null;
        }

        public void ShareSighting(Vector3 position, Vector3 velocity)
        {
            LastKnownPos = position;
            LastKnownVel = velocity;
            Stamp = Time.time;
        }

        public void ReportAlert(SentinelBrain source, Vector3 position, Vector3 velocity, float delay)
        {
            ShareSighting(position, velocity);
            _candidatesDirty = true;
            if (_newsPending) return;
            _newsPending = true;
            _newsSource = source;
            _newsAt = Time.time + delay;
        }

        public void Clear()
        {
            _newsPending = false;
            _newsSource = null;
            _candidatesDirty = true;
            Stamp = float.NegativeInfinity;
            for (int i = 0; i < MaxMembers; i++) _assignedTo[i] = null;
        }

        private void Update()
        {
            if (!_newsPending || Time.time < _newsAt) return;
            _newsPending = false;
            Broadcast();
        }

        private void Broadcast()
        {
            int receivers = 0;
            for (int i = 0; i < _members.Count; i++)
            {
                SentinelBrain m = _members[i];
                if (m == _newsSource || !m.CanReceiveNews) continue;
                if (m != _leader) receivers++;
            }

            if (receivers > 0) ComputeCordon(receivers);
            for (int i = 0; i < _cordonTaken.Length; i++) _cordonTaken[i] = false;

            for (int i = 0; i < _members.Count; i++)
            {
                SentinelBrain m = _members[i];
                if (m == _newsSource || !m.CanReceiveNews) continue;
                if (m == _leader || receivers == 0)
                {
                    m.OnSquadNews(LastKnownPos, false);
                    continue;
                }
                m.OnSquadNews(TakeNearestCordon(m.Ground, receivers), true);
            }
        }

        private Vector3 TakeNearestCordon(Vector3 from, int count)
        {
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_cordonTaken[i]) continue;
                float sqr = (_cordon[i] - from).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = i;
            }
            if (best < 0) return LastKnownPos;
            _cordonTaken[best] = true;
            return _cordon[best];
        }

        private void ComputeCordon(int count)
        {
            count = Mathf.Min(count, MaxMembers);
            Vector3 escape = LastKnownVel;
            escape.y = 0f;
            bool hasEscape = escape.sqrMagnitude > 0.09f;
            if (hasEscape) escape.Normalize();

            int chosen = 0;
            for (int k = 0; k < count; k++)
            {
                float bestAngle = 0f;
                float bestScore = float.NegativeInfinity;
                for (int c = 0; c < CordonCandidates; c++)
                {
                    float angle = c * (360f / CordonCandidates);
                    float minSep = 360f;
                    for (int j = 0; j < chosen; j++)
                        minSep = Mathf.Min(minSep, Mathf.Abs(Mathf.DeltaAngle(angle, _cordonAngles[j])));
                    Vector3 dir = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));
                    float weight = 1f + (hasEscape ? 2f * Mathf.Max(0f, Vector3.Dot(dir, escape)) : 0f);

                    float score = chosen == 0 || minSep >= _cordonMinAngle ? weight : minSep / 360f - 10f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    bestAngle = angle;
                }
                _cordonAngles[chosen] = bestAngle;
                Vector3 point = LastKnownPos + new Vector3(Mathf.Sin(bestAngle * Mathf.Deg2Rad), 0f, Mathf.Cos(bestAngle * Mathf.Deg2Rad)) * _cordonRadius;
                _cordon[chosen] = SnapToMesh(point);
                chosen++;
            }
        }

        private static Vector3 SnapToMesh(Vector3 point)
            => NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : point;

        public bool CanChase(SentinelBrain brain)
        {
            int chasers = 0;
            for (int i = 0; i < _members.Count; i++)
            {
                SentinelBrain m = _members[i];
                if (m != brain && m.IsChasing) chasers++;
            }
            return chasers < _maxChasers;
        }

        public void OnLeaderBanished(SentinelBrain leader)
        {
            for (int i = 0; i < _members.Count; i++)
            {
                SentinelBrain m = _members[i];
                if (m != leader) m.OnLeaderBanished();
            }
        }

        public bool RequestSearchPoint(SentinelBrain brain, float searchRadius, out Vector3 point)
        {
            point = LastKnownPos;
            if (!HasInfo) return false;
            EnsureCandidates(brain, searchRadius);

            int bestIndex = -1;
            float best = float.NegativeInfinity;
            Vector3 eye = brain.Eye;
            LayerMask mask = brain.SightMask;
            for (int i = 0; i < SearchCandidates; i++)
            {
                if (!_candidateValid[i]) continue;
                float score = _candidateScore[i];
                Vector3 probe = _candidates[i] + Vector3.up * ProbeHeight;
                if (SightOccluders.IsBlocked(eye, probe, mask)) score += 2f;
                for (int a = 0; a < MaxMembers; a++)
                {
                    if (_assignedTo[a] == null || _assignedTo[a] == brain) continue;
                    Vector3 d = _assignedPoint[a] - _candidates[i];
                    d.y = 0f;
                    if (d.sqrMagnitude < SearchSpacing * SearchSpacing) { score -= 2f; break; }
                }
                Vector3 toCandidate = _candidates[i] - brain.Ground;
                toCandidate.y = 0f;
                score -= toCandidate.magnitude / 40f;
                if (score <= best) continue;
                best = score;
                bestIndex = i;
            }
            if (bestIndex < 0) return false;

            int slot = -1;
            for (int a = 0; a < MaxMembers; a++)
            {
                if (_assignedTo[a] == brain) { slot = a; break; }
                if (slot < 0 && _assignedTo[a] == null) slot = a;
            }
            if (slot >= 0)
            {
                _assignedTo[slot] = brain;
                _assignedPoint[slot] = _candidates[bestIndex];
            }

            _candidateScore[bestIndex] -= 3f;
            point = _candidates[bestIndex];
            return true;
        }

        private void EnsureCandidates(SentinelBrain brain, float searchRadius)
        {
            Vector3 flat = LastKnownPos - _candidateCenter;
            flat.y = 0f;
            if (!_candidatesDirty && flat.sqrMagnitude < CandidateRecomputeDistance * CandidateRecomputeDistance) return;
            _candidatesDirty = false;
            _candidateCenter = LastKnownPos;
            for (int a = 0; a < MaxMembers; a++) _assignedTo[a] = null;

            Vector3 escape = LastKnownVel;
            escape.y = 0f;
            bool hasEscape = escape.sqrMagnitude > 0.09f;
            if (hasEscape) escape.Normalize();
            LayerMask mask = brain.SightMask;
            bool nav = brain.NavMeshAvailable;

            for (int i = 0; i < SearchCandidates; i++)
            {
                float angle = i * GoldenAngle;
                float radius = MinSearchRadius + (i % 4) * Mathf.Max(0f, searchRadius - MinSearchRadius) / 3f;
                Vector3 dir = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));
                Vector3 raw = LastKnownPos + dir * radius;
                Vector3 point = raw;
                bool valid = true;
                if (nav)
                {
                    valid = NavMesh.SamplePosition(raw, out NavMeshHit hit, 2f, NavMesh.AllAreas);
                    if (valid) point = hit.position;
                }
                _candidateValid[i] = valid;
                _candidates[i] = point;
                if (!valid) continue;

                float score = 0f;
                if (hasEscape && Vector3.Dot(dir, escape) > 0.3f) score += 1f;
                Vector3 from = point + Vector3.up * ProbeHeight;
                for (int d = 0; d < 4; d++)
                {
                    float a = d * 90f * Mathf.Deg2Rad;
                    Vector3 probeDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    if (!SightOccluders.IsBlocked(from, from + probeDir * CoverProbeLength, mask)) continue;
                    score += 1f;
                    break;
                }
                _candidateScore[i] = score;
            }
        }
    }
}
