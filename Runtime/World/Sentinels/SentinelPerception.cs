using Unity.Profiling;
using UnityEngine;
using Velum.Core;

namespace Velum.World.Sentinels
{
    public sealed class SentinelPerception
    {
        private const int HitBufferSize = 32;
        private const float RayEndMargin = 0.1f;
        private const float SeenVisibility = 0.01f;

        private static readonly ProfilerMarker TickMarker = new ProfilerMarker("Gozcu.Algi");
        private static readonly RaycastHit[] Hits = new RaycastHit[HitBufferSize];

        private readonly PerceptionSettings _s;
        private PhysicsScene _physics;
        private float _clock;
        private float _graceUntil;
        private float _lastSeenClock = float.NegativeInfinity;
        private bool _focusProtected;

        private Collider[] _ignored;
        private int _ignoredCount;

        public SentinelPerception(PerceptionSettings settings)
        {
            _s = settings;
            _physics = Physics.defaultPhysicsScene;
            DarkHide = settings != null && settings.crouchHidesInDark;
            CrouchHearthHides = settings != null && settings.crouchHearthHides;
        }

        public bool CrouchHearthHides { get; set; }

        public bool DarkHide { get; set; }

        public void SetIgnoredOccluders(Collider[] colliders, int count)
        {
            _ignored = colliders;
            _ignoredCount = colliders == null ? 0 : Mathf.Clamp(count, 0, colliders.Length);
        }

        public PerceptionSettings Settings => _s;

        public float Awareness { get; private set; }
        public bool Suspicious => Awareness >= _s.suspicionThreshold;
        public bool Detected => Awareness >= _s.detectThreshold;

        public float Visibility { get; private set; }
        public float LastFillRate { get; private set; }
        public float LastDistance { get; private set; }
        public bool SeesPlayer { get; private set; }
        public float SecondsSinceSeen => _clock - _lastSeenClock;

        public bool HasLastKnown { get; private set; }
        public Vector3 LastKnownPos { get; private set; }
        public Vector3 LastKnownVel { get; private set; }

        public bool HasNoise { get; private set; }
        public Vector3 NoisePoint { get; private set; }

        public bool InFocus { get; private set; }

        public bool HearthShieldActive => IsConcealed();

        public bool FocusProtected => _focusProtected;

        public float FillMultiplier { get; set; } = 1f;

        public bool Blind { get; set; }

        public void ConsumeNoise() => HasNoise = false;

        public void SetPhysicsScene(PhysicsScene scene) => _physics = scene;

        public void Reset()
        {
            Awareness = 0f;
            Visibility = 0f;
            LastFillRate = 0f;
            SeesPlayer = false;
            HasLastKnown = false;
            HasNoise = false;
            InFocus = false;
            _focusProtected = false;
            _lastSeenClock = float.NegativeInfinity;
            _graceUntil = 0f;
        }

        public void SetGrace(float seconds) => _graceUntil = _clock + seconds;

        public void ForceDetect() => Awareness = _s.detectThreshold;

        public void SetAwareness(float value) => Awareness = Mathf.Clamp(value, 0f, _s.detectThreshold);

        public void BeginFocus()
        {
            InFocus = true;
            _focusProtected = IsConcealed();
        }

        public void EndFocus(bool quietEnd)
        {
            InFocus = false;
            _focusProtected = false;
            if (quietEnd) Awareness = Mathf.Min(Awareness, _s.focusGiveUpAwareness);
        }

        public bool Due(float distanceToPlayer, float elapsed)
        {
            float rate = distanceToPlayer > _s.farDistance ? _s.farTickRate : _s.tickRate;
            return elapsed >= 1f / Mathf.Max(0.01f, rate);
        }

        public float Tick(Vector3 eye, Vector3 forward, float dt)
        {
            using (TickMarker.Auto())
            {
                _clock += dt;
                Vector3 chest = PlayerSense.ChestPos;
                float distance = (chest - eye).magnitude;
                LastDistance = distance;

                float cone = 0f;
                float openRatio = 0f;

                bool hidden = Blind || PlayerSense.HiddenByZone || IsConcealed() || HiddenInDark(distance);
                if (!hidden && distance <= _s.sightRange)
                {
                    cone = ConeFactor(eye, forward, chest, distance);
                    if (cone > 0f) openRatio = OpenRatio(eye);
                }

                Visibility = cone * openRatio;
                SeesPlayer = openRatio > SeenVisibility && cone > 0f;
                if (SeesPlayer) RememberPlayer();

                bool inGrace = _clock < _graceUntil;
                float fill = inGrace ? 0f : FillRate(distance);
                LastFillRate = fill;

                if (InFocus && _focusProtected && SeesPlayer && BrokeFocusStillness())
                {
                    Awareness = _s.detectThreshold;
                }
                else if (fill > 0f)
                {
                    Awareness = Mathf.Min(_s.detectThreshold, Awareness + fill * dt);
                }
                else if (!InFocus)
                {
                    Awareness = Mathf.Max(0f, Awareness - _s.awarenessDecay * dt);
                }
                return Awareness;
            }
        }

        public void OnNoise(Vector3 eye, Vector3 position, float radius)
        {
            if (_clock < _graceUntil) return;
            float effective = radius * _s.hearingMultiplier;
            float distance = (position - eye).magnitude;
            if (distance > effective) return;
            if (IsBlocked(eye, position))
            {
                effective *= _s.hearingOccludedFactor;
                if (distance > effective) return;
            }

            NoisePoint = position;
            HasNoise = true;
            if (Awareness < _s.noiseAwarenessCap)
                Awareness = Mathf.Min(_s.noiseAwarenessCap, Awareness + _s.noiseSuspicion * FillMultiplier);
        }

        private float ConeFactor(Vector3 eye, Vector3 forward, Vector3 target, float distance)
        {
            if (distance <= _s.nearSenseRadius) return 1f;
            Vector3 flatTo = new Vector3(target.x - eye.x, 0f, target.z - eye.z);
            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
            if (flatTo.sqrMagnitude < 0.0001f || flatForward.sqrMagnitude < 0.0001f) return 1f;
            float angle = Vector3.Angle(flatForward, flatTo);
            if (angle <= _s.focusHalfAngle) return 1f;
            return angle <= _s.sightHalfAngle ? _s.peripheralFactor : 0f;
        }

        private float OpenRatio(Vector3 eye)
        {
            Vector3 w = _s.pointWeights;
            float total = w.x + w.y + w.z;
            if (total <= 0f) return 0f;
            float open = 0f;
            if (!IsBlocked(eye, PlayerSense.HeadPos)) open += w.x;
            if (!IsBlocked(eye, PlayerSense.ChestPos)) open += w.y;
            if (!IsBlocked(eye, PlayerSense.HipPos)) open += w.z;
            return open / total;
        }

        private bool IsBlocked(Vector3 from, Vector3 to)
        {
            SightOccluders.EnsureBuilt();
            Vector3 delta = to - from;
            float length = delta.magnitude - RayEndMargin;
            if (length <= 0.01f) return false;
            Vector3 direction = delta / (length + RayEndMargin);
            int count = _physics.Raycast(from, direction, Hits, length, _s.sightMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (SightOccluders.IsOccluder(Hits[i].collider) && !IsIgnored(Hits[i].collider)) return true;

            count = _physics.Raycast(to, -direction, Hits, length, _s.sightMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (SightOccluders.IsOccluder(Hits[i].collider) && !IsIgnored(Hits[i].collider)) return true;
            return false;
        }

        private bool IsIgnored(Collider collider)
        {
            for (int i = 0; i < _ignoredCount; i++)
                if (_ignored[i] == collider) return true;
            return false;
        }

        private float FillRate(float distance)
        {
            if (Visibility <= 0f) return 0f;
            float light = LightFactor();
            if (light <= 0f) return 0f;
            float ratio = Mathf.Clamp01(distance / Mathf.Max(0.01f, _s.sightRange));
            float stance = PlayerSense.Stance == PlayerStance.Crouched ? _s.crouchedFactor : _s.standingFactor;
            if (PlayerSense.Gliding) stance *= _s.glideFactor;
            return _s.baseRate * _s.distanceCurve.Evaluate(ratio) * Visibility * stance * MotionFactor() * light * FillMultiplier;
        }

        private float MotionFactor()
        {
            if (PlayerSense.Sprinting) return _s.sprintFactor;
            if (PlayerSense.Running) return _s.runFactor;
            float speed = PlayerSense.Speed;
            if (speed <= PlayerSense.MovingThreshold) return _s.stillFactor;
            return speed <= _s.creepMaxSpeed ? _s.creepFactor : _s.walkFactor;
        }

        private float LightFactor()
        {
            if (!PlayerSense.HearthOn) return 1f;
            return PlayerSense.Stance == PlayerStance.Crouched ? _s.lightCrouchedFactor : _s.lightStandingFactor;
        }

        private bool IsConcealed()
        {
            if (CrouchHearthHides) return PlayerSense.HearthOn && PlayerSense.Stance == PlayerStance.Crouched;
            return _s.hearthProtection && !DarkHide && PlayerSense.HearthOn && PlayerSense.Speed <= _s.stillThreshold;
        }

        private bool HiddenInDark(float distance)
        {
            if (!DarkHide || PlayerSense.Stance != PlayerStance.Crouched) return false;
            if (!PlayerSense.HearthOn) return true;
            return distance > PlayerSense.HearthRadius + _s.lightReachBonus;
        }

        private bool BrokeFocusStillness() => !IsConcealed();

        private void RememberPlayer()
        {
            _lastSeenClock = _clock;
            HasLastKnown = true;
            LastKnownPos = PlayerSense.FeetPos;
            LastKnownVel = PlayerSense.Velocity;
        }
    }
}
