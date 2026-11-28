using System;
using UnityEngine;

namespace Velum.Core
{
    public static class VelumEvents
    {
        public static event Action<Vector3, Quaternion> CheckpointReached;

        public static event Action<int> CheckpointIdReached;

        public static event Action SentinelDetected;

        public static event Action KillVolumeEntered;

        public static event Action<Vector3, Quaternion> PlayerWarped;

        public static event Action PlayerRespawned;

        public static event Action<Vector3, Quaternion> PlayerSpawnRequested;

        public static event Action GlideUnlocked;

        public static event Action<Vector3, float, float> CinematicHintStarted;

        public static event Action<Transform, float, float> CinematicFollowStarted;

        public static event Action<int> WorldFlagSet;

        public static event Action<int> DewCollected;

        public static event Action<int> CrowWoke;

        public static event Action RegrowthStarted;

        public static event Action JourneyEnded;

        public static event Action<Vector3, float> NoiseMade;

        public static event Action<float> CameraJolt;

        public static event Action HearthHintRequested;

        public static event Action<Vector3> ChaseRequested; public static event Action<Vector3, float> ChaseRequestedTimed;

        public static event Action ChaseAutoRequested;

        public static event Action ChaseStopRequested;

        public static event Action<Vector3> ChaseStarted;

        public static event Action<bool> ChaseEnded;

        public static event Action<Vector3> ChaseBanished;

        public static event Action<Vector3> OrbCast;

        public static event Action<Vector3> OrbImpact;

        public static event Action<Vector3, int> SmokeMasterHit;

        public static event Action<Vector3> SmokeMasterDefeated;

        public static void RaiseCheckpointReached(Vector3 position, Quaternion rotation)
            => CheckpointReached?.Invoke(position, rotation);

        public static void RaiseCheckpointIdReached(int id) => CheckpointIdReached?.Invoke(id);

        public static void RaiseKillVolumeEntered() => KillVolumeEntered?.Invoke();

        public static void RaiseSentinelDetected() => SentinelDetected?.Invoke();

        public static void RaisePlayerWarped(Vector3 delta, Quaternion rotation)
            => PlayerWarped?.Invoke(delta, rotation);

        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();

        public static void RaisePlayerSpawnRequested(Vector3 position, Quaternion rotation)
            => PlayerSpawnRequested?.Invoke(position, rotation);

        public static void RaiseGlideUnlocked() => GlideUnlocked?.Invoke();

        public static void RaiseCinematicHint(Vector3 focus, float duration, float fov)
            => CinematicHintStarted?.Invoke(focus, duration, fov);

        public static void RaiseCinematicFollow(Transform target, float duration, float forceTime)
            => CinematicFollowStarted?.Invoke(target, duration, forceTime);

        public static void RaiseWorldFlagSet(int id) => WorldFlagSet?.Invoke(id);

        public static void RaiseDewCollected(int total) => DewCollected?.Invoke(total);

        public static void RaiseCrowWoke(int crowId) => CrowWoke?.Invoke(crowId);

        public static void RaiseRegrowthStarted() => RegrowthStarted?.Invoke();

        public static void RaiseJourneyEnded() => JourneyEnded?.Invoke();

        public static void RaiseNoise(Vector3 position, float radius) => NoiseMade?.Invoke(position, radius);

        public static void RaiseCameraJolt(float strength) => CameraJolt?.Invoke(strength);

        public static void RaiseHearthHint() => HearthHintRequested?.Invoke();

        public static void RaiseChaseRequested(Vector3 spawn) => ChaseRequested?.Invoke(spawn); public static void RaiseChaseRequestedTimed(Vector3 spawn, float duration) => ChaseRequestedTimed?.Invoke(spawn, duration);

        public static void RaiseChaseAutoRequested() => ChaseAutoRequested?.Invoke();

        public static void RaiseChaseStopRequested() => ChaseStopRequested?.Invoke();

        public static void RaiseChaseStarted(Vector3 spawn) => ChaseStarted?.Invoke(spawn);

        public static void RaiseChaseEnded(bool caught) => ChaseEnded?.Invoke(caught);

        public static void RaiseChaseBanished(Vector3 position) => ChaseBanished?.Invoke(position);

        public static void RaiseOrbCast(Vector3 position) => OrbCast?.Invoke(position);

        public static void RaiseOrbImpact(Vector3 position) => OrbImpact?.Invoke(position);

        public static void RaiseSmokeMasterHit(Vector3 position, int remaining) => SmokeMasterHit?.Invoke(position, remaining);

        public static void RaiseSmokeMasterDefeated(Vector3 position) => SmokeMasterDefeated?.Invoke(position);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CheckpointReached = null;
            CheckpointIdReached = null;
            KillVolumeEntered = null;
            SentinelDetected = null;
            PlayerWarped = null;
            PlayerRespawned = null;
            PlayerSpawnRequested = null;
            GlideUnlocked = null;
            CinematicHintStarted = null;
            CinematicFollowStarted = null;
            WorldFlagSet = null;
            DewCollected = null;
            CrowWoke = null;
            RegrowthStarted = null;
            JourneyEnded = null;
            NoiseMade = null;
            CameraJolt = null;
            HearthHintRequested = null;
            ChaseRequested = null; ChaseRequestedTimed = null;
            ChaseAutoRequested = null;
            ChaseStopRequested = null;
            ChaseStarted = null;
            ChaseEnded = null;
            ChaseBanished = null;
            OrbCast = null;
            OrbImpact = null;
            SmokeMasterHit = null;
            SmokeMasterDefeated = null;
        }
    }
}
